using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Compiler.ExpressionInString.Analyzers;

/// <summary>
/// Shared helpers for reading <see cref="Compiler.ExpressionInString.ExpressionInStringAttribute{TReturn}"/> metadata from symbols.
/// </summary>
internal static class ExpressionInStringMetadata
{
    /// <summary>
    /// The maximum number of lambda parameters supported by the library.
    /// </summary>
    public const int MaxParameterCount = 9;

    /// <summary>
    /// The maximum number of attribute type arguments (parameters plus return type).
    /// </summary>
    public const int MaxTypeArgumentCount = MaxParameterCount + 1;

    /// <summary>
    /// Determines whether the given attribute type is an <c>ExpressionInStringAttribute</c> definition.
    /// </summary>
    public static bool IsExpressionInStringAttribute(INamedTypeSymbol attributeClass)
        => attributeClass.Name.StartsWith("ExpressionInStringAttribute", StringComparison.Ordinal)
           && attributeClass.ContainingNamespace?.ToDisplayString() == "Compiler.ExpressionInString";

    /// <summary>
    /// Reads lambda parameter types and return type from the attribute on a parameter, field, or property.
    /// The last type argument is always the return type.
    /// </summary>
    public static bool TryGetSignature(
        ISymbol symbol,
        out ImmutableArray<ITypeSymbol> parameterTypes,
        out ITypeSymbol returnType)
    {
        parameterTypes = default;
        returnType = null!;

        if (symbol is not (IParameterSymbol or IFieldSymbol or IPropertySymbol))
            return false;

        foreach (var attribute in symbol.GetAttributes())
        {
            if (attribute.AttributeClass is null || !IsExpressionInStringAttribute(attribute.AttributeClass))
                continue;

            var typeArguments = attribute.AttributeClass.TypeArguments;
            if (typeArguments.Length is < 1 or > MaxTypeArgumentCount)
                return false;

            returnType = typeArguments[typeArguments.Length - 1];
            parameterTypes = typeArguments.Length == 1
                ? ImmutableArray<ITypeSymbol>.Empty
                : typeArguments.RemoveAt(typeArguments.Length - 1);

            return true;
        }

        return false;
    }

    /// <summary>
    /// Determines whether the attribute type argument should be inferred sequentially via <see cref="Compiler.ExpressionInString.FromParameter"/>.
    /// </summary>
    public static bool ShouldInferFromParameter(ITypeSymbol type)
    {
        if (TryGetIndexedCallSiteParameterIndex(type, out _))
            return false;

        if (type is INamedTypeSymbol named
            && named.Name == "FromParameter"
            && named.ContainingNamespace?.ToDisplayString() == "Compiler.ExpressionInString")
        {
            return true;
        }

        return type.SpecialType == SpecialType.System_Object;
    }

    /// <summary>
    /// Parses <see cref="Compiler.ExpressionInString.FromParameter1"/> through <see cref="Compiler.ExpressionInString.FromParameter9"/>,
    /// returning the one-based call-site parameter index relative to the expression parameter.
    /// </summary>
    public static bool TryGetIndexedCallSiteParameterIndex(ITypeSymbol type, out int index)
    {
        index = 0;

        if (type is not INamedTypeSymbol named
            || named.ContainingNamespace?.ToDisplayString() != "Compiler.ExpressionInString"
            || !named.Name.StartsWith("FromParameter", StringComparison.Ordinal)
            || named.Name.Length <= "FromParameter".Length)
        {
            return false;
        }

        var suffix = named.Name.Substring("FromParameter".Length);
        if (!int.TryParse(suffix, out var parsed) || parsed is < 1 or > MaxParameterCount)
            return false;

        index = parsed;
        return true;
    }

    private static bool TryResolveCallSiteParameterType(
        ITypeSymbol attributeType,
        int expressionParameterIndex,
        IMethodSymbol methodSymbol,
        InvocationExpressionSyntax invocation,
        SemanticModel semanticModel,
        System.Threading.CancellationToken cancellationToken,
        out ITypeSymbol resolvedType)
    {
        resolvedType = null!;

        if (!TryGetIndexedCallSiteParameterIndex(attributeType, out var index))
            return false;

        return TryResolveCallSiteParameterTypeAt(
            expressionParameterIndex + index,
            methodSymbol,
            invocation,
            semanticModel,
            cancellationToken,
            out resolvedType);
    }

    private static bool TryResolveCallSiteParameterTypeAt(
        int contextParameterIndex,
        IMethodSymbol methodSymbol,
        InvocationExpressionSyntax invocation,
        SemanticModel semanticModel,
        System.Threading.CancellationToken cancellationToken,
        out ITypeSymbol resolvedType)
    {
        resolvedType = null!;

        if (contextParameterIndex >= methodSymbol.Parameters.Length)
            return false;

        var parameterType = SubstituteInferredTypeArgument(methodSymbol, methodSymbol.Parameters[contextParameterIndex].Type);
        if (IsUsableResolvedType(parameterType))
        {
            resolvedType = parameterType;
            return true;
        }

        if (contextParameterIndex < invocation.ArgumentList.Arguments.Count)
        {
            var argumentExpression = invocation.ArgumentList.Arguments[contextParameterIndex].Expression;
            var argumentType = semanticModel.GetTypeInfo(argumentExpression, cancellationToken).Type;
            if (IsUsableResolvedType(argumentType))
            {
                resolvedType = argumentType!;
                return true;
            }
        }

        return false;
    }

    private static ITypeSymbol SubstituteInferredTypeArgument(IMethodSymbol methodSymbol, ITypeSymbol type)
    {
        if (type is not ITypeParameterSymbol typeParameter)
            return type;

        var definition = methodSymbol.ConstructedFrom ?? methodSymbol.OriginalDefinition;
        if (methodSymbol.TypeArguments.IsDefaultOrEmpty)
            return type;

        for (var i = 0; i < definition.TypeParameters.Length; i++)
        {
            if (!SymbolEqualityComparer.Default.Equals(definition.TypeParameters[i], typeParameter))
                continue;

            if (i < methodSymbol.TypeArguments.Length)
                return methodSymbol.TypeArguments[i];

            break;
        }

        return type;
    }

    private static bool IsUsableResolvedType(ITypeSymbol? type)
        => type is not null
           && type.TypeKind != TypeKind.Error
           && type.SpecialType != SpecialType.System_Object;

    /// <summary>
    /// Resolves attribute lambda parameter types for a method parameter, substituting call-site placeholders
    /// with constructed method parameter types (including inferred generic substitutions).
    /// </summary>
    public static ImmutableArray<ITypeSymbol> ResolveParameterTypesForInvocation(
        IMethodSymbol methodSymbol,
        int expressionParameterIndex,
        ImmutableArray<ITypeSymbol> attributeParameterTypes,
        InvocationExpressionSyntax invocation,
        SemanticModel semanticModel,
        System.Threading.CancellationToken cancellationToken)
    {
        var resolved = new List<ITypeSymbol>(attributeParameterTypes.Length);
        var fromParameterIndex = 0;

        for (var i = 0; i < attributeParameterTypes.Length; i++)
        {
            var attributeType = attributeParameterTypes[i];
            if (i > 0 && TryResolveCallSiteParameterType(
                    attributeType,
                    expressionParameterIndex,
                    methodSymbol,
                    invocation,
                    semanticModel,
                    cancellationToken,
                    out var indexedParameterType))
            {
                resolved.Add(indexedParameterType);
                continue;
            }

            if (i > 0 && ShouldInferFromParameter(attributeType))
            {
                var contextParameterIndex = expressionParameterIndex + fromParameterIndex + 1;
                fromParameterIndex++;

                if (TryResolveCallSiteParameterTypeAt(
                        contextParameterIndex,
                        methodSymbol,
                        invocation,
                        semanticModel,
                        cancellationToken,
                        out var sequentialParameterType))
                {
                    resolved.Add(sequentialParameterType);
                    continue;
                }
            }

            resolved.Add(attributeType);
        }

        return resolved.ToImmutableArray();
    }

    /// <summary>
    /// Resolves attribute lambda parameter types for a field or property, substituting
    /// <see cref="Compiler.ExpressionInString.FromParameter"/> with the declaring type's generic type parameters in order.
    /// </summary>
    public static ImmutableArray<ITypeSymbol> ResolveParameterTypesForTypeMember(
        INamedTypeSymbol? containingType,
        ImmutableArray<ITypeSymbol> attributeParameterTypes)
    {
        var resolved = new List<ITypeSymbol>(attributeParameterTypes.Length);
        var typeParameters = containingType?.OriginalDefinition.TypeParameters ?? ImmutableArray<ITypeParameterSymbol>.Empty;
        var typeArguments = containingType?.TypeArguments ?? ImmutableArray<ITypeSymbol>.Empty;
        var fromParameterIndex = 0;

        for (var i = 0; i < attributeParameterTypes.Length; i++)
        {
            var attributeType = attributeParameterTypes[i];
            if (i > 0 && TryGetIndexedCallSiteParameterIndex(attributeType, out var index)
                && TryGetTypeMemberContextType(typeParameters, typeArguments, index - 1, out var indexedType))
            {
                resolved.Add(indexedType);
                continue;
            }

            if (i > 0 && ShouldInferFromParameter(attributeType))
            {
                if (TryGetTypeMemberContextType(typeParameters, typeArguments, fromParameterIndex, out var sequentialType))
                {
                    resolved.Add(sequentialType);
                    fromParameterIndex++;
                    continue;
                }
            }

            resolved.Add(attributeType);
        }

        return resolved.ToImmutableArray();
    }

    private static bool TryGetTypeMemberContextType(
        ImmutableArray<ITypeParameterSymbol> typeParameters,
        ImmutableArray<ITypeSymbol> typeArguments,
        int index,
        out ITypeSymbol resolvedType)
    {
        resolvedType = null!;

        if (index < 0 || index >= typeParameters.Length)
            return false;

        if (index < typeArguments.Length && typeArguments[index] is not ITypeParameterSymbol)
            resolvedType = typeArguments[index];
        else
            resolvedType = typeParameters[index];

        return true;
    }

    /// <summary>
    /// Returns the compile-time string value when the expression is a constant string literal.
    /// </summary>
    public static bool TryGetConstantStringValue(
        ExpressionSyntax expression,
        SemanticModel semanticModel,
        System.Threading.CancellationToken cancellationToken,
        out string value)
    {
        value = string.Empty;

        var constant = semanticModel.GetConstantValue(expression, cancellationToken);
        if (constant.HasValue && constant.Value is string text)
        {
            value = text;
            return true;
        }

        if (expression is LiteralExpressionSyntax { Token.RawKind: (int)SyntaxKind.StringLiteralExpression })
        {
            value = semanticModel.GetConstantValue(expression, cancellationToken).Value as string ?? string.Empty;
            return !string.IsNullOrEmpty(value);
        }

        return false;
    }
}

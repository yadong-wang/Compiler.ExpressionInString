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
    /// Determines whether the attribute type argument should be inferred via <see cref="Compiler.ExpressionInString.FromParameter"/>.
    /// </summary>
    public static bool ShouldInferFromParameter(ITypeSymbol type)
    {
        if (type is INamedTypeSymbol named
            && named.Name == "FromParameter"
            && named.ContainingNamespace?.ToDisplayString() == "Compiler.ExpressionInString")
        {
            return true;
        }

        return type.SpecialType == SpecialType.System_Object;
    }

    /// <summary>
    /// Resolves attribute lambda parameter types for a method parameter, substituting
    /// <see cref="Compiler.ExpressionInString.FromParameter"/> with adjacent method argument types.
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
            if (i > 0 && ShouldInferFromParameter(attributeType))
            {
                var contextParameterIndex = expressionParameterIndex + fromParameterIndex + 1;
                fromParameterIndex++;

                if (contextParameterIndex < methodSymbol.Parameters.Length
                    && contextParameterIndex < invocation.ArgumentList.Arguments.Count)
                {
                    var argumentExpression = invocation.ArgumentList.Arguments[contextParameterIndex].Expression;
                    var argumentType = semanticModel.GetTypeInfo(argumentExpression, cancellationToken).Type;
                    if (argumentType is not null && argumentType.SpecialType != SpecialType.System_Object)
                    {
                        resolved.Add(argumentType);
                        continue;
                    }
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
        var fromParameterIndex = 0;

        for (var i = 0; i < attributeParameterTypes.Length; i++)
        {
            var attributeType = attributeParameterTypes[i];
            if (i > 0 && ShouldInferFromParameter(attributeType))
            {
                if (fromParameterIndex < typeParameters.Length)
                {
                    resolved.Add(typeParameters[fromParameterIndex]);
                    fromParameterIndex++;
                    continue;
                }
            }

            resolved.Add(attributeType);
        }

        return resolved.ToImmutableArray();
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

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;

namespace Compiler.ExpressionInString.Analyzers;

/// <summary>
/// A validation result with an optional precise span inside the lambda text.
/// </summary>
internal readonly struct ExpressionValidationDiagnostic
{
    /// <summary>
    /// Initializes a new validation diagnostic.
    /// </summary>
    /// <param name="message">The compiler-style error message.</param>
    /// <param name="spanInLambda">Span relative to the decoded lambda string, or <see langword="null"/> to highlight the whole literal.</param>
    public ExpressionValidationDiagnostic(string message, TextSpan? spanInLambda)
    {
        Message = message;
        SpanInLambda = spanInLambda;
    }

    /// <summary>
    /// The compiler-style error message.
    /// </summary>
    public string Message { get; }

    /// <summary>
    /// Span relative to the decoded lambda string content, or <see langword="null"/> to highlight the whole literal.
    /// </summary>
    public TextSpan? SpanInLambda { get; }
}

/// <summary>
/// Validates lambda text by embedding it into a synthetic compilation and collecting Roslyn diagnostics.
/// </summary>
internal static class ExpressionValidationHelper
{
    /// <summary>
    /// Validates a lambda string against the resolved parameter and return types.
    /// </summary>
    /// <param name="lambdaText">The decoded lambda text from the string literal.</param>
    /// <param name="parameterTypes">Resolved lambda parameter types.</param>
    /// <param name="returnType">The lambda return type.</param>
    /// <param name="compilation">The caller compilation used as a reference context.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>Validation diagnostics with mapped spans when available.</returns>
    public static IEnumerable<ExpressionValidationDiagnostic> Validate(
        string lambdaText,
        ImmutableArray<ITypeSymbol> parameterTypes,
        ITypeSymbol returnType,
        Compilation compilation,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(lambdaText))
        {
            yield return new ExpressionValidationDiagnostic("Expression string cannot be null or whitespace.", spanInLambda: null);
            yield break;
        }

        var validationSource = BuildValidationSource(
            lambdaText,
            parameterTypes,
            returnType,
            out var validationTreePath,
            out var lambdaStartOffset,
            out var syntheticParameterTypeNames);
        ExpressionLambdaSignatureParser.TryGetLambdaParameterNames(lambdaText, out var lambdaParameterNames);
        var parseOptions = GetParseOptions(compilation);
        var validationTree = CSharpSyntaxTree.ParseText(
            validationSource,
            options: parseOptions,
            path: validationTreePath,
            cancellationToken: cancellationToken);

        var validationCompilation = compilation.AddSyntaxTrees(validationTree);

        var diagnostics = validationCompilation
            .GetDiagnostics(cancellationToken)
            .Where(static d => d.Severity >= DiagnosticSeverity.Error && d.Id is not "CS1701" and not "CS1702")
            .Where(d => d.Location.SourceTree == validationTree)
            .Where(static d => !d.GetMessage().Contains("__Validation", StringComparison.Ordinal))
            .Select(d => MapDiagnostic(
                d,
                lambdaStartOffset,
                lambdaText.Length,
                lambdaParameterNames,
                syntheticParameterTypeNames))
            .GroupBy(static d => (d.Message, d.SpanInLambda))
            .Select(static g => g.First())
            .ToArray();

        foreach (var diagnostic in diagnostics)
            yield return diagnostic;
    }

    /// <summary>
    /// Returns C# parse options aligned with the analyzed compilation to avoid mixed language version errors.
    /// </summary>
    private static CSharpParseOptions GetParseOptions(Compilation compilation)
    {
        foreach (var syntaxTree in compilation.SyntaxTrees)
        {
            if (syntaxTree is CSharpSyntaxTree csharpSyntaxTree)
                return csharpSyntaxTree.Options;
        }

        return CSharpParseOptions.Default;
    }

    /// <summary>
    /// Maps a diagnostic from the synthetic validation tree back into the original lambda text.
    /// </summary>
    private static ExpressionValidationDiagnostic MapDiagnostic(
        Diagnostic diagnostic,
        int lambdaStartOffset,
        int lambdaLength,
        string[] lambdaParameterNames,
        IReadOnlyList<string> syntheticParameterTypeNames)
    {
        var message = RewriteDiagnosticMessage(diagnostic.GetMessage(), lambdaParameterNames, syntheticParameterTypeNames);
        var sourceSpan = diagnostic.Location.SourceSpan;
        var lambdaEndOffset = lambdaStartOffset + lambdaLength;

        if (sourceSpan.Start >= lambdaStartOffset && sourceSpan.End <= lambdaEndOffset)
        {
            var spanInLambda = TextSpan.FromBounds(
                sourceSpan.Start - lambdaStartOffset,
                sourceSpan.End - lambdaStartOffset);

            return new ExpressionValidationDiagnostic(message, spanInLambda);
        }

        return new ExpressionValidationDiagnostic(message, spanInLambda: null);
    }

    /// <summary>
    /// Replaces synthetic validation type names with the corresponding lambda parameter identifiers.
    /// </summary>
    private static string RewriteDiagnosticMessage(
        string message,
        string[] lambdaParameterNames,
        IReadOnlyList<string> syntheticParameterTypeNames)
    {
        if (lambdaParameterNames.Length == 0 || syntheticParameterTypeNames.Count == 0)
            return message;

        var rewritten = message;
        var count = Math.Min(lambdaParameterNames.Length, syntheticParameterTypeNames.Count);
        for (var i = 0; i < count; i++)
        {
            var parameterName = lambdaParameterNames[i];
            var syntheticTypeName = syntheticParameterTypeNames[i];
            if (string.IsNullOrWhiteSpace(parameterName)
                || string.IsNullOrWhiteSpace(syntheticTypeName)
                || string.Equals(parameterName, syntheticTypeName, StringComparison.Ordinal))
            {
                continue;
            }

            if (rewritten.Contains(syntheticTypeName, StringComparison.Ordinal))
                rewritten = rewritten.Replace(syntheticTypeName, parameterName);
        }

        return rewritten;
    }

    /// <summary>
    /// Builds a synthetic C# source file that assigns the lambda to a strongly typed <see cref="Func{TResult}"/> variable.
    /// </summary>
    private static string BuildValidationSource(
        string lambdaText,
        ImmutableArray<ITypeSymbol> parameterTypes,
        ITypeSymbol returnType,
        out string treePath,
        out int lambdaStartOffset,
        out IReadOnlyList<string> syntheticParameterTypeNames)
    {
        treePath = "Compiler.ExpressionInString.Validation.generated.cs";
        var builder = new StringBuilder();
        var contextTypes = new List<string>(parameterTypes.Length);

        builder.AppendLine("using System;");
        builder.AppendLine();
        builder.AppendLine("namespace Compiler.ExpressionInString.__Validation");
        builder.AppendLine("{");

        for (var i = 0; i < parameterTypes.Length; i++)
            contextTypes.Add(GetParameterTypeName(parameterTypes[i], i, builder));

        var returnTypeName = GetParameterTypeName(returnType, parameterTypes.Length, builder);
        var genericTypeParameters = CollectGenericTypeParameters(parameterTypes, returnType);

        builder.AppendLine("    internal static class Validator");
        builder.AppendLine("    {");

        if (genericTypeParameters.Count > 0)
        {
            builder.Append("        internal static void Validate<");
            builder.Append(string.Join(", ", genericTypeParameters.Select(static typeParameter => typeParameter.Name)));
            builder.AppendLine(">()");

            foreach (var typeParameter in genericTypeParameters)
            {
                var constraintClause = FormatTypeParameterConstraintClause(typeParameter);
                if (constraintClause.Length > 0)
                    builder.Append("        ").AppendLine(constraintClause);
            }
        }
        else
        {
            builder.AppendLine("        internal static void Validate()");
        }

        builder.AppendLine("        {");

        var funcType = BuildFuncType(contextTypes, returnTypeName);
        builder.Append("            ").Append(funcType).Append(" __func = ");
        lambdaStartOffset = builder.Length;
        builder.Append(lambdaText);
        builder.AppendLine(";");
        builder.AppendLine("        }");
        builder.AppendLine("    }");
        builder.AppendLine("}");

        syntheticParameterTypeNames = contextTypes;
        return builder.ToString();
    }

    /// <summary>
    /// Builds the textual <see cref="Func{TResult}"/> type used by the synthetic validation source.
    /// </summary>
    private static string BuildFuncType(IReadOnlyList<string> parameterTypeNames, string returnTypeName)
    {
        var typeArguments = parameterTypeNames.Concat(new[] { returnTypeName });
        return parameterTypeNames.Count switch
        {
            0 => $"Func<{returnTypeName}>",
            1 => $"Func<{typeArguments.ElementAt(0)}, {returnTypeName}>",
            2 => $"Func<{typeArguments.ElementAt(0)}, {typeArguments.ElementAt(1)}, {returnTypeName}>",
            3 => $"Func<{typeArguments.ElementAt(0)}, {typeArguments.ElementAt(1)}, {typeArguments.ElementAt(2)}, {returnTypeName}>",
            4 => $"Func<{typeArguments.ElementAt(0)}, {typeArguments.ElementAt(1)}, {typeArguments.ElementAt(2)}, {typeArguments.ElementAt(3)}, {returnTypeName}>",
            5 => $"Func<{typeArguments.ElementAt(0)}, {typeArguments.ElementAt(1)}, {typeArguments.ElementAt(2)}, {typeArguments.ElementAt(3)}, {typeArguments.ElementAt(4)}, {returnTypeName}>",
            6 => $"Func<{typeArguments.ElementAt(0)}, {typeArguments.ElementAt(1)}, {typeArguments.ElementAt(2)}, {typeArguments.ElementAt(3)}, {typeArguments.ElementAt(4)}, {typeArguments.ElementAt(5)}, {returnTypeName}>",
            7 => $"Func<{typeArguments.ElementAt(0)}, {typeArguments.ElementAt(1)}, {typeArguments.ElementAt(2)}, {typeArguments.ElementAt(3)}, {typeArguments.ElementAt(4)}, {typeArguments.ElementAt(5)}, {typeArguments.ElementAt(6)}, {returnTypeName}>",
            8 => $"Func<{typeArguments.ElementAt(0)}, {typeArguments.ElementAt(1)}, {typeArguments.ElementAt(2)}, {typeArguments.ElementAt(3)}, {typeArguments.ElementAt(4)}, {typeArguments.ElementAt(5)}, {typeArguments.ElementAt(6)}, {typeArguments.ElementAt(7)}, {returnTypeName}>",
            9 => $"Func<{typeArguments.ElementAt(0)}, {typeArguments.ElementAt(1)}, {typeArguments.ElementAt(2)}, {typeArguments.ElementAt(3)}, {typeArguments.ElementAt(4)}, {typeArguments.ElementAt(5)}, {typeArguments.ElementAt(6)}, {typeArguments.ElementAt(7)}, {typeArguments.ElementAt(8)}, {returnTypeName}>",
            _ => throw new InvalidOperationException("Unsupported lambda parameter count.")
        };
    }

    /// <summary>
    /// Collects generic type parameters that must be declared on the synthetic validator method.
    /// </summary>
    private static List<ITypeParameterSymbol> CollectGenericTypeParameters(
        ImmutableArray<ITypeSymbol> parameterTypes,
        ITypeSymbol returnType)
    {
        var typeParameters = new List<ITypeParameterSymbol>();
        foreach (var type in parameterTypes.Concat(new[] { returnType }))
        {
            if (type is ITypeParameterSymbol typeParameter
                && !typeParameters.Any(existing => SymbolEqualityComparer.Default.Equals(existing, typeParameter)))
            {
                typeParameters.Add(typeParameter);
            }
        }

        return typeParameters;
    }

    /// <summary>
    /// Formats a <c>where</c> clause for a generic type parameter, including all declared constraints.
    /// </summary>
    private static string FormatTypeParameterConstraintClause(ITypeParameterSymbol typeParameter)
    {
        var constraints = new List<string>();

        if (typeParameter.HasReferenceTypeConstraint)
        {
            constraints.Add(typeParameter.ReferenceTypeConstraintNullableAnnotation == NullableAnnotation.Annotated
                ? "class?"
                : "class");
        }
        else if (typeParameter.HasUnmanagedTypeConstraint)
        {
            constraints.Add("unmanaged");
        }
        else if (typeParameter.HasValueTypeConstraint)
        {
            constraints.Add("struct");
        }

        if (typeParameter.HasNotNullConstraint)
            constraints.Add("notnull");

        foreach (var constraintType in typeParameter.ConstraintTypes)
            constraints.Add(constraintType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat));

        if (typeParameter.HasConstructorConstraint)
            constraints.Add("new()");

        return constraints.Count == 0
            ? string.Empty
            : $"where {typeParameter.Name} : {string.Join(", ", constraints)}";
    }

    /// <summary>
    /// Returns a type name usable in generated validation source, emitting stubs for anonymous or inferred types.
    /// </summary>
    private static string GetParameterTypeName(ITypeSymbol type, int index, StringBuilder builder)
    {
        if (type is ITypeParameterSymbol typeParameter)
            return typeParameter.Name;

        if (type is INamedTypeSymbol { IsAnonymousType: true } anonymousType)
            return BuildAnonymousTypeStub(anonymousType, index, builder);

        if (type.TypeKind == TypeKind.Dynamic || type.SpecialType == SpecialType.System_Object)
            return BuildContextStub(index, builder);

        return type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
    }

    /// <summary>
    /// Emits a stub class that mirrors an anonymous type from the call site.
    /// </summary>
    private static string BuildAnonymousTypeStub(INamedTypeSymbol anonymousType, int index, StringBuilder builder)
    {
        var typeName = $"__Context{index}";
        builder.AppendLine($"    internal sealed class {typeName}");
        builder.AppendLine("    {");

        foreach (var property in anonymousType.GetMembers().OfType<IPropertySymbol>())
        {
            var propertyType = property.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            builder.AppendLine($"        public {propertyType} {property.Name} {{ get; set; }}");
        }

        builder.AppendLine("    }");
        return typeName;
    }

    /// <summary>
    /// Emits an empty stub class for types that cannot be named in generated source.
    /// </summary>
    private static string BuildContextStub(int index, StringBuilder builder)
    {
        var typeName = $"__Context{index}";
        builder.AppendLine($"    internal sealed class {typeName}");
        builder.AppendLine("    {");
        builder.AppendLine("    }");
        return typeName;
    }
}

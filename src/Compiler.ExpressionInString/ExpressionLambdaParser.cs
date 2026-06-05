using System;
using System.Linq;
using System.Linq.Expressions;
using System.Text.RegularExpressions;
using System.Linq.Dynamic.Core;

namespace Compiler.ExpressionInString;

/// <summary>
/// Parses lambda text into <see cref="LambdaExpression"/> instances at runtime.
/// </summary>
internal static class ExpressionLambdaParser
{
    private static readonly ParsingConfig Config = new()
    {
        ResolveTypesBySimpleName = true
    };

    /// <summary>
    /// Parses a lambda string with the specified parameter and return types.
    /// </summary>
    /// <param name="parameterTypes">Lambda parameter types in declaration order.</param>
    /// <param name="returnType">The lambda return type.</param>
    /// <param name="lambdaText">The lambda text, for example <c>x => x.Id > 0</c>.</param>
    /// <returns>The parsed lambda expression.</returns>
    public static LambdaExpression Parse(Type[] parameterTypes, Type returnType, string lambdaText)
    {
        if (string.IsNullOrWhiteSpace(lambdaText))
            throw new ArgumentException("Expression string cannot be null or whitespace.", nameof(lambdaText));

        if (parameterTypes.Length > 9)
            throw new NotSupportedException("At most 9 lambda parameters are supported.");

        var funcType = BuildFuncType(parameterTypes, returnType);
        var parameters = CreateParameters(parameterTypes, lambdaText);
        var body = ExtractLambdaBody(lambdaText, parameterTypes.Length);

        return DynamicExpressionParser.ParseLambda(
            funcType,
            Config,
            createParameterCtor: true,
            parameters,
            returnType,
            body);
    }

    /// <summary>
    /// Builds the closed <see cref="Func{TResult}"/> or <see cref="Func{T1, TResult}"/> type for the lambda.
    /// </summary>
    private static Type BuildFuncType(Type[] parameterTypes, Type returnType)
    {
        var typeArguments = parameterTypes.Concat(new[] { returnType }).ToArray();
        var funcArity = typeArguments.Length;
        var funcTypeName = funcArity switch
        {
            1 => "Func`1",
            2 => "Func`2",
            3 => "Func`3",
            4 => "Func`4",
            5 => "Func`5",
            6 => "Func`6",
            7 => "Func`7",
            8 => "Func`8",
            9 => "Func`9",
            10 => "Func`10",
            _ => throw new NotSupportedException($"Unsupported Func arity: {funcArity}.")
        };

        return Type.GetType($"System.{funcTypeName}", throwOnError: true)!
            .MakeGenericType(typeArguments);
    }

    /// <summary>
    /// Creates <see cref="ParameterExpression"/> nodes using names extracted from the lambda signature.
    /// </summary>
    private static ParameterExpression[] CreateParameters(Type[] parameterTypes, string lambdaText)
    {
        if (parameterTypes.Length == 0)
            return Array.Empty<ParameterExpression>();

        var names = ExtractParameterNames(lambdaText, parameterTypes.Length);
        return parameterTypes
            .Select((type, index) => Expression.Parameter(type, names[index]))
            .ToArray();
    }

    /// <summary>
    /// Extracts parameter names from the lambda signature prefix.
    /// </summary>
    private static string[] ExtractParameterNames(string lambdaText, int expectedCount)
    {
        if (expectedCount == 0)
            return Array.Empty<string>();

        if (expectedCount == 1)
        {
            var match = Regex.Match(lambdaText, @"^\s*(?:\(\s*(?<name>\w+)\s*\)|(?<name>\w+))\s*=>");
            if (match.Success)
                return new[] { match.Groups["name"].Value };

            return new[] { "x" };
        }

        var tupleMatch = Regex.Match(lambdaText, @"^\s*\(\s*(?<params>[^)]*)\s*\)\s*=>");
        if (tupleMatch.Success)
        {
            var names = tupleMatch.Groups["params"].Value
                .Split(',')
                .Select(static part => part.Trim())
                .Where(static part => part.Length > 0)
                .ToArray();

            if (names.Length == expectedCount)
                return names;
        }

        return Enumerable.Range(0, expectedCount).Select(static i => i == 0 ? "x" : $"arg{i}").ToArray();
    }

    /// <summary>
    /// Returns the lambda body text that follows the <c>=&gt;</c> token.
    /// </summary>
    private static string ExtractLambdaBody(string lambdaText, int parameterCount)
    {
        if (parameterCount == 0)
        {
            var zeroMatch = Regex.Match(lambdaText, @"^\s*\(\s*\)\s*=>\s*(?<body>.+)$", RegexOptions.Singleline);
            if (zeroMatch.Success)
                return zeroMatch.Groups["body"].Value.Trim();

            throw new ArgumentException("Parameterless expression string must use '() => ...' syntax.", nameof(lambdaText));
        }

        var arrowIndex = lambdaText.IndexOf("=>", StringComparison.Ordinal);
        if (arrowIndex < 0)
            throw new ArgumentException("Expression string must contain '=>'.", nameof(lambdaText));

        return lambdaText.Substring(arrowIndex + 2).Trim();
    }
}

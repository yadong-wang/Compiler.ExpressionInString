using System;
using System.Linq;
using System.Text.RegularExpressions;

namespace Compiler.ExpressionInString.Analyzers;

/// <summary>
/// Parses lambda signature prefixes inside expression strings for completion and span analysis.
/// </summary>
internal static class ExpressionLambdaSignatureParser
{
    /// <summary>
    /// Detects whether the text before the caret ends with a member-access target such as <c>x.</c>.
    /// </summary>
    /// <param name="textBeforeCaret">The decoded lambda text from the start through the caret.</param>
    /// <param name="parameterName">The identifier immediately before the trailing dot.</param>
    /// <returns><see langword="true"/> when a member-access target is detected.</returns>
    public static bool TryGetMemberAccessTarget(string textBeforeCaret, out string parameterName)
    {
        parameterName = string.Empty;
        var match = Regex.Match(textBeforeCaret, @"(?<target>[A-Za-z_][A-Za-z0-9_]*)\.\s*$");
        if (!match.Success)
            return false;

        parameterName = match.Groups["target"].Value;
        return true;
    }

    /// <summary>
    /// Returns the zero-based index of the named lambda parameter in the lambda signature prefix.
    /// </summary>
    /// <param name="lambdaText">The decoded lambda text up to or beyond the caret.</param>
    /// <param name="parameterName">The parameter identifier to locate.</param>
    /// <returns>The parameter index, or <c>-1</c> when not found.</returns>
    public static int GetParameterIndex(string lambdaText, string parameterName)
    {
        var arrowIndex = lambdaText.IndexOf("=>", StringComparison.Ordinal);
        if (arrowIndex < 0)
            return -1;

        var signature = lambdaText.Substring(0, arrowIndex).Trim();
        if (signature == "()")
            return -1;

        if (signature.StartsWith("(", StringComparison.Ordinal) && signature.EndsWith(")", StringComparison.Ordinal))
        {
            var names = signature.Trim('(', ')')
                .Split(',')
                .Select(static part => part.Trim())
                .Where(static part => part.Length > 0)
                .ToArray();

            for (var i = 0; i < names.Length; i++)
            {
                if (string.Equals(names[i], parameterName, StringComparison.Ordinal))
                    return i;
            }

            return -1;
        }

        return string.Equals(signature, parameterName, StringComparison.Ordinal) ? 0 : -1;
    }

    /// <summary>
    /// Parses lambda parameter identifiers from the signature prefix before <c>=&gt;</c>.
    /// </summary>
    /// <param name="lambdaText">The decoded lambda text.</param>
    /// <param name="parameterNames">The parameter identifiers in declaration order.</param>
    /// <returns><see langword="true"/> when a lambda signature prefix is present.</returns>
    public static bool TryGetLambdaParameterNames(string lambdaText, out string[] parameterNames)
    {
        parameterNames = Array.Empty<string>();

        var arrowIndex = lambdaText.IndexOf("=>", StringComparison.Ordinal);
        if (arrowIndex < 0)
            return false;

        var signature = lambdaText.Substring(0, arrowIndex).Trim();
        if (signature.Length == 0)
            return false;

        if (string.Equals(signature, "()", StringComparison.Ordinal))
            return true;

        if (signature.StartsWith("(", StringComparison.Ordinal) && signature.EndsWith(")", StringComparison.Ordinal))
        {
            parameterNames = signature.Substring(1, signature.Length - 2)
                .Split(',')
                .Select(static part => part.Trim())
                .Where(static part => part.Length > 0)
                .ToArray();
            return true;
        }

        parameterNames = new[] { signature };
        return true;
    }
}

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace Compiler.ExpressionInString.Analyzers;

/// <summary>
/// Maps validation spans inside decoded lambda text back to precise locations in the original string literal.
/// </summary>
internal static class ExpressionDiagnosticLocationMapper
{
    /// <summary>
    /// Maps a span inside the lambda text to a <see cref="Location"/> in the caller source file.
    /// </summary>
    /// <param name="argumentSyntax">The original string argument syntax.</param>
    /// <param name="spanInLambda">The span relative to the decoded lambda text.</param>
    /// <param name="lambdaText">The decoded lambda text.</param>
    /// <returns>A source location suitable for reporting diagnostics.</returns>
    public static Location MapToArgumentLocation(ExpressionSyntax argumentSyntax, TextSpan spanInLambda, string lambdaText)
    {
        var adjustedSpan = ExpandMemberAccessSpan(lambdaText, spanInLambda);

        if (argumentSyntax is LiteralExpressionSyntax literal
            && TryMapSpanToLiteralToken(literal, adjustedSpan, out var tokenSpan))
        {
            return Location.Create(literal.SyntaxTree, tokenSpan);
        }

        return argumentSyntax.GetLocation();
    }

    /// <summary>
    /// Expands a member-name span to include the leading dot, so squiggles cover <c>.Member</c> instead of only <c>Member</c>.
    /// </summary>
    internal static TextSpan ExpandMemberAccessSpan(string lambdaText, TextSpan spanInLambda)
    {
        if (spanInLambda.Start > 0
            && spanInLambda.Start <= lambdaText.Length
            && lambdaText[spanInLambda.Start - 1] == '.')
        {
            return TextSpan.FromBounds(spanInLambda.Start - 1, spanInLambda.End);
        }

        return spanInLambda;
    }

    /// <summary>
    /// Maps a span in decoded string content to a span inside the literal token text.
    /// </summary>
    private static bool TryMapSpanToLiteralToken(LiteralExpressionSyntax literal, TextSpan spanInLambda, out TextSpan tokenSpan)
    {
        tokenSpan = default;
        var valueText = literal.Token.ValueText;
        if (spanInLambda.Start < 0 || spanInLambda.End > valueText.Length)
            return false;

        if (!TryMapLogicalCharacterIndexToSource(literal.Token, spanInLambda.Start, out var sourceStart))
            return false;

        if (!TryMapLogicalCharacterIndexToSource(literal.Token, spanInLambda.End, out var sourceEnd))
            return false;

        if (sourceEnd < sourceStart)
            return false;

        tokenSpan = TextSpan.FromBounds(sourceStart, sourceEnd);
        return true;
    }

    /// <summary>
    /// Maps a logical character index (0..valueText.Length) to a source index inside the string token.
    /// An index equal to <c>valueText.Length</c> maps to the source position immediately after the last character.
    /// </summary>
    private static bool TryMapLogicalCharacterIndexToSource(
        SyntaxToken stringToken,
        int logicalCharacterIndex,
        out int sourceIndex)
    {
        sourceIndex = default;
        var raw = stringToken.Text;
        if (raw.Length < 2 || raw[0] != '"')
            return false;

        var logical = 0;
        for (var i = 1; i < raw.Length; i++)
        {
            if (raw[i] == '"' && raw[i - 1] != '\\')
            {
                if (logical == logicalCharacterIndex)
                {
                    sourceIndex = stringToken.SpanStart + i;
                    return true;
                }

                break;
            }

            if (logical == logicalCharacterIndex)
            {
                sourceIndex = stringToken.SpanStart + i;
                return true;
            }

            if (raw[i] == '\\' && i + 1 < raw.Length)
            {
                logical++;
                i++;
                continue;
            }

            logical++;
        }

        return false;
    }
}

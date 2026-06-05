using Compiler.ExpressionInString.Analyzers;
using Microsoft.CodeAnalysis.Text;
using Xunit;

namespace Compiler.ExpressionInString.Tests;

/// <summary>
/// Tests for mapping validation spans back to precise locations inside string literals.
/// </summary>
public class ExpressionDiagnosticLocationMapperTests
{
    /// <summary>
    /// Member-name spans should be expanded to include the leading dot for clearer squiggles.
    /// </summary>
    [Fact]
    public void ExpandMemberAccessSpan_IncludesLeadingDot()
    {
        const string lambda = "(x, arg1, arg2) => x.Id == arg1.Id && x.Nick == arg2.Name";
        var nickIndex = lambda.IndexOf("Nick", StringComparison.Ordinal);
        var span = TextSpan.FromBounds(nickIndex, nickIndex + "Nick".Length);

        var expanded = ExpressionDiagnosticLocationMapper.ExpandMemberAccessSpan(lambda, span);

        Assert.Equal(lambda.IndexOf(".Nick", StringComparison.Ordinal), expanded.Start);
        Assert.Equal(expanded.Start + ".Nick".Length, expanded.End);
    }
}

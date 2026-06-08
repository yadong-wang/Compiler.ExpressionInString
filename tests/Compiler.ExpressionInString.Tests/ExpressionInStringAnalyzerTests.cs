using System.Linq;
using System.Threading.Tasks;
using Compiler.ExpressionInString;
using Compiler.ExpressionInString.Analyzers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;
using Xunit;

namespace Compiler.ExpressionInString.Tests;

/// <summary>
/// Tests for compile-time validation performed by <see cref="ExpressionInStringAnalyzer"/>.
/// </summary>
public class ExpressionInStringAnalyzerTests
{
    private const string Usings = """
        using Compiler.ExpressionInString;

        """;

    private const string StudentType = """
        public class Student
        {
            public int Id { get; set; }
            public string Name { get; set; } = string.Empty;
        }

        """;

    /// <summary>
    /// A valid member access expression should not produce diagnostics.
    /// </summary>
    [Fact]
    public async Task ValidExpression_DoesNotReportDiagnostic()
    {
        var test = Usings + StudentType + """

            public static class TestClass
            {
                public static void Query([ExpressionInString<Student, bool>] string expr)
                {
                    Query("x => x.Id > 0");
                }
            }
            """;

        await VerifyAnalyzerAsync(test);
    }

    /// <summary>
    /// An invalid member name should report <see cref="ExpressionInStringAnalyzer.DiagnosticId"/>.
    /// </summary>
    [Fact]
    public async Task InvalidMemberAccess_ReportsDiagnostic()
    {
        var test = Usings + StudentType + """

            public static class TestClass
            {
                public static void Query([ExpressionInString<Student, bool>] string expr)
                {
                    Query("x => x.No > 0");
                }
            }
            """;

        var expected = new DiagnosticResult(ExpressionInStringAnalyzer.DiagnosticId, DiagnosticSeverity.Error)
            .WithSpan(12, 22, 12, 25);

        await VerifyAnalyzerAsync(test, expected);
    }

    /// <summary>
    /// <see cref="FromParameter"/> should resolve the second lambda parameter from the adjacent argument type.
    /// </summary>
    [Fact]
    public async Task ValidTwoParameterExpressionWithFromParameter_DoesNotReportDiagnostic()
    {
        var test = Usings + StudentType + """

            public static class TestClass
            {
                public static void Query<TArg>([ExpressionInString<Student, FromParameter, bool>] string expr, TArg arg)
                {
                    Query("(x, arg) => x.Id == arg.Id", new { Id = 1 });
                }
            }
            """;

        await VerifyAnalyzerAsync(test);
    }

    /// <summary>
    /// A parameterless lambda must match the declared return type in the attribute.
    /// </summary>
    [Fact]
    public async Task ParameterlessExpression_ValidatesReturnType()
    {
        var test = Usings + """

            public static class TestClass
            {
                public static void Query([ExpressionInString<int>] string expr)
                {
                    Query("() => \"not int\"");
                }
            }
            """;

        var expected = new[]
        {
            new DiagnosticResult(ExpressionInStringAnalyzer.DiagnosticId, DiagnosticSeverity.Error)
                .WithSpan(7, 22, 7, 33),
            new DiagnosticResult(ExpressionInStringAnalyzer.DiagnosticId, DiagnosticSeverity.Error)
                .WithSpan(7, 22, 7, 33)
        };

        await VerifyAnalyzerAsync(test, expected);
    }

    /// <summary>
    /// Invalid member access should highlight only the member token, not the entire string literal.
    /// </summary>
    [Fact]
    public async Task InvalidMemberAccess_ReportsDiagnosticOnMemberNotWholeLiteral()
    {
        const string lambda = "(x, arg1, arg2) => x.Id == arg1.Id && x.Nick == arg2.Name";
        await VerifyMemberDiagnostic(lambda);
    }

    /// <summary>
    /// A property initializer on a generic type should resolve <see cref="FromParameter"/> from type parameters.
    /// </summary>
    [Fact]
    public async Task ValidPropertyInitializerWithFromParameter_DoesNotReportDiagnostic()
    {
        var test = Usings + StudentType + """

            public class Repository<TArg>
            {
                [ExpressionInString<Student, FromParameter, bool>]
                public string Filter { get; set; } = "(x, arg) => x.Id > 0";
            }
            """;

        await VerifyAnalyzerAsync(test);
    }

    /// <summary>
    /// An invalid property initializer on a generic type should report diagnostics.
    /// </summary>
    [Fact]
    public async Task InvalidPropertyInitializerWithFromParameter_ReportsDiagnostic()
    {
        var test = Usings + StudentType + """

            public class Repository<TArg>
            {
                [ExpressionInString<Student, FromParameter, bool>]
                public string Filter { get; set; } = "(x, arg) => x.No > 0";
            }
            """;

        var expected = new DiagnosticResult(ExpressionInStringAnalyzer.DiagnosticId, DiagnosticSeverity.Error)
            .WithSpan(11, 56, 11, 59);

        await VerifyAnalyzerAsync(test, expected);
    }

    /// <summary>
    /// Indexed placeholders on a generic type member should resolve type parameters by position.
    /// </summary>
    [Fact]
    public async Task ValidFieldInitializerWithIndexedFromParameters_DoesNotReportDiagnostic()
    {
        var test = Usings + StudentType + """

            public class Repository<TArg1, TArg2>
            {
                [ExpressionInString<Student, FromParameter2, FromParameter1, bool>]
                public string Filter = "(x, arg2, arg1) => x.Id > 0 && x.Name != null";
            }
            """;

        await VerifyAnalyzerAsync(test);
    }

    /// <summary>
    /// Indexed <see cref="FromParameter2"/> and <see cref="FromParameter1"/> should resolve non-sequential adjacent argument types.
    /// </summary>
    [Fact]
    public async Task ValidMethodExpressionWithIndexedFromParameters_DoesNotReportDiagnostic()
    {
        var test = Usings + StudentType + """

            public static class TestClass
            {
                public static void Query<TArg1, TArg2>(
                    [ExpressionInString<Student, FromParameter2, FromParameter1, bool>] string expr,
                    TArg1 arg1,
                    TArg2 arg2)
                {
                    Query("(x, arg2, arg1) => x.Id == arg2.Id && arg1.Name != null", new { Name = "Alice" }, new { Id = 1 });
                }
            }
            """;

        await VerifyAnalyzerAsync(test);
    }

    /// <summary>
    /// <see cref="FromParameter2"/> on a method should resolve the second adjacent argument type.
    /// </summary>
    [Fact]
    public async Task ValidMethodExpressionWithIndexedFromParameter_DoesNotReportDiagnostic()
    {
        var test = Usings + StudentType + """

            public static class TestClass
            {
                public static void Query<TArg1, TArg2>([ExpressionInString<Student, FromParameter2, bool>] string expr, TArg1 arg1, TArg2 arg2)
                {
                    Query("(x, arg) => arg.Name != null", new { Id = 1 }, new { Name = "Alice" });
                }
            }
            """;

        await VerifyAnalyzerAsync(test);
    }

    /// <summary>
    /// Anonymous argument types resolved via indexed placeholders should allow member access validation.
    /// </summary>
    [Fact]
    public async Task ValidMethodExpressionWithAnonymousIndexedFromParameters_DoesNotReportDiagnostic()
    {
        var test = Usings + StudentType + """

            public static class TestClass
            {
                public static void Query<TArg1, TArg2>(
                    [ExpressionInString<Student, FromParameter1, FromParameter2, bool>] string expr,
                    TArg1 arg1,
                    TArg2 arg2)
                {
                    Query("(x, arg1, arg2) => x.Id == arg1.Id && x.Name == arg2.Name", new { Id = 1 }, new { Name = "Alice" });
                }
            }
            """;

        await VerifyAnalyzerAsync(test);
    }

    /// <summary>
    /// Diagnostic messages should use lambda parameter names instead of synthetic <c>__ContextN</c> type names.
    /// </summary>
    [Fact]
    public async Task InvalidMemberAccess_ReportsDiagnosticUsingLambdaParameterName()
    {
        var test = Usings + StudentType + """

            public static class TestClass
            {
                public static void Query<TArg1, TArg2>(
                    [ExpressionInString<Student, FromParameter1, FromParameter2, bool>] string expr,
                    TArg1 arg1,
                    TArg2 arg2)
                {
                    Query("(x, arg1, arg2) => x.Id == arg1.Name && x.Name == arg2.Name", new { Id = 1 }, new { Name = "Alice" });
                }
            }
            """;

        var expected = new DiagnosticResult(ExpressionInStringAnalyzer.DiagnosticId, DiagnosticSeverity.Error)
            .WithSpan(15, 47, 15, 52)
            .WithArguments("“arg1”未包含“Name”的定义，并且找不到可接受第一个“arg1”类型参数的可访问扩展方法“Name”(是否缺少 using 指令或程序集引用?)");

        await VerifyAnalyzerAsync(test, expected);
    }

    /// <summary>
    /// Member access that is invalid for the resolved adjacent argument type should report diagnostics.
    /// </summary>
    [Fact]
    public async Task InvalidMethodExpressionWithIndexedFromParameters_ReportsDiagnostic()
    {
        var test = Usings + StudentType + """

            public static class TestClass
            {
                public static void Query<TArg1>(
                    [ExpressionInString<Student, FromParameter1, bool>] string expr,
                    TArg1 arg1)
                {
                    Query("(x, arg) => x.Id == arg.Missing", new { Id = 1 });
                }
            }
            """;

        var expected = new DiagnosticResult(ExpressionInStringAnalyzer.DiagnosticId, DiagnosticSeverity.Error)
            .WithSpan(14, 39, 14, 47);

        await VerifyAnalyzerAsync(test, expected);
    }

    /// <summary>
    /// A field initializer on a generic type should resolve multiple <see cref="FromParameter"/> placeholders in order.
    /// </summary>
    [Fact]
    public async Task ValidFieldInitializerWithMultipleFromParameters_DoesNotReportDiagnostic()
    {
        var test = Usings + StudentType + """

            public class Repository<TArg1, TArg2>
            {
                [ExpressionInString<Student, FromParameter, FromParameter, bool>]
                public string Filter = "(x, arg1, arg2) => x.Id > 0 && x.Name != null";
            }
            """;

        await VerifyAnalyzerAsync(test);
    }

    /// <summary>
    /// Assignments to attributed properties should be validated using the declaring type's generic parameters.
    /// </summary>
    [Fact]
    public async Task ValidPropertyAssignmentWithFromParameter_DoesNotReportDiagnostic()
    {
        var test = Usings + StudentType + """

            public class Repository<TArg>
            {
                [ExpressionInString<Student, FromParameter, bool>]
                public string Filter { get; set; } = "(x, arg) => x.Id > 0";

                public void SetFilter()
                {
                    Filter = "(x, arg) => x.Name != null";
                }
            }
            """;

        await VerifyAnalyzerAsync(test);
    }

    /// <summary>
    /// Extra whitespace in the lambda body should not affect precise diagnostic span mapping.
    /// </summary>
    [Fact]
    public async Task InvalidMemberAccess_WithExtraSpaces_ReportsDiagnosticOnMemberAccess()
    {
        const string lambda = "(x, arg1, arg2) => x.Id == arg1.Id      &&     x.Nick == arg2.Name";
        await VerifyMemberDiagnostic(lambda);
    }

    /// <summary>
    /// Asserts that diagnostics for an invalid <c>.Nick</c> member access land on the member span.
    /// </summary>
    private static async Task VerifyMemberDiagnostic(string lambda)
    {
        var memberStart = lambda.IndexOf(".Nick", StringComparison.Ordinal);
        var memberEnd = memberStart + ".Nick".Length;

        var test = Usings + StudentType + $$"""

            public static class TestClass
            {
                public static void Query<TArg1, TArg2>([ExpressionInString<Student, FromParameter, FromParameter, bool>] string expr, TArg1 arg1, TArg2 arg2)
                {
                    Query("{{lambda}}", new { Id = 1 }, new { Name = "Alice" });
                }
            }
            """;

        var literalStart = test.IndexOf('"' + lambda + '"', StringComparison.Ordinal);
        Assert.NotEqual(-1, literalStart);

        var contentStart = literalStart + 1;
        var lineNumber = test.Take(contentStart).Count(static c => c == '\n') + 1;
        var lineStart = test.LastIndexOf('\n', contentStart - 1) + 1;
        var stringContentColumn = contentStart - lineStart + 1;

        var expected = new DiagnosticResult(ExpressionInStringAnalyzer.DiagnosticId, DiagnosticSeverity.Error)
            .WithSpan(lineNumber, stringContentColumn + memberStart, lineNumber, stringContentColumn + memberEnd);

        await VerifyAnalyzerAsync(test, expected);
    }

    /// <summary>
    /// Runs the analyzer against inline test source and compares reported diagnostics.
    /// </summary>
    private static async Task VerifyAnalyzerAsync(string source, params DiagnosticResult[] expected)
    {
        var test = new CSharpAnalyzerTest<ExpressionInStringAnalyzer, DefaultVerifier>
        {
            TestCode = source
        };

        test.TestState.AdditionalReferences.Add(typeof(FromParameter).Assembly.Location);
        test.ExpectedDiagnostics.AddRange(expected);
        await test.RunAsync();
    }
}

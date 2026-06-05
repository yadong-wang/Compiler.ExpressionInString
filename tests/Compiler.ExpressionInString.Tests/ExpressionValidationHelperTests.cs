using System.Collections.Immutable;
using Compiler.ExpressionInString.Analyzers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace Compiler.ExpressionInString.Tests;

/// <summary>
/// Tests for synthetic compilation validation in <see cref="ExpressionValidationHelper"/>.
/// </summary>
public class ExpressionValidationHelperTests
{
    /// <summary>
    /// Validation must not throw when the caller compilation uses a non-default C# language version.
    /// </summary>
    [Fact]
    public void Validate_DoesNotThrowWhenCompilationUsesCSharp12()
    {
        const string source = """
            public class Student
            {
                public int Id { get; set; }
            }
            """;

        var parseOptions = new CSharpParseOptions(LanguageVersion.CSharp12);
        var tree = CSharpSyntaxTree.ParseText(source, parseOptions);
        var compilation = CSharpCompilation.Create(
            "ValidationLanguageVersionTest",
            new[] { tree },
            new[] { MetadataReference.CreateFromFile(typeof(object).Assembly.Location) },
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        var studentType = compilation.GetTypeByMetadataName("Student");
        Assert.NotNull(studentType);

        var parameterTypes = ImmutableArray.Create<ITypeSymbol>(studentType);
        var returnType = compilation.GetSpecialType(SpecialType.System_Boolean);

        var exception = Record.Exception(() =>
            ExpressionValidationHelper.Validate("x => x.Id > 0", parameterTypes, returnType, compilation, default).ToList());

        Assert.Null(exception);
    }
}

using System.Linq.Expressions;
using Compiler.ExpressionInString;
using Xunit;

namespace Compiler.ExpressionInString.Tests;

/// <summary>
/// Tests for runtime parsing of expression strings via <see cref="ExpressionInStringExtensions.ToExpression{TReturn}"/>.
/// </summary>
public class ExpressionParserTests
{
    /// <summary>
    /// Verifies that a parameterless lambda string parses and evaluates correctly.
    /// </summary>
    [Fact]
    public void ToExpression_ParsesParameterlessLambda()
    {
        Expression<Func<int>> expression = "() => 42".ToExpression<int>();
        Assert.Equal(42, expression.Compile()());
    }

    /// <summary>
    /// Verifies that a single-parameter lambda with a <see cref="bool"/> return type parses correctly.
    /// </summary>
    [Fact]
    public void ToExpression_ParsesSingleParameterLambdaWithBoolReturn()
    {
        Expression<Func<Student, bool>> expression = "x => x.Id > 0".ToExpression<Student, bool>();
        Assert.True(expression.Compile()(new Student { Id = 1 }));
        Assert.False(expression.Compile()(new Student { Id = 0 }));
    }

    /// <summary>
    /// Verifies that a two-parameter lambda string parses with the expected parameter types.
    /// </summary>
    [Fact]
    public void ToExpression_ParsesTwoParameterLambdaWithBoolReturn()
    {
        Expression<Func<Student, Arg, bool>> expression =
            "(x, arg) => x.Id == arg.Id".ToExpression<Student, Arg, bool>();

        Assert.True(expression.Compile()(new Student { Id = 1 }, new Arg { Id = 1 }));
    }

    /// <summary>
    /// Verifies that a single-parameter lambda can return a non-<see cref="bool"/> type.
    /// </summary>
    [Fact]
    public void ToExpression_ParsesSingleParameterLambdaWithIntReturn()
    {
        Expression<Func<Student, int>> expression = "x => x.Id".ToExpression<Student, int>();
        Assert.Equal(7, expression.Compile()(new Student { Id = 7 }));
    }

    /// <summary>
    /// Test entity with an identifier property.
    /// </summary>
    private sealed class Student
    {
        public int Id { get; set; }
    }

    /// <summary>
    /// Test context argument type used by multi-parameter lambda tests.
    /// </summary>
    private sealed class Arg
    {
        public int Id { get; set; }
    }
}

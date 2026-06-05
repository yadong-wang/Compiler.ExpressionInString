using System;
using System.Linq.Expressions;

namespace Compiler.ExpressionInString;

/// <summary>
/// Converts string lambda expressions into strongly typed <see cref="Expression"/> trees.
/// The last generic argument is always the lambda return type.
/// </summary>
public static class ExpressionInStringExtensions
{
    /// <summary>
    /// Parses a parameterless lambda string (for example <c>() => 42</c>) into an expression tree.
    /// </summary>
    /// <typeparam name="TReturn">The lambda return type.</typeparam>
    /// <param name="expr">The lambda text.</param>
    /// <returns>A compiled-ready expression tree.</returns>
    public static Expression<Func<TReturn>> ToExpression<TReturn>(this string expr)
        => (Expression<Func<TReturn>>)ExpressionLambdaParser.Parse(Array.Empty<Type>(), typeof(TReturn), expr);

    /// <summary>
    /// Parses a single-parameter lambda string into an expression tree.
    /// </summary>
    /// <typeparam name="T1">The type of the first lambda parameter.</typeparam>
    /// <typeparam name="TReturn">The lambda return type.</typeparam>
    /// <param name="expr">The lambda text.</param>
    /// <returns>A compiled-ready expression tree.</returns>
    public static Expression<Func<T1, TReturn>> ToExpression<T1, TReturn>(this string expr)
        => (Expression<Func<T1, TReturn>>)ExpressionLambdaParser.Parse(new[] { typeof(T1) }, typeof(TReturn), expr);

    /// <summary>
    /// Parses a two-parameter lambda string into an expression tree.
    /// </summary>
    /// <typeparam name="T1">The type of the first lambda parameter.</typeparam>
    /// <typeparam name="T2">The type of the second lambda parameter.</typeparam>
    /// <typeparam name="TReturn">The lambda return type.</typeparam>
    /// <param name="expr">The lambda text.</param>
    /// <returns>A compiled-ready expression tree.</returns>
    public static Expression<Func<T1, T2, TReturn>> ToExpression<T1, T2, TReturn>(this string expr)
        => (Expression<Func<T1, T2, TReturn>>)ExpressionLambdaParser.Parse(new[] { typeof(T1), typeof(T2) }, typeof(TReturn), expr);

    /// <summary>
    /// Parses a three-parameter lambda string into an expression tree.
    /// </summary>
    /// <typeparam name="T1">The type of the first lambda parameter.</typeparam>
    /// <typeparam name="T2">The type of the second lambda parameter.</typeparam>
    /// <typeparam name="T3">The type of the third lambda parameter.</typeparam>
    /// <typeparam name="TReturn">The lambda return type.</typeparam>
    /// <param name="expr">The lambda text.</param>
    /// <returns>A compiled-ready expression tree.</returns>
    public static Expression<Func<T1, T2, T3, TReturn>> ToExpression<T1, T2, T3, TReturn>(this string expr)
        => (Expression<Func<T1, T2, T3, TReturn>>)ExpressionLambdaParser.Parse(new[] { typeof(T1), typeof(T2), typeof(T3) }, typeof(TReturn), expr);

    /// <summary>
    /// Parses a four-parameter lambda string into an expression tree.
    /// </summary>
    /// <typeparam name="T1">The type of the first lambda parameter.</typeparam>
    /// <typeparam name="T2">The type of the second lambda parameter.</typeparam>
    /// <typeparam name="T3">The type of the third lambda parameter.</typeparam>
    /// <typeparam name="T4">The type of the fourth lambda parameter.</typeparam>
    /// <typeparam name="TReturn">The lambda return type.</typeparam>
    /// <param name="expr">The lambda text.</param>
    /// <returns>A compiled-ready expression tree.</returns>
    public static Expression<Func<T1, T2, T3, T4, TReturn>> ToExpression<T1, T2, T3, T4, TReturn>(this string expr)
        => (Expression<Func<T1, T2, T3, T4, TReturn>>)ExpressionLambdaParser.Parse(new[] { typeof(T1), typeof(T2), typeof(T3), typeof(T4) }, typeof(TReturn), expr);

    /// <summary>
    /// Parses a five-parameter lambda string into an expression tree.
    /// </summary>
    /// <typeparam name="T1">The type of the first lambda parameter.</typeparam>
    /// <typeparam name="T2">The type of the second lambda parameter.</typeparam>
    /// <typeparam name="T3">The type of the third lambda parameter.</typeparam>
    /// <typeparam name="T4">The type of the fourth lambda parameter.</typeparam>
    /// <typeparam name="T5">The type of the fifth lambda parameter.</typeparam>
    /// <typeparam name="TReturn">The lambda return type.</typeparam>
    /// <param name="expr">The lambda text.</param>
    /// <returns>A compiled-ready expression tree.</returns>
    public static Expression<Func<T1, T2, T3, T4, T5, TReturn>> ToExpression<T1, T2, T3, T4, T5, TReturn>(this string expr)
        => (Expression<Func<T1, T2, T3, T4, T5, TReturn>>)ExpressionLambdaParser.Parse(new[] { typeof(T1), typeof(T2), typeof(T3), typeof(T4), typeof(T5) }, typeof(TReturn), expr);

    /// <summary>
    /// Parses a six-parameter lambda string into an expression tree.
    /// </summary>
    /// <typeparam name="T1">The type of the first lambda parameter.</typeparam>
    /// <typeparam name="T2">The type of the second lambda parameter.</typeparam>
    /// <typeparam name="T3">The type of the third lambda parameter.</typeparam>
    /// <typeparam name="T4">The type of the fourth lambda parameter.</typeparam>
    /// <typeparam name="T5">The type of the fifth lambda parameter.</typeparam>
    /// <typeparam name="T6">The type of the sixth lambda parameter.</typeparam>
    /// <typeparam name="TReturn">The lambda return type.</typeparam>
    /// <param name="expr">The lambda text.</param>
    /// <returns>A compiled-ready expression tree.</returns>
    public static Expression<Func<T1, T2, T3, T4, T5, T6, TReturn>> ToExpression<T1, T2, T3, T4, T5, T6, TReturn>(this string expr)
        => (Expression<Func<T1, T2, T3, T4, T5, T6, TReturn>>)ExpressionLambdaParser.Parse(new[] { typeof(T1), typeof(T2), typeof(T3), typeof(T4), typeof(T5), typeof(T6) }, typeof(TReturn), expr);

    /// <summary>
    /// Parses a seven-parameter lambda string into an expression tree.
    /// </summary>
    /// <typeparam name="T1">The type of the first lambda parameter.</typeparam>
    /// <typeparam name="T2">The type of the second lambda parameter.</typeparam>
    /// <typeparam name="T3">The type of the third lambda parameter.</typeparam>
    /// <typeparam name="T4">The type of the fourth lambda parameter.</typeparam>
    /// <typeparam name="T5">The type of the fifth lambda parameter.</typeparam>
    /// <typeparam name="T6">The type of the sixth lambda parameter.</typeparam>
    /// <typeparam name="T7">The type of the seventh lambda parameter.</typeparam>
    /// <typeparam name="TReturn">The lambda return type.</typeparam>
    /// <param name="expr">The lambda text.</param>
    /// <returns>A compiled-ready expression tree.</returns>
    public static Expression<Func<T1, T2, T3, T4, T5, T6, T7, TReturn>> ToExpression<T1, T2, T3, T4, T5, T6, T7, TReturn>(this string expr)
        => (Expression<Func<T1, T2, T3, T4, T5, T6, T7, TReturn>>)ExpressionLambdaParser.Parse(new[] { typeof(T1), typeof(T2), typeof(T3), typeof(T4), typeof(T5), typeof(T6), typeof(T7) }, typeof(TReturn), expr);

    /// <summary>
    /// Parses an eight-parameter lambda string into an expression tree.
    /// </summary>
    /// <typeparam name="T1">The type of the first lambda parameter.</typeparam>
    /// <typeparam name="T2">The type of the second lambda parameter.</typeparam>
    /// <typeparam name="T3">The type of the third lambda parameter.</typeparam>
    /// <typeparam name="T4">The type of the fourth lambda parameter.</typeparam>
    /// <typeparam name="T5">The type of the fifth lambda parameter.</typeparam>
    /// <typeparam name="T6">The type of the sixth lambda parameter.</typeparam>
    /// <typeparam name="T7">The type of the seventh lambda parameter.</typeparam>
    /// <typeparam name="T8">The type of the eighth lambda parameter.</typeparam>
    /// <typeparam name="TReturn">The lambda return type.</typeparam>
    /// <param name="expr">The lambda text.</param>
    /// <returns>A compiled-ready expression tree.</returns>
    public static Expression<Func<T1, T2, T3, T4, T5, T6, T7, T8, TReturn>> ToExpression<T1, T2, T3, T4, T5, T6, T7, T8, TReturn>(this string expr)
        => (Expression<Func<T1, T2, T3, T4, T5, T6, T7, T8, TReturn>>)ExpressionLambdaParser.Parse(new[] { typeof(T1), typeof(T2), typeof(T3), typeof(T4), typeof(T5), typeof(T6), typeof(T7), typeof(T8) }, typeof(TReturn), expr);

    /// <summary>
    /// Parses a nine-parameter lambda string into an expression tree.
    /// </summary>
    /// <typeparam name="T1">The type of the first lambda parameter.</typeparam>
    /// <typeparam name="T2">The type of the second lambda parameter.</typeparam>
    /// <typeparam name="T3">The type of the third lambda parameter.</typeparam>
    /// <typeparam name="T4">The type of the fourth lambda parameter.</typeparam>
    /// <typeparam name="T5">The type of the fifth lambda parameter.</typeparam>
    /// <typeparam name="T6">The type of the sixth lambda parameter.</typeparam>
    /// <typeparam name="T7">The type of the seventh lambda parameter.</typeparam>
    /// <typeparam name="T8">The type of the eighth lambda parameter.</typeparam>
    /// <typeparam name="T9">The type of the ninth lambda parameter.</typeparam>
    /// <typeparam name="TReturn">The lambda return type.</typeparam>
    /// <param name="expr">The lambda text.</param>
    /// <returns>A compiled-ready expression tree.</returns>
    public static Expression<Func<T1, T2, T3, T4, T5, T6, T7, T8, T9, TReturn>> ToExpression<T1, T2, T3, T4, T5, T6, T7, T8, T9, TReturn>(this string expr)
        => (Expression<Func<T1, T2, T3, T4, T5, T6, T7, T8, T9, TReturn>>)ExpressionLambdaParser.Parse(new[] { typeof(T1), typeof(T2), typeof(T3), typeof(T4), typeof(T5), typeof(T6), typeof(T7), typeof(T8), typeof(T9) }, typeof(TReturn), expr);
}

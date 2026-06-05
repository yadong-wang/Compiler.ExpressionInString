namespace Compiler.ExpressionInString;

/// <summary>
/// Placeholder type used in <see cref="ExpressionInStringAttribute{T1, T2, TReturn}"/> (and higher arities)
/// to indicate that the corresponding lambda parameter type should be inferred.
/// </summary>
/// <remarks>
/// <para>On a method parameter, the type is inferred from the adjacent method parameter at the call site.</para>
/// <para>On a field or property, the type is inferred from the declaring type's generic type parameters in order.</para>
/// </remarks>
/// <example>
/// Method parameter:
/// <code>
/// void Query&lt;TArg&gt;(
///     [ExpressionInString&lt;Student, FromParameter, bool&gt;] string expr,
///     TArg arg)
/// {
///     Query("(x, arg) => x.Id == arg.Id", new { Id = 1 });
/// }
/// </code>
/// Field or property:
/// <code>
/// class Repository&lt;TArg&gt;
/// {
///     [ExpressionInString&lt;Student, FromParameter, bool&gt;]
///     public string Filter { get; set; } = "(x, arg) => x.Id == arg.Id";
/// }
/// </code>
/// </example>
public sealed class FromParameter;

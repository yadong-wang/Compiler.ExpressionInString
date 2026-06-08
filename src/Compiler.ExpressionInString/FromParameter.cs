namespace Compiler.ExpressionInString;

/// <summary>
/// Placeholder type used in expression-in-string attributes to indicate that the corresponding
/// lambda parameter type should be inferred sequentially.
/// </summary>
/// <remarks>
/// <para>On a method parameter, the type is inferred from the call-site method parameter type, including inferred generic substitutions.</para>
/// <para>On a field or property, the type is inferred from the declaring type generic type parameters in order.</para>
/// <para>Use <see cref="FromParameter1"/> through <see cref="FromParameter9"/> to select a specific call-site parameter by index.</para>
/// </remarks>
public sealed class FromParameter;

/// <summary>
/// Placeholder indicating that the corresponding lambda parameter type should be inferred
/// from the first call-site method parameter after the expression parameter.
/// </summary>
public sealed class FromParameter1;

/// <summary>
/// Placeholder indicating that the corresponding lambda parameter type should be inferred
/// from the second call-site method parameter after the expression parameter.
/// </summary>
public sealed class FromParameter2;

/// <summary>
/// Placeholder indicating that the corresponding lambda parameter type should be inferred
/// from the third call-site method parameter after the expression parameter.
/// </summary>
public sealed class FromParameter3;

/// <summary>
/// Placeholder indicating that the corresponding lambda parameter type should be inferred
/// from the fourth call-site method parameter after the expression parameter.
/// </summary>
public sealed class FromParameter4;

/// <summary>
/// Placeholder indicating that the corresponding lambda parameter type should be inferred
/// from the fifth call-site method parameter after the expression parameter.
/// </summary>
public sealed class FromParameter5;

/// <summary>
/// Placeholder indicating that the corresponding lambda parameter type should be inferred
/// from the sixth call-site method parameter after the expression parameter.
/// </summary>
public sealed class FromParameter6;

/// <summary>
/// Placeholder indicating that the corresponding lambda parameter type should be inferred
/// from the seventh call-site method parameter after the expression parameter.
/// </summary>
public sealed class FromParameter7;

/// <summary>
/// Placeholder indicating that the corresponding lambda parameter type should be inferred
/// from the eighth call-site method parameter after the expression parameter.
/// </summary>
public sealed class FromParameter8;

/// <summary>
/// Placeholder indicating that the corresponding lambda parameter type should be inferred
/// from the ninth call-site method parameter after the expression parameter.
/// </summary>
public sealed class FromParameter9;

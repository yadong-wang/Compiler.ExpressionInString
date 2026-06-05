using System;

namespace Compiler.ExpressionInString;

/// <summary>
/// Marks a <see cref="string"/> parameter, field, or property as a parameterless LINQ lambda expression.
/// The last generic argument is the lambda return type.
/// For IDE syntax highlighting, place a <c>/*lang=c#*/</c> comment immediately before each string literal at the call site.
/// </summary>
/// <typeparam name="TReturn">The lambda return type.</typeparam>
[AttributeUsage(AttributeTargets.Parameter | AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = false, Inherited = false)]
public sealed class ExpressionInStringAttribute<TReturn> : Attribute;

/// <summary>
/// Marks a <see cref="string"/> parameter, field, or property as a single-parameter LINQ lambda expression.
/// The last generic argument is the lambda return type.
/// </summary>
/// <typeparam name="T1">The type of the first lambda parameter.</typeparam>
/// <typeparam name="TReturn">The lambda return type.</typeparam>
[AttributeUsage(AttributeTargets.Parameter | AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = false, Inherited = false)]
public sealed class ExpressionInStringAttribute<T1, TReturn> : Attribute;

/// <summary>
/// Marks a <see cref="string"/> parameter, field, or property as a two-parameter LINQ lambda expression.
/// The last generic argument is the lambda return type.
/// Use <see cref="FromParameter"/> to infer a parameter type from the adjacent method parameter.
/// </summary>
/// <typeparam name="T1">The type of the first lambda parameter.</typeparam>
/// <typeparam name="T2">The type of the second lambda parameter, or <see cref="FromParameter"/>.</typeparam>
/// <typeparam name="TReturn">The lambda return type.</typeparam>
[AttributeUsage(AttributeTargets.Parameter | AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = false, Inherited = false)]
public sealed class ExpressionInStringAttribute<T1, T2, TReturn> : Attribute;

/// <summary>
/// Marks a <see cref="string"/> parameter, field, or property as a three-parameter LINQ lambda expression.
/// The last generic argument is the lambda return type.
/// Use <see cref="FromParameter"/> to infer parameter types from adjacent method parameters.
/// </summary>
/// <typeparam name="T1">The type of the first lambda parameter.</typeparam>
/// <typeparam name="T2">The type of the second lambda parameter, or <see cref="FromParameter"/>.</typeparam>
/// <typeparam name="T3">The type of the third lambda parameter, or <see cref="FromParameter"/>.</typeparam>
/// <typeparam name="TReturn">The lambda return type.</typeparam>
[AttributeUsage(AttributeTargets.Parameter | AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = false, Inherited = false)]
public sealed class ExpressionInStringAttribute<T1, T2, T3, TReturn> : Attribute;

/// <summary>
/// Marks a <see cref="string"/> parameter, field, or property as a four-parameter LINQ lambda expression.
/// The last generic argument is the lambda return type.
/// </summary>
/// <typeparam name="T1">The type of the first lambda parameter.</typeparam>
/// <typeparam name="T2">The type of the second lambda parameter, or <see cref="FromParameter"/>.</typeparam>
/// <typeparam name="T3">The type of the third lambda parameter, or <see cref="FromParameter"/>.</typeparam>
/// <typeparam name="T4">The type of the fourth lambda parameter, or <see cref="FromParameter"/>.</typeparam>
/// <typeparam name="TReturn">The lambda return type.</typeparam>
[AttributeUsage(AttributeTargets.Parameter | AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = false, Inherited = false)]
public sealed class ExpressionInStringAttribute<T1, T2, T3, T4, TReturn> : Attribute;

/// <summary>
/// Marks a <see cref="string"/> parameter, field, or property as a five-parameter LINQ lambda expression.
/// The last generic argument is the lambda return type.
/// </summary>
/// <typeparam name="T1">The type of the first lambda parameter.</typeparam>
/// <typeparam name="T2">The type of the second lambda parameter, or <see cref="FromParameter"/>.</typeparam>
/// <typeparam name="T3">The type of the third lambda parameter, or <see cref="FromParameter"/>.</typeparam>
/// <typeparam name="T4">The type of the fourth lambda parameter, or <see cref="FromParameter"/>.</typeparam>
/// <typeparam name="T5">The type of the fifth lambda parameter, or <see cref="FromParameter"/>.</typeparam>
/// <typeparam name="TReturn">The lambda return type.</typeparam>
[AttributeUsage(AttributeTargets.Parameter | AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = false, Inherited = false)]
public sealed class ExpressionInStringAttribute<T1, T2, T3, T4, T5, TReturn> : Attribute;

/// <summary>
/// Marks a <see cref="string"/> parameter, field, or property as a six-parameter LINQ lambda expression.
/// The last generic argument is the lambda return type.
/// </summary>
/// <typeparam name="T1">The type of the first lambda parameter.</typeparam>
/// <typeparam name="T2">The type of the second lambda parameter, or <see cref="FromParameter"/>.</typeparam>
/// <typeparam name="T3">The type of the third lambda parameter, or <see cref="FromParameter"/>.</typeparam>
/// <typeparam name="T4">The type of the fourth lambda parameter, or <see cref="FromParameter"/>.</typeparam>
/// <typeparam name="T5">The type of the fifth lambda parameter, or <see cref="FromParameter"/>.</typeparam>
/// <typeparam name="T6">The type of the sixth lambda parameter, or <see cref="FromParameter"/>.</typeparam>
/// <typeparam name="TReturn">The lambda return type.</typeparam>
[AttributeUsage(AttributeTargets.Parameter | AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = false, Inherited = false)]
public sealed class ExpressionInStringAttribute<T1, T2, T3, T4, T5, T6, TReturn> : Attribute;

/// <summary>
/// Marks a <see cref="string"/> parameter, field, or property as a seven-parameter LINQ lambda expression.
/// The last generic argument is the lambda return type.
/// </summary>
/// <typeparam name="T1">The type of the first lambda parameter.</typeparam>
/// <typeparam name="T2">The type of the second lambda parameter, or <see cref="FromParameter"/>.</typeparam>
/// <typeparam name="T3">The type of the third lambda parameter, or <see cref="FromParameter"/>.</typeparam>
/// <typeparam name="T4">The type of the fourth lambda parameter, or <see cref="FromParameter"/>.</typeparam>
/// <typeparam name="T5">The type of the fifth lambda parameter, or <see cref="FromParameter"/>.</typeparam>
/// <typeparam name="T6">The type of the sixth lambda parameter, or <see cref="FromParameter"/>.</typeparam>
/// <typeparam name="T7">The type of the seventh lambda parameter, or <see cref="FromParameter"/>.</typeparam>
/// <typeparam name="TReturn">The lambda return type.</typeparam>
[AttributeUsage(AttributeTargets.Parameter | AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = false, Inherited = false)]
public sealed class ExpressionInStringAttribute<T1, T2, T3, T4, T5, T6, T7, TReturn> : Attribute;

/// <summary>
/// Marks a <see cref="string"/> parameter, field, or property as an eight-parameter LINQ lambda expression.
/// The last generic argument is the lambda return type.
/// </summary>
/// <typeparam name="T1">The type of the first lambda parameter.</typeparam>
/// <typeparam name="T2">The type of the second lambda parameter, or <see cref="FromParameter"/>.</typeparam>
/// <typeparam name="T3">The type of the third lambda parameter, or <see cref="FromParameter"/>.</typeparam>
/// <typeparam name="T4">The type of the fourth lambda parameter, or <see cref="FromParameter"/>.</typeparam>
/// <typeparam name="T5">The type of the fifth lambda parameter, or <see cref="FromParameter"/>.</typeparam>
/// <typeparam name="T6">The type of the sixth lambda parameter, or <see cref="FromParameter"/>.</typeparam>
/// <typeparam name="T7">The type of the seventh lambda parameter, or <see cref="FromParameter"/>.</typeparam>
/// <typeparam name="T8">The type of the eighth lambda parameter, or <see cref="FromParameter"/>.</typeparam>
/// <typeparam name="TReturn">The lambda return type.</typeparam>
[AttributeUsage(AttributeTargets.Parameter | AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = false, Inherited = false)]
public sealed class ExpressionInStringAttribute<T1, T2, T3, T4, T5, T6, T7, T8, TReturn> : Attribute;

/// <summary>
/// Marks a <see cref="string"/> parameter, field, or property as a nine-parameter LINQ lambda expression.
/// The last generic argument is the lambda return type.
/// </summary>
/// <typeparam name="T1">The type of the first lambda parameter.</typeparam>
/// <typeparam name="T2">The type of the second lambda parameter, or <see cref="FromParameter"/>.</typeparam>
/// <typeparam name="T3">The type of the third lambda parameter, or <see cref="FromParameter"/>.</typeparam>
/// <typeparam name="T4">The type of the fourth lambda parameter, or <see cref="FromParameter"/>.</typeparam>
/// <typeparam name="T5">The type of the fifth lambda parameter, or <see cref="FromParameter"/>.</typeparam>
/// <typeparam name="T6">The type of the sixth lambda parameter, or <see cref="FromParameter"/>.</typeparam>
/// <typeparam name="T7">The type of the seventh lambda parameter, or <see cref="FromParameter"/>.</typeparam>
/// <typeparam name="T8">The type of the eighth lambda parameter, or <see cref="FromParameter"/>.</typeparam>
/// <typeparam name="T9">The type of the ninth lambda parameter, or <see cref="FromParameter"/>.</typeparam>
/// <typeparam name="TReturn">The lambda return type.</typeparam>
[AttributeUsage(AttributeTargets.Parameter | AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = false, Inherited = false)]
public sealed class ExpressionInStringAttribute<T1, T2, T3, T4, T5, T6, T7, T8, T9, TReturn> : Attribute;

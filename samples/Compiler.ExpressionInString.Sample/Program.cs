using System.Linq.Expressions;
using Compiler.ExpressionInString;

namespace Compiler.ExpressionInString.Sample;
/// <summary>
/// Sample entity used by the expression string demonstrations.
/// </summary>
public class Student
{
    /// <summary>
    /// Gets or sets the student name.
    /// </summary>
    public string Name { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets the student identifier.
    /// </summary>
    public int Id { get; set; }
        /// <summary>
    /// Gets or sets the student class identifier.
    /// </summary>
    public int ClassId { get; set; }
}
/// <summary>
/// Sample entity used by the expression string demonstrations.
/// </summary>
public class Class
{
    /// <summary>
    /// Gets or sets the Class name.
    /// </summary>
    public string Name { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets the Class identifier.
    /// </summary>
    public int Id { get; set; }
}
/// <summary>
/// Demonstrates expression strings on generic type properties with <see cref="FromParameter"/>.
/// </summary>
public class StudentFilterRepository<TArg>
{
    /// <summary>
    /// A filter expression where the second lambda parameter type is inferred from <typeparamref name="TArg"/>.
    /// </summary>
    [ExpressionInString<Student, FromParameter, bool>]
    public string Filter { get; set; } = /*lang=C#*/ "(x, arg) => x.Id > 0 && x.Name.Length > 0";
}
/// <summary>
/// Demonstrates expression strings on a two-generic repository; indexed placeholders map to type parameters by position.
/// </summary>
public class StudentFilterRepository<TArg1, TArg2>
{
    /// <summary>
    /// A filter where lambda parameters map to <typeparamref name="TArg1"/> and <typeparamref name="TArg2"/> by index.
    /// </summary>
    [ExpressionInString<Student, FromParameter1, FromParameter2, bool>]
    public string Filter { get; set; } = /*lang=C#*/ "(x, cla, stu) => x.Id > 0";
}
/// <summary>
/// Demonstrates how to declare and consume <see cref="ExpressionInStringAttribute{TReturn}"/> parameters.
/// </summary>
public static class StudentRepository
{
    /// <summary>
    /// Finds a student using a two-parameter lambda string and a contextual argument type.
    /// </summary>
    public static Student? GetStudentById<TArg>(
        [ExpressionInString<Student, FromParameter, bool>]
        string expr,
        TArg arg)
    {
        Expression<Func<Student, TArg, bool>> predicate = expr.ToExpression<Student, TArg, bool>();
        var students = new List<Student>
        {
            new() { Id = 1, Name = "Alice" },
            new() { Id = 2, Name = "Bob" }
        };
        return students.FirstOrDefault(x => predicate.Compile()(x, arg));
    }
    /// <summary>
    /// Finds a student using a single-parameter lambda string.
    /// </summary>
    public static Student? GetStudentByName(
        [ExpressionInString<Student, bool>]
        string expr)
    {
        Expression<Func<Student, bool>> predicate = expr.ToExpression<Student, bool>();
        var students = new List<Student>
        {
            new() { Id = 1, Name = "Alice" },
            new() { Id = 2, Name = "Bob" }
        };
        return students.FirstOrDefault(predicate.Compile());
    }
    /// <summary>
    /// Finds a student using a three-parameter lambda string with two context arguments
    /// inferred from adjacent call-site parameters via <see cref="FromParameter"/>.
    /// </summary>
    public static Student? GetStudent<TArg1, TArg2>(
        [ExpressionInString<Student, FromParameter, FromParameter, bool>]
        string expr,
        TArg1 arg1,
        TArg2 arg2)
    {
        Expression<Func<Student, TArg1, TArg2, bool>> predicate = expr.ToExpression<Student, TArg1, TArg2, bool>();
        var students = new List<Student>
        {
            new() { Id = 1, Name = "Alice" },
            new() { Id = 2, Name = "Bob" }
        };
        return students.FirstOrDefault(x => predicate.Compile()(x, arg1, arg2));
    }
    /// <summary>
    /// Finds a student by binding lambda context types to specific adjacent arguments
    /// via <see cref="FromParameter1"/> and <see cref="FromParameter2"/>.
    /// </summary>
    public static Student? GetStudentByIndexedArguments<TArg1, TArg2>(
        [ExpressionInString<Student, FromParameter1, FromParameter2, bool>]
        string expr,
        TArg1 arg1,
        TArg2 arg2)
    {
        Expression<Func<Student, TArg1, TArg2, bool>> predicate = expr.ToExpression<Student, TArg1, TArg2, bool>();
        var students = new List<Student>
        {
            new() { Id = 1, Name = "Alice" },
            new() { Id = 2, Name = "Bob" }
        };
        return students.FirstOrDefault(x => predicate.Compile()(x, arg1, arg2));
    }
    /// <summary>
    /// Evaluates a parameterless lambda string that returns an <see cref="int"/>.
    /// </summary>
    public static int GetDefaultId(
        [ExpressionInString<int>]
        string expr)
    {
        Expression<Func<int>> expression = expr.ToExpression<int>();
        return expression.Compile()();
    }
}
/// <summary>
/// Sample entry point for the ExpressionInString demonstrations.
/// </summary>
public static class Program
{
    /// <summary>
    /// Runs the sample queries.
    /// </summary>
    public static void Main()
    {
        // Property with FromParameter resolved from the declaring type's generic argument.
        var repository1 = new StudentFilterRepository<int>
        {
            /*lang=C#*/
            Filter = "(x, arg) => x.Id > 0"
        };
        Console.WriteLine(repository1.Filter);
        var repository2 = new StudentFilterRepository<Class, Student>
        {
            /*lang=C#*/
            Filter = "(x, cla, stu) => x.ClassId == cla.Id && x.Id == stu.Id"
        };
        Console.WriteLine(repository1.Filter);
        // Two-parameter lambda with FromParameter inference for the second argument.
        var byId = StudentRepository.GetStudentById(/*lang=C#*/ "(x, arg) => x.Id == arg.Id", new { Id = 1 });
        Console.WriteLine(byId?.Name ?? "Not found");
        // Single-parameter lambda with a bool return type.
        var byName = StudentRepository.GetStudentByName(/*lang=C#*/ "x => x.Name.Contains(\"Alice\")");
        Console.WriteLine(byName?.Name ?? "Not found");
        // Three-parameter lambda with two inferred context arguments.
        var student = StudentRepository.GetStudent(/*lang=C#*/ "(x, arg1, arg2) => x.Id == arg1.Id && (x.Name == \"Penny\" || x.Name == arg2.Name)", new { Id = 1 }, new { Name = "Alice" });
        Console.WriteLine(student?.Name ?? "Not found");
        // Indexed adjacent-argument placeholders (same as sequential FromParameter, FromParameter here).
        var byIndexedArgs = StudentRepository.GetStudentByIndexedArguments(
            /*lang=C#*/ "(x, arg1, arg2) => x.Id == arg1.Id && x.Name == arg2.Name",
            new { Id = 1 },
            new { Name = "Alice" });
        Console.WriteLine(byIndexedArgs?.Name ?? "Not found");
        // Parameterless lambda returning int.
        var defaultId = StudentRepository.GetDefaultId(/*lang=C#*/ "() => 1");
        Console.WriteLine(defaultId);
    }
}


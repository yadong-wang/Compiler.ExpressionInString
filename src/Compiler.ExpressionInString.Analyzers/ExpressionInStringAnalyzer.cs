using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Compiler.ExpressionInString.Analyzers;

/// <summary>
/// Validates <see cref="Compiler.ExpressionInString.ExpressionInStringAttribute{TReturn}"/> string values at compile time.
/// Reports semantic errors with precise spans inside the string literal when possible.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ExpressionInStringAnalyzer : DiagnosticAnalyzer
{
    /// <summary>
    /// The diagnostic identifier for invalid expression strings.
    /// </summary>
    public const string DiagnosticId = "EIS001";

    private static readonly DiagnosticDescriptor Rule = new(
        id: DiagnosticId,
        title: "Invalid expression string",
        messageFormat: "{0}",
        category: "Compiler.ExpressionInString",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "The string lambda expression is invalid or does not compile against the declared types.");

    /// <inheritdoc/>
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

    /// <inheritdoc/>
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeInvocation, SyntaxKind.InvocationExpression);
        context.RegisterSyntaxNodeAction(AnalyzeAssignment, SyntaxKind.SimpleAssignmentExpression);
        context.RegisterSyntaxNodeAction(AnalyzeVariableInitializer, SyntaxKind.VariableDeclarator);
        context.RegisterSyntaxNodeAction(AnalyzePropertyDeclaration, SyntaxKind.PropertyDeclaration);
    }

    /// <summary>
    /// Analyzes method invocations and validates string literal arguments marked with
    /// <c>ExpressionInStringAttribute</c>.
    /// </summary>
    private static void AnalyzeInvocation(SyntaxNodeAnalysisContext context)
    {
        if (context.Node is not InvocationExpressionSyntax invocation)
            return;

        var semanticModel = context.SemanticModel;
        if (semanticModel.GetSymbolInfo(invocation, context.CancellationToken).Symbol is not IMethodSymbol methodSymbol)
            return;

        for (var parameterIndex = 0; parameterIndex < methodSymbol.Parameters.Length; parameterIndex++)
        {
            var parameter = methodSymbol.Parameters[parameterIndex];
            if (!ExpressionInStringMetadata.TryGetSignature(parameter, out var parameterTypes, out var returnType))
                continue;

            if (parameterIndex >= invocation.ArgumentList.Arguments.Count)
                continue;

            var argumentSyntax = invocation.ArgumentList.Arguments[parameterIndex].Expression;
            if (!ExpressionInStringMetadata.TryGetConstantStringValue(argumentSyntax, semanticModel, context.CancellationToken, out var lambdaText))
                continue;

            var resolvedParameterTypes = ExpressionInStringMetadata.ResolveParameterTypesForInvocation(
                methodSymbol,
                parameterIndex,
                parameterTypes,
                invocation,
                semanticModel,
                context.CancellationToken);

            ValidateExpression(context, argumentSyntax, lambdaText, resolvedParameterTypes, returnType);
        }
    }

    /// <summary>
    /// Analyzes assignments to fields or properties marked with <c>ExpressionInStringAttribute</c>.
    /// </summary>
    private static void AnalyzeAssignment(SyntaxNodeAnalysisContext context)
    {
        if (context.Node is not AssignmentExpressionSyntax assignment)
            return;

        var semanticModel = context.SemanticModel;
        if (semanticModel.GetSymbolInfo(assignment.Left, context.CancellationToken).Symbol is not ISymbol memberSymbol)
            return;

        if (memberSymbol is not (IFieldSymbol or IPropertySymbol))
            return;

        if (!ExpressionInStringMetadata.TryGetSignature(memberSymbol, out var parameterTypes, out var returnType))
            return;

        if (!ExpressionInStringMetadata.TryGetConstantStringValue(assignment.Right, semanticModel, context.CancellationToken, out var lambdaText))
            return;

        var resolvedParameterTypes = ExpressionInStringMetadata.ResolveParameterTypesForTypeMember(
            memberSymbol.ContainingType,
            parameterTypes);

        ValidateExpression(context, assignment.Right, lambdaText, resolvedParameterTypes, returnType);
    }

    /// <summary>
    /// Analyzes field initializer string literals marked with <c>ExpressionInStringAttribute</c>.
    /// </summary>
    private static void AnalyzeVariableInitializer(SyntaxNodeAnalysisContext context)
    {
        if (context.Node is not VariableDeclaratorSyntax declarator
            || declarator.Initializer?.Value is not ExpressionSyntax initializer)
            return;

        var semanticModel = context.SemanticModel;
        if (semanticModel.GetDeclaredSymbol(declarator, context.CancellationToken) is not IFieldSymbol fieldSymbol)
            return;

        if (!ExpressionInStringMetadata.TryGetSignature(fieldSymbol, out var parameterTypes, out var returnType))
            return;

        if (!ExpressionInStringMetadata.TryGetConstantStringValue(initializer, semanticModel, context.CancellationToken, out var lambdaText))
            return;

        var resolvedParameterTypes = ExpressionInStringMetadata.ResolveParameterTypesForTypeMember(
            fieldSymbol.ContainingType,
            parameterTypes);

        ValidateExpression(context, initializer, lambdaText, resolvedParameterTypes, returnType);
    }

    /// <summary>
    /// Analyzes property initializer string literals marked with <c>ExpressionInStringAttribute</c>.
    /// </summary>
    private static void AnalyzePropertyDeclaration(SyntaxNodeAnalysisContext context)
    {
        if (context.Node is not PropertyDeclarationSyntax propertyDeclaration
            || propertyDeclaration.Initializer?.Value is not ExpressionSyntax initializer)
            return;

        var semanticModel = context.SemanticModel;
        if (semanticModel.GetDeclaredSymbol(propertyDeclaration, context.CancellationToken) is not IPropertySymbol propertySymbol)
            return;

        if (!ExpressionInStringMetadata.TryGetSignature(propertySymbol, out var parameterTypes, out var returnType))
            return;

        if (!ExpressionInStringMetadata.TryGetConstantStringValue(initializer, semanticModel, context.CancellationToken, out var lambdaText))
            return;

        var resolvedParameterTypes = ExpressionInStringMetadata.ResolveParameterTypesForTypeMember(
            propertySymbol.ContainingType,
            parameterTypes);

        ValidateExpression(context, initializer, lambdaText, resolvedParameterTypes, returnType);
    }

    /// <summary>
    /// Validates a lambda string and reports diagnostics at the appropriate source locations.
    /// </summary>
    private static void ValidateExpression(
        SyntaxNodeAnalysisContext context,
        ExpressionSyntax expressionSyntax,
        string lambdaText,
        ImmutableArray<ITypeSymbol> resolvedParameterTypes,
        ITypeSymbol returnType)
    {
        var diagnostics = ExpressionValidationHelper.Validate(
            lambdaText,
            resolvedParameterTypes,
            returnType,
            context.SemanticModel.Compilation,
            context.CancellationToken);

        foreach (var diagnostic in diagnostics)
        {
            var location = diagnostic.SpanInLambda is { } spanInLambda
                ? ExpressionDiagnosticLocationMapper.MapToArgumentLocation(expressionSyntax, spanInLambda, lambdaText)
                : expressionSyntax.GetLocation();

            context.ReportDiagnostic(Diagnostic.Create(
                Rule,
                location,
                diagnostic.Message));
        }
    }
}

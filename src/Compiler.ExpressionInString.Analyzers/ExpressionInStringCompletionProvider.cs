using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Composition;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Completion;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Options;
using Microsoft.CodeAnalysis.Text;

namespace Compiler.ExpressionInString.Analyzers;

/// <summary>
/// Provides member completion inside string literals marked with <c>ExpressionInStringAttribute</c>.
/// Triggered when typing <c>.</c> after a lambda parameter identifier, for example <c>x.</c>.
/// </summary>
[ExportCompletionProvider("ExpressionInStringCompletionProvider", LanguageNames.CSharp)]
[Shared]
public sealed class ExpressionInStringCompletionProvider : CompletionProvider
{
    /// <inheritdoc/>
    public override bool ShouldTriggerCompletion(
        SourceText text,
        int caretPosition,
        CompletionTrigger trigger,
        OptionSet options)
    {
        if (trigger.Kind == CompletionTriggerKind.Invoke)
            return IsInsideExpressionInString(text, caretPosition);

        if (trigger.Kind == CompletionTriggerKind.Insertion && trigger.Character == '.')
            return IsInsideExpressionInString(text, caretPosition);

        return false;
    }

    /// <inheritdoc/>
    public override async Task ProvideCompletionsAsync(CompletionContext context)
    {
        var document = context.Document;
        var cancellationToken = context.CancellationToken;
        var sourceText = await document.GetTextAsync(cancellationToken).ConfigureAwait(false);
        var caretPosition = context.Position;

        if (!TryGetStringLiteralContext(document, caretPosition, cancellationToken, out _, out var stringLiteral, out var resolvedParameterTypes)
            || resolvedParameterTypes is not { } parameterTypes)
            return;

        var stringValue = GetPartialStringContent(sourceText, stringLiteral!, caretPosition);
        if (!ExpressionLambdaSignatureParser.TryGetMemberAccessTarget(stringValue, out var parameterName))
            return;

        var parameterIndex = ExpressionLambdaSignatureParser.GetParameterIndex(stringValue, parameterName);
        if (parameterIndex < 0 || parameterIndex >= parameterTypes.Length)
            return;

        var targetType = parameterTypes[parameterIndex];
        if (targetType is null || targetType.TypeKind == TypeKind.Error)
            return;

        foreach (var member in GetMemberCompletions(targetType))
            context.AddItem(member);
    }

    /// <summary>
    /// Returns <see langword="true"/> when the caret is inside an ordinary string literal on the current line.
    /// </summary>
    private static bool IsInsideExpressionInString(SourceText text, int caretPosition)
    {
        if (caretPosition <= 0 || caretPosition > text.Length)
            return false;

        var line = text.Lines.GetLineFromPosition(Math.Min(caretPosition, text.Length - 1));
        var lineText = text.ToString(line.Span);
        var relativePosition = Math.Min(caretPosition - line.Span.Start, lineText.Length);

        var quoteCount = 0;
        for (var i = 0; i < relativePosition; i++)
        {
            if (lineText[i] == '"' && (i == 0 || lineText[i - 1] != '\\'))
                quoteCount++;
        }

        return quoteCount % 2 == 1;
    }

    /// <summary>
    /// Resolves the string literal and resolved lambda parameter types at the caret position.
    /// </summary>
    private static bool TryGetStringLiteralContext(
        Document document,
        int caretPosition,
        CancellationToken cancellationToken,
        out SemanticModel? semanticModel,
        out LiteralExpressionSyntax? stringLiteral,
        out ImmutableArray<ITypeSymbol>? resolvedParameterTypes)
    {
        semanticModel = null;
        stringLiteral = null;
        resolvedParameterTypes = null;

        var syntaxRoot = document.GetSyntaxRootAsync(cancellationToken).GetAwaiter().GetResult();
        if (syntaxRoot is null)
            return false;

        semanticModel = document.GetSemanticModelAsync(cancellationToken).GetAwaiter().GetResult();
        if (semanticModel is null)
            return false;

        var node = syntaxRoot.FindNode(new TextSpan(Math.Min(caretPosition, syntaxRoot.FullSpan.End - 1), 0), getInnermostNodeForTie: true);
        stringLiteral = node.AncestorsAndSelf().OfType<LiteralExpressionSyntax>()
            .FirstOrDefault(static literal => literal.IsKind(SyntaxKind.StringLiteralExpression));

        if (stringLiteral is null)
            return false;

        if (TryGetInvocationContext(stringLiteral, semanticModel, cancellationToken, out resolvedParameterTypes))
            return true;

        if (TryGetTypeMemberContext(stringLiteral, semanticModel, cancellationToken, out resolvedParameterTypes))
            return true;

        return false;
    }

    /// <summary>
    /// Resolves completion context for a string literal passed as a method argument.
    /// </summary>
    private static bool TryGetInvocationContext(
        LiteralExpressionSyntax stringLiteral,
        SemanticModel semanticModel,
        CancellationToken cancellationToken,
        out ImmutableArray<ITypeSymbol>? resolvedParameterTypes)
    {
        resolvedParameterTypes = null;

        var argument = stringLiteral.Ancestors().OfType<ArgumentSyntax>().FirstOrDefault();
        var invocation = argument?.Ancestors().OfType<InvocationExpressionSyntax>().FirstOrDefault();
        if (invocation is null || argument is null)
            return false;

        if (semanticModel.GetSymbolInfo(invocation, cancellationToken).Symbol is not IMethodSymbol methodSymbol)
            return false;

        var argumentIndex = GetArgumentIndex(invocation.ArgumentList, argument);
        if (argumentIndex < 0 || argumentIndex >= methodSymbol.Parameters.Length)
            return false;

        var parameterSymbol = methodSymbol.Parameters[argumentIndex];
        if (!ExpressionInStringMetadata.TryGetSignature(parameterSymbol, out var parameterTypes, out _))
            return false;

        resolvedParameterTypes = ExpressionInStringMetadata.ResolveParameterTypesForInvocation(
            methodSymbol,
            argumentIndex,
            parameterTypes,
            invocation,
            semanticModel,
            cancellationToken);

        return true;
    }

    /// <summary>
    /// Resolves completion context for a string literal used as a field or property initializer or assignment.
    /// </summary>
    private static bool TryGetTypeMemberContext(
        LiteralExpressionSyntax stringLiteral,
        SemanticModel semanticModel,
        CancellationToken cancellationToken,
        out ImmutableArray<ITypeSymbol>? resolvedParameterTypes)
    {
        resolvedParameterTypes = null;
        ISymbol? memberSymbol = null;

        if (stringLiteral.Parent is EqualsValueClauseSyntax equalsValue)
        {
            if (equalsValue.Parent is VariableDeclaratorSyntax declarator)
                memberSymbol = semanticModel.GetDeclaredSymbol(declarator, cancellationToken);
            else if (equalsValue.Parent is PropertyDeclarationSyntax propertyDeclaration)
                memberSymbol = semanticModel.GetDeclaredSymbol(propertyDeclaration, cancellationToken);
        }
        else if (stringLiteral.Parent is AssignmentExpressionSyntax assignment)
            memberSymbol = semanticModel.GetSymbolInfo(assignment.Left, cancellationToken).Symbol;

        if (memberSymbol is not (IFieldSymbol or IPropertySymbol))
            return false;

        if (!ExpressionInStringMetadata.TryGetSignature(memberSymbol, out var parameterTypes, out _))
            return false;

        resolvedParameterTypes = ExpressionInStringMetadata.ResolveParameterTypesForTypeMember(
            memberSymbol.ContainingType,
            parameterTypes);

        return true;
    }

    /// <summary>
    /// Returns the zero-based index of an argument inside an argument list.
    /// </summary>
    private static int GetArgumentIndex(ArgumentListSyntax argumentList, ArgumentSyntax argument)
    {
        for (var i = 0; i < argumentList.Arguments.Count; i++)
        {
            if (argumentList.Arguments[i] == argument)
                return i;
        }

        return -1;
    }

    /// <summary>
    /// Returns the decoded lambda text from the start of the literal through the caret.
    /// </summary>
    private static string GetPartialStringContent(SourceText sourceText, LiteralExpressionSyntax stringLiteral, int caretPosition)
    {
        var token = stringLiteral.Token;
        var contentStart = token.SpanStart + 1;
        var contentEnd = Math.Min(caretPosition, token.Span.End - 1);
        if (contentEnd <= contentStart)
            return string.Empty;

        var raw = sourceText.ToString(TextSpan.FromBounds(contentStart, contentEnd));
        return UnescapeStringPrefix(raw);
    }

    /// <summary>
    /// Decodes a raw string prefix using regular C# string escape rules.
    /// </summary>
    private static string UnescapeStringPrefix(string raw)
    {
        return Regex.Unescape($"\"{raw}\"");
    }

    /// <summary>
    /// Creates completion items for the public members of the target lambda parameter type.
    /// </summary>
    private static IEnumerable<CompletionItem> GetMemberCompletions(ITypeSymbol type)
    {
        foreach (var member in type.GetMembers().OfType<ISymbol>())
        {
            if (member.IsImplicitlyDeclared)
                continue;

            if (member is not (IPropertySymbol or IFieldSymbol or IMethodSymbol { MethodKind: MethodKind.Ordinary }))
                continue;

            if (member.DeclaredAccessibility != Accessibility.Public)
                continue;

            yield return CompletionItem.Create(
                displayText: member.Name,
                sortText: member.Name,
                rules: CompletionItemRules.Default);
        }
    }
}

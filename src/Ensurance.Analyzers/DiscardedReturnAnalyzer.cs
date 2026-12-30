using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace Ensurance.Analyzers;

/// <summary>
/// Gera o erro <c>ENS001</c> quando o retorno de uma cadeia, de uma regra ou de um resultado é descartado: cada chamada
/// devolve um valor novo, e os erros dele se perderiam em silêncio.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
internal sealed class DiscardedReturnAnalyzer : DiagnosticAnalyzer
{
    private static readonly DiagnosticDescriptor Rule = new(
        id: "ENS001",
        title: "Retorno de uma validação descartado",
        messageFormat: "O retorno do tipo '{0}' foi descartado, e os erros de validação dele se perdem. "
            + "Use o retorno ou descarte-o com '_ ='.",
        category: "Usage",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = [Rule];

    public override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        // O código que o dev escreve num arquivo `.razor` só chega ao compilador como código gerado.
        context.ConfigureGeneratedCodeAnalysis(
            GeneratedCodeAnalysisFlags.Analyze | GeneratedCodeAnalysisFlags.ReportDiagnostics);
        context.RegisterOperationAction(ReportDiscard, OperationKind.ExpressionStatement);
    }

    private static void ReportDiscard(OperationAnalysisContext context)
    {
        foreach (var diagnostic in FindDiscard((IExpressionStatementOperation)context.Operation))
        {
            context.ReportDiagnostic(diagnostic);
        }
    }

    // Zero ou um diagnóstico: a lista separa o cálculo do efeito de reportar.
    private static ImmutableArray<Diagnostic> FindDiscard(IExpressionStatementOperation statement)
        => statement.Operation is { Type: { } type } value
            && !StoresValue(value)
            && ValidationTypes.Contains(type)
                ? [Diagnostic.Create(Rule, value.Syntax.GetLocation(), type.ToDisplayString())]
                : [];

    // Uma atribuição também tem valor, mas ele já foi guardado (`e = e.That(...)`, `pedido?.Resultado = ...`) ou descartado
    // de propósito (`_ = ...`).
    private static bool StoresValue(IOperation operation) => operation switch
    {
        IAssignmentOperation               => true,
        IConditionalAccessOperation access => StoresValue(access.WhenNotNull),
        _                                  => false,
    };
}

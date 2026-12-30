using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Ensurance.Tests;

/// <summary>
/// Compila trechos que usam a biblioteca, com nullability habilitada, para os cenários sobre o que compila, o que gera
/// warning e o que não compila.
/// </summary>
internal static class SnippetCompiler
{
    private static readonly ImmutableArray<MetadataReference> References =
    [
        .. ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Append(typeof(EnsureExtensions).Assembly.Location)
            .Distinct()
            .Select(static path => MetadataReference.CreateFromFile(path)),
    ];

    /// <summary>Exige que o trecho compile sem erros nem warnings.</summary>
    internal static void AssertCompiles(string parameters, string statements)
        => Assert.Empty(Diagnose(parameters, statements));

    /// <summary>
    /// Exige que o trecho gere só o diagnóstico esperado: um erro de digitação no trecho não passa por "não compila".
    /// </summary>
    internal static Diagnostic AssertDiagnostic(string expectedId, string parameters, string statements)
    {
        var diagnostic = Assert.Single(Diagnose(parameters, statements));
        Assert.Equal(expectedId, diagnostic.Id);
        return diagnostic;
    }

    /// <summary>
    /// Exige que o trecho compile sem erros nem warnings e que o analisador gere o erro <c>ENS001</c> só nas
    /// expressões esperadas, na ordem.
    /// </summary>
    internal static async Task AssertDiscards(
        string[] expectedExpressions,
        string parameters,
        string statements,
        string header = "")
    {
        var diagnostics = await Analyze(parameters, statements, header);

        Assert.All(diagnostics, static d => Assert.Equal(("ENS001", DiagnosticSeverity.Error), (d.Id, d.Severity)));
        Assert.Equal(
            expectedExpressions,
            diagnostics.OrderBy(static d => d.Location.SourceSpan.Start).Select(SourceTextOf));
    }

    /// <summary>
    /// Exige que o trecho compile sem erros nem warnings e devolve os diagnósticos do analisador. O cabeçalho vai no
    /// início do arquivo, onde o compilador reconhece o código gerado.
    /// </summary>
    internal static async Task<ImmutableArray<Diagnostic>> Analyze(
        string parameters,
        string statements,
        string header = "")
    {
        var compilation = Compile(parameters, statements, header);
        Assert.Empty(WarningsAndErrors(compilation));

        return await compilation.WithAnalyzers(AnalyzerLoader.Load()).GetAnalyzerDiagnosticsAsync();
    }

    private static string SourceTextOf(Diagnostic diagnostic)
        => diagnostic.Location.SourceTree!.GetText().ToString(diagnostic.Location.SourceSpan);

    private static ImmutableArray<Diagnostic> Diagnose(string parameters, string statements)
        => WarningsAndErrors(Compile(parameters, statements));

    private static ImmutableArray<Diagnostic> WarningsAndErrors(CSharpCompilation compilation)
        => [.. compilation.GetDiagnostics().Where(static d => d.Severity >= DiagnosticSeverity.Warning)];

    private static CSharpCompilation Compile(string parameters, string statements, string header = "")
    {
        var source = $$"""
            {{header}}
            using System;
            using Ensurance;

            public static class Snippet
            {
                public static void Run({{parameters}})
                {
                    {{statements}}
                }
            }
            """;

        return CSharpCompilation.Create(
            assemblyName: "Snippet",
            syntaxTrees: [CSharpSyntaxTree.ParseText(source)],
            references: References,
            options: new CSharpCompilationOptions(
                OutputKind.DynamicallyLinkedLibrary,
                nullableContextOptions: NullableContextOptions.Enable));
    }
}

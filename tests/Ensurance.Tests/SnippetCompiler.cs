using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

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

    private static ImmutableArray<Diagnostic> Diagnose(string parameters, string statements)
    {
        var source = $$"""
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

        var compilation = CSharpCompilation.Create(
            assemblyName: "Snippet",
            syntaxTrees: [CSharpSyntaxTree.ParseText(source)],
            references: References,
            options: new CSharpCompilationOptions(
                OutputKind.DynamicallyLinkedLibrary,
                nullableContextOptions: NullableContextOptions.Enable));

        return [.. compilation.GetDiagnostics().Where(static d => d.Severity >= DiagnosticSeverity.Warning)];
    }
}

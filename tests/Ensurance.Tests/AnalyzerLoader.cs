using System.Collections.Immutable;
using System.Reflection;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Ensurance.Tests;

/// <summary>
/// Carrega os analisadores pelo arquivo, como o compilador faz: um analisador sem o atributo de registro não é achado.
/// </summary>
internal static class AnalyzerLoader
{
    internal static ImmutableArray<DiagnosticAnalyzer> Load()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Ensurance.Analyzers.dll");
        Assert.True(File.Exists(path), $"O assembly do analisador não existe: {path}");

        var analyzers = new AnalyzerFileReference(path, new FileLoader()).GetAnalyzers(LanguageNames.CSharp);
        Assert.NotEmpty(analyzers);
        return analyzers;
    }

    private sealed class FileLoader : IAnalyzerAssemblyLoader
    {
        public void AddDependencyLocation(string fullPath) { }

        public Assembly LoadFromPath(string fullPath) => Assembly.LoadFrom(fullPath);
    }
}

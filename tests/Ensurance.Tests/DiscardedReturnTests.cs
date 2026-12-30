namespace Ensurance.Tests;

/// <summary>ensure-pipeline, Requirement: Retorno descartado não compila.</summary>
public sealed class DiscardedReturnTests
{
    [Fact]
    public Task Regra_descartada_dentro_do_lambda()
        => SnippetCompiler.AssertDiscards(
            expectedExpressions: ["x.MaxLength(3)"],
            parameters: "string? nome",
            statements: "_ = nome.Ensure().That(x => { x.MaxLength(3); return x.Filled(); });");

    [Fact]
    public Task Cadeia_descartada()
        => SnippetCompiler.AssertDiscards(
            expectedExpressions: ["e.That(x => x.Filled())"],
            parameters: "string? nome",
            statements: "var e = nome.Ensure(); e.That(x => x.Filled()); e.GetOrThrow();");

    [Fact]
    public Task Resultado_descartado()
        => SnippetCompiler.AssertDiscards(
            expectedExpressions: ["nome.Ensure().That(x => x.Filled()).ToResult()"],
            parameters: "string? nome",
            statements: "nome.Ensure().That(x => x.Filled()).ToResult();");

    [Fact]
    public Task Descarte_explicito()
        => SnippetCompiler.AssertDiscards(
            expectedExpressions: [],
            parameters: "string? nome",
            statements: "_ = nome.Ensure().That(x => x.Filled()).ToResult();");
}

namespace Ensurance.Tests;

/// <summary>ensure-pipeline, Requirement: When não é um ramo.</summary>
public sealed class WhenCriticalTests
{
    [Fact]
    public void Critico_dentro_do_When_para_o_That()
    {
        var documento = "abc";

        // Se o `Modify` rodasse, haveria uma `FormatException`.
        var result = documento.Ensure()
            .That(d => d.NotNull().When(_ => true, n => n.Matches(@"\A\d+\z").Critical()).MaxLength(2))
            .Modify(d => int.Parse(d))
            .ToResult();

        var error = Assert.Single(result.Errors());
        Assert.Equal(("documento", "Ensure.Matches", true), (error.Path, error.Code, error.IsCritical));
    }

    [Fact]
    public void Critico_dentro_do_When_num_Member()
    {
        var input = new { Doc = "abc", Nome = "" };

        var result = input.Ensure()
            .That(p => p
                .Member(x => x.Doc, d => d.When(_ => true, n => n.Matches(@"\A\d+\z").Critical()).MaxLength(2))
                .Member(x => x.Nome, n => n.Filled()))
            .ToResult();

        Assert.Equal(
            [("input.Doc", "Ensure.Matches"), ("input.Nome", "Ensure.Filled")],
            result.Errors().Select(e => (e.Path, e.Code)));
    }
}

namespace Ensurance.Tests;

/// <summary>ensure-pipeline, Requirement: Member.</summary>
public sealed class MemberTests
{
    [Fact]
    public void Membros_irmaos_acumulam()
    {
        var input = new { Id = -1, Nome = "" };

        var result = input.Ensure()
            .That(p => p.Member(x => x.Id, i => i.Positive()).Member(x => x.Nome, n => n.Filled()))
            .ToResult();

        var errors = result.Errors();
        Assert.Equal(
            [("input.Id", "Ensure.Positive"), ("input.Nome", "Ensure.Filled")],
            errors.Select(e => (e.Path, e.Code)));
    }

    [Fact]
    public void Regra_composta_reaproveita_a_validacao_de_um_tipo()
    {
        var input = new Pedido
        {
            Entrega = new() { Cep = "123", Cidade = "Recife" },
            Cobranca = new() { Cep = "456", Cidade = "Olinda" },
        };

        var result = input.Ensure()
            .That(p => p
                .Member(x => x.Entrega, e => e.NotNull().Endereco())
                .Member(x => x.Cobranca, c => c.Endereco()))
            .ToResult();

        var errors = result.Errors();
        Assert.Equal(["input.Entrega.Cep", "input.Cobranca.Cep"], errors.Select(e => e.Path));
    }
}

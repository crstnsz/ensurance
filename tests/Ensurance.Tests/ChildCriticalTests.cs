namespace Ensurance.Tests;

/// <summary>ensure-pipeline, Requirement: Crítico de um filho não sobe.</summary>
public sealed class ChildCriticalTests
{
    [Fact]
    public void Critico_no_Member_nao_impede_o_Modify_do_pai()
    {
        var pedido = new Pedido { Entrega = null, Total = -1 };

        var result = pedido.Ensure()
            .That(p => p.NotNull().Member(x => x.Entrega, e => e.NotNull()))
            .Modify(p => p.Total)
            .That(t => t.Positive())
            .ToResult();

        Assert.Equal(
            [("pedido.Entrega", "Ensure.NotNull", true), ("pedido", "Ensure.Positive", false)],
            result.Errors().Select(e => (e.Path, e.Code, e.IsCritical)));
    }

    [Fact]
    public void Modify_que_le_o_filho_reprovado()
    {
        var pedido = new Pedido { Entrega = null };

        var act = () => pedido.Ensure()
            .That(p => p.NotNull().Member(x => x.Entrega, e => e.NotNull()))
            .Modify(p => p.Entrega!.Cep)
            .ToResult();

        Assert.Throws<NullReferenceException>(act);
    }
}

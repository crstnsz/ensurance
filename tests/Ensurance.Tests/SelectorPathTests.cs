namespace Ensurance.Tests;

/// <summary>
/// Normalização do texto do seletor (design D1), vista pelo <c>Path</c> dos erros. Todo seletor devolve null, para que o
/// <c>NotNull</c> falhe em cada membro.
/// </summary>
public sealed class SelectorPathTests
{
    [Fact]
    public void Formas_de_declarar_o_parametro()
        => AssertPaths(
            ["Nome", "Nome", "Nome", "Nome", "Nome"],
            p => p
                .Member(item => item.Nome, n => n.NotNull())
                .Member((x) => x.Nome, n => n.NotNull())
                .Member(static x => x.Nome, n => n.NotNull())
                .Member((Pedido x) => x.Nome, n => n.NotNull())
                .Member(static (Pedido item) => item.Nome, n => n.NotNull()));

    [Fact]
    public void Operadores_de_null_antes_do_ponto_somem()
        => AssertPaths(
            ["Nome", "Nome", "Entrega.Complemento", "Entrega.Complemento", "Entrega.Complemento"],
            p => p
                .Member(x => x?.Nome, n => n.NotNull())
                .Member(x => x!.Nome, n => n.NotNull())
                .Member(x => x.Entrega?.Complemento, n => n.NotNull())
                .Member(x => x.Entrega!.Complemento, n => n.NotNull())
                .Member(x => x.Entrega!?.Complemento, n => n.NotNull()));

    [Fact]
    public void Operadores_de_null_antes_do_indice_e_no_fim_somem()
        => AssertPaths(
            ["Itens[0]", "Itens[0]", "Itens [0]", "Nome"],
            p => p
                .Member(x => x.Itens?[0], n => n.NotNull())
                .Member(x => x.Itens![0], n => n.NotNull())
                .Member(x => x.Itens! [0], n => n.NotNull())
                .Member(x => x.Nome!, n => n.NotNull()));

    [Fact]
    public void Espacos_em_volta_dos_acessos_somem()
        => AssertPaths(
            ["Nome", "Entrega.Complemento", "Entrega.Complemento", "Entrega.Complemento", "Entrega.Complemento"],
            p => p
                .Member(x =>   x .Nome, n => n.NotNull())
                .Member(x => x. Entrega! . Complemento, n => n.NotNull())
                .Member(x => x.Entrega ?. Complemento, n => n.NotNull())
                .Member(x => x.Entrega !. Complemento, n => n.NotNull())
                .Member(
                    x => x
                        .Entrega!
                        .Complemento,
                    n => n.NotNull()));

    [Fact]
    public void Espacos_internos_sao_mantidos()
        => AssertPaths(
            ["Nome as string", "Nome ?? x.Apelido"],
            p => p
                .Member(x => x.Nome as string, n => n.NotNull())
                .Member(x => x.Nome ?? x.Apelido, n => n.NotNull()));

    [Fact]
    public void Literais_nao_mudam()
        => AssertPaths(
            [
                """Busca("a ?. b")""",
                """Busca("a\" . b")""",
                """Busca('"', "a . b")""",
                """Busca(@"a\"" . b")""",
                """"Busca("""a " . b""")"""",
            ],
            p => p
                .Member(x => x.Busca("a ?. b"), n => n.NotNull())
                .Member(x => x.Busca("a\" . b"), n => n.NotNull())
                .Member(x => x.Busca('"', "a . b"), n => n.NotNull())
                .Member(x => x.Busca(@"a\"" . b"), n => n.NotNull())
                .Member(x => x.Busca("""a " . b"""), n => n.NotNull()));

    [Fact]
    public void Corpo_que_nao_comeca_com_o_parametro_fica_inteiro()
    {
        var xis = new Pedido();

        AssertPaths(
            ["Descarta(x)", "((Pedido)x).Nome", "xis.Nome"],
            p => p
                .Member(x => Descarta(x), n => n.NotNull())
                .Member(x => ((Pedido)x).Nome, n => n.NotNull())
                .Member(x => xis.Nome, n => n.NotNull()));
    }

    [Fact]
    public void Pontos_e_interrogacoes_que_nao_sao_acessos_sao_mantidos()
        => AssertPaths(
            ["Descarta(x.Itens[1 .. 3])", "Junta([.. x.Itens])", "Descarta(x.Total > .5m)", "Descarta(x.Itens ?? [])"],
            p => p
                .Member(x => Descarta(x.Itens[1 .. 3]), n => n.NotNull())
                .Member(x => Junta([.. x.Itens]), n => n.NotNull())
                .Member(x => Descarta(x.Total > .5m), n => n.NotNull())
                .Member(x => Descarta(x.Itens ?? []), n => n.NotNull()));

    [Fact]
    public void Lambda_dentro_do_corpo_e_mantido()
        => AssertPaths(
            ["Linhas.First(i => i.Ativa).Nome"],
            p => p.Member(x => x.Linhas.First(i => i.Ativa).Nome, n => n.NotNull()));

    private static void AssertPaths(
        string[] expected,
        Func<Rules<Pedido, MaybeNull, Step.None>, Rules<Pedido, MaybeNull, Step.None>> members)
    {
        var pedido = new Pedido { Entrega = new(), Itens = [null, null, null], Linhas = [new() { Ativa = true }] };

        var result = pedido.Ensure().That(members).ToResult();

        Assert.Equal(expected.Select(static path => $"pedido.{path}"), result.Errors().Select(static e => e.Path));
    }

    private static object? Descarta(object? valor) => null;

    private static object? Junta(string?[] itens) => null;
}

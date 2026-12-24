using System.Text.RegularExpressions;

namespace Ensurance.Tests;

/// <summary>
/// ensure-rules, Requirements: Limites de tamanho inclusivos; Regras de string: padrão; Padrão string sem
/// backtracking; Regex do dev.
/// </summary>
public sealed class StringRulesTests
{
    [Fact]
    public void MaxLength_no_limite()
    {
        var codigo = "abc";

        var result = codigo.Ensure().That(x => x.MaxLength(3)).ToResult();

        Assert.IsType<Valid<string>>(result);
    }

    [Fact]
    public void MinLength_no_limite()
    {
        var codigo = "abc";

        var result = codigo.Ensure().That(x => x.MinLength(3)).ToResult();

        Assert.IsType<Valid<string>>(result);
    }

    [Fact]
    public void Matches()
    {
        var cep = "12345-678";

        var result = cep.Ensure().That(x => x.Matches(@"\A\d{8}\z")).ToResult();

        var invalid = Assert.IsType<Invalid<string>>(result);
        var error = Assert.Single(invalid.Errors);
        Assert.Equal("Ensure.Matches", error.Code);
    }

    [Fact]
    public async Task Padrao_string_imune_a_backtracking_catastrofico()
    {
        var texto = new string('a', 50_000) + "!";

        // O limite folgado só evita que a suíte trave para sempre se o padrão voltar a usar backtracking.
        var result = await Task
            .Run(() => texto.Ensure().That(x => x.Matches("^(a+)+$")).ToResult())
            .WaitAsync(TimeSpan.FromSeconds(30));

        var invalid = Assert.IsType<Invalid<string>>(result);
        var error = Assert.Single(invalid.Errors);
        Assert.Equal("Ensure.Matches", error.Code);
    }

    [Fact]
    public void Recurso_nao_suportado_no_padrao_string()
    {
        // Com null a regra não avalia o valor: a exceção só pode vir da declaração.
        string? texto = null;

        var act = () => texto.Ensure().That(x => x.Matches("(?=a)b")).ToResult();

        Assert.Throws<NotSupportedException>(act);
    }

    [Fact]
    public void Timeout_de_um_Regex_do_dev()
    {
        var texto = new string('a', 50) + "!";
        var regex = new Regex("^(a+)+$", RegexOptions.None, TimeSpan.FromMilliseconds(10));

        var act = () => texto.Ensure().That(x => x.Matches(regex)).ToResult();

        Assert.Throws<RegexMatchTimeoutException>(act);
    }
}

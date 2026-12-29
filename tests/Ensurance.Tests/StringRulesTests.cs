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

    [Fact]
    public void MaxLength_acima_do_limite()
    {
        var codigo = "abcd";

        var result = codigo.Ensure().That(x => x.MaxLength(3)).ToResult();

        var invalid = Assert.IsType<Invalid<string>>(result);
        var error = Assert.Single(invalid.Errors);
        Assert.Equal("Ensure.MaxLength", error.Code);
    }

    [Fact]
    public void Matches_aprova_texto_que_casa()
    {
        var cep = "12345678";

        var result = cep.Ensure().That(x => x.Matches(@"\A\d{8}\z")).ToResult();

        Assert.IsType<Valid<string>>(result);
    }

    [Fact]
    public void DoesNotMatch_reprova_texto_que_casa()
    {
        var nome = "Ana1";

        var result = nome.Ensure().That(x => x.DoesNotMatch(@"\d")).ToResult();

        var invalid = Assert.IsType<Invalid<string>>(result);
        var error = Assert.Single(invalid.Errors);
        Assert.Equal("Ensure.DoesNotMatch", error.Code);
    }

    [Fact]
    public void DoesNotMatch_aprova_texto_que_nao_casa()
    {
        var nome = "Ana";

        var result = nome.Ensure().That(x => x.DoesNotMatch(@"\d")).ToResult();

        Assert.IsType<Valid<string>>(result);
    }
}

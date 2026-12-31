using System.Text.RegularExpressions;

namespace Ensurance;

/// <summary>Transforma o texto de um seletor (<c>x => x.Entrega?.Cep</c>) no caminho do membro (<c>Entrega.Cep</c>).</summary>
internal static partial class SelectorPath
{
    /// <summary>O trecho que um membro acrescenta ao caminho do pai: <c>.Entrega.Cep</c>.</summary>
    internal static string MemberSegment(string selector) => $".{Normalize(selector)}";

    /// <summary>O mesmo que <see cref="MemberSegment"/>, mas vazio quando o seletor devolve o próprio valor.</summary>
    internal static string CollectionSegment(string selector)
        => IsIdentity(selector) ? "" : MemberSegment(selector);

    private static bool IsIdentity(string selector)
        => Lambda().Match(selector) is { Success: true } lambda
        && CleanAccesses(lambda.Groups["body"].Value) == lambda.Groups["parameter"].Value;

    private static string Normalize(string selector)
        => Lambda().Match(selector) is { Success: true } lambda
            ? WithoutParameter(CleanAccesses(lambda.Groups["body"].Value), lambda.Groups["parameter"].Value)
            : CleanAccesses(selector);

    private static string WithoutParameter(string body, string parameter)
        => body.StartsWith($"{parameter}.", StringComparison.Ordinal)
            ? body[(parameter.Length + 1)..]
            : body;

    private static string CleanAccesses(string body) => Accesses().Replace(body.Trim(), "${keep}");

    [GeneratedRegex(
        """
        ^\s* (?:static\b)? \s*
        (?: (?<parameter>@?\w+) | \( [^=]*? (?<parameter>@?\w+) \s* \) )
        \s* => (?<body>.*)
        """,
        RegexOptions.IgnorePatternWhitespace | RegexOptions.Singleline | RegexOptions.CultureInvariant)]
    private static partial Regex Lambda();

    // Os literais são casados primeiro, inteiros, para que um ponto dentro deles não pareça um acesso a membro.
    // O ponto só é acesso quando vem um nome depois: em `1 .. 3`, `.. x.Itens` e `.5` ele é outra coisa.
    // O `?` de um ternário antes de `[` some junto com os de null: limite aceito no design (Risks, D1).
    [GeneratedRegex(
        """"
          (?<keep> (?<quotes>"{3,}) .*? \k<quotes> )
        | (?<keep> @\$?"(?:[^"]|"")*" )
        | (?<keep> "(?:\\.|[^"\\])*" )
        | (?<keep> '(?:\\.|[^'\\])+' )
        | \s* (?:[?!]\s*)* (?<!\.) (?<keep>\.) \s* (?=[\p{L}_@])
        | ! (?=\s*\??\s*\[)
        | (?<!\?) \? (?=\s*\[)
        | \s* ! $
        """",
        RegexOptions.IgnorePatternWhitespace | RegexOptions.Singleline | RegexOptions.CultureInvariant)]
    private static partial Regex Accesses();
}

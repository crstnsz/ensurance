using System.Collections.Concurrent;
using System.Text.RegularExpressions;

namespace Ensurance;

/// <summary>Um <see cref="Regex"/> por padrão, porque construir um <c>NonBacktracking</c> a cada validação custa caro.</summary>
internal static class RegexCache
{
    private static readonly ConcurrentDictionary<string, Regex> Cache = new();

    // Sem CultureInvariant, um padrão com `(?i)` guardaria a cultura de quem o usou primeiro, para o processo todo.
    private const RegexOptions Options = RegexOptions.NonBacktracking | RegexOptions.CultureInvariant;

    // Sem o timeout explícito, o .NET aplicaria o REGEX_DEFAULT_MATCH_TIMEOUT que a aplicação tiver definido.
    internal static Regex Get(string pattern)
        => Cache.GetOrAdd(pattern, static key => new Regex(key, Options, Regex.InfiniteMatchTimeout));
}

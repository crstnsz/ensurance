using System.Runtime.CompilerServices;

namespace Ensurance;

/// <summary>
/// Ramos de membros e itens tipo-valor. Fica separada de <see cref="BranchExtensions"/> porque as assinaturas só diferem nas
/// restrições dos parâmetros de tipo, e o C# não aceita isso na mesma classe.
/// </summary>
/// <example>
/// <code>
/// var resultado = pedido.Ensure().That(p => p.Member(x => x.Total, t => t.Positive())).ToResult();
/// </code>
/// </example>
public static class BranchValueExtensions
{
    /// <summary>
    /// Valida um membro tipo-valor num ramo independente. Um erro crítico do membro para só o ramo dele: os outros membros e
    /// o valor atual continuam.
    /// </summary>
    /// <param name="rules">As regras do valor atual.</param>
    /// <param name="selector">O membro. O texto do seletor vira o caminho dos erros. Não roda quando o valor é null.</param>
    /// <param name="member">As regras do membro.</param>
    /// <param name="expression">Preenchido pelo compilador com o texto do seletor; não informe.</param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="selector"/> ou <paramref name="member"/> é null, mesmo que o valor também seja.
    /// </exception>
    /// <example>
    /// <code>
    /// // o erro tem Path = "pedido.Total"
    /// var resultado = pedido.Ensure().That(p => p.Member(x => x.Total, t => t.Positive())).ToResult();
    /// </code>
    /// </example>
    public static Rules<T, N, Step.None> Member<T, N, L, TMember, TNullability, TStep>(
        this Rules<T, N, L> rules,
        Func<T, TMember> selector,
        Func<Rules<TMember, NotNull, Step.None>, Rules<TMember, TNullability, TStep>> member,
        [CallerArgumentExpression(nameof(selector))] string expression = "")
        where T : notnull
        where TMember : struct
    {
        ArgumentNullException.ThrowIfNull(selector);
        ArgumentNullException.ThrowIfNull(member);
        return rules.ValidateChild(
            (Selector: selector, Member: member),
            static (value, branch) => branch.Member(ChildBranch.OfValue(branch.Selector(value))).Errors,
            expression,
            SelectorPath.MemberSegment);
    }

    /// <summary>
    /// Valida um membro tipo-valor anulável num ramo independente. Um erro crítico do membro para só o ramo dele: os outros
    /// membros e o valor atual continuam.
    /// </summary>
    /// <param name="rules">As regras do valor atual.</param>
    /// <param name="selector">O membro. O texto do seletor vira o caminho dos erros. Não roda quando o valor é null.</param>
    /// <param name="member">As regras do membro.</param>
    /// <param name="expression">Preenchido pelo compilador com o texto do seletor; não informe.</param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="selector"/> ou <paramref name="member"/> é null, mesmo que o valor também seja.
    /// </exception>
    /// <example>
    /// <code>
    /// var resultado = pedido.Ensure()
    ///     .That(p => p.Member(x => x.Desconto, d => d.NotNull().InRange(0, 100)))
    ///     .ToResult();
    /// </code>
    /// </example>
    public static Rules<T, N, Step.None> Member<T, N, L, TMember, TNullability, TStep>(
        this Rules<T, N, L> rules,
        Func<T, TMember?> selector,
        Func<Rules<TMember, MaybeNull, Step.None>, Rules<TMember, TNullability, TStep>> member,
        [CallerArgumentExpression(nameof(selector))] string expression = "")
        where T : notnull
        where TMember : struct
    {
        ArgumentNullException.ThrowIfNull(selector);
        ArgumentNullException.ThrowIfNull(member);
        return rules.ValidateChild(
            (Selector: selector, Member: member),
            static (value, branch) => branch.Member(ChildBranch.OfNullable(branch.Selector(value))).Errors,
            expression,
            SelectorPath.MemberSegment);
    }

    /// <summary>
    /// Valida cada item tipo-valor de uma coleção num ramo independente. Um erro crítico de um item para só o ramo dele: os
    /// outros itens e o valor atual continuam. Uma coleção null é ignorada.
    /// </summary>
    /// <remarks>A coleção é enumerada uma vez por <c>Each</c>; outras regras de coleção podem enumerá-la de novo.</remarks>
    /// <param name="rules">As regras do valor atual.</param>
    /// <param name="selector">
    /// A coleção, ou <c>x => x</c> quando o valor atual já é ela. O texto do seletor e o índice viram o caminho dos erros. Não
    /// roda quando o valor é null.
    /// </param>
    /// <param name="item">As regras de cada item.</param>
    /// <param name="expression">Preenchido pelo compilador com o texto do seletor; não informe.</param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="selector"/> ou <paramref name="item"/> é null, mesmo que o valor também seja.
    /// </exception>
    /// <example>
    /// <code>
    /// // o erro do segundo item tem Path = "notas[1]"
    /// var resultado = notas.Ensure().That(l => l.Each(x => x, n => n.InRange(0, 10))).ToResult();
    /// </code>
    /// </example>
    public static Rules<T, N, Step.None> Each<T, N, L, TItem, TNullability, TStep>(
        this Rules<T, N, L> rules,
        Func<T, IEnumerable<TItem>?> selector,
        Func<Rules<TItem, NotNull, Step.None>, Rules<TItem, TNullability, TStep>> item,
        [CallerArgumentExpression(nameof(selector))] string expression = "")
        where T : notnull
        where TItem : struct
    {
        ArgumentNullException.ThrowIfNull(selector);
        ArgumentNullException.ThrowIfNull(item);
        return rules.ValidateChild(
            (Selector: selector, ItemRules: item),
            static (value, branch) => ItemBranches.Validate(
                branch.Selector(value),
                branch.ItemRules,
                static (element, itemRules) => itemRules(ChildBranch.OfValue(element)).Errors),
            expression,
            SelectorPath.CollectionSegment);
    }

    /// <summary>
    /// Valida cada item tipo-valor anulável de uma coleção num ramo independente. Um erro crítico de um item para só o ramo
    /// dele: os outros itens e o valor atual continuam. Uma coleção null é ignorada.
    /// </summary>
    /// <remarks>A coleção é enumerada uma vez por <c>Each</c>; outras regras de coleção podem enumerá-la de novo.</remarks>
    /// <param name="rules">As regras do valor atual.</param>
    /// <param name="selector">
    /// A coleção, ou <c>x => x</c> quando o valor atual já é ela. O texto do seletor e o índice viram o caminho dos erros. Não
    /// roda quando o valor é null.
    /// </param>
    /// <param name="item">As regras de cada item.</param>
    /// <param name="expression">Preenchido pelo compilador com o texto do seletor; não informe.</param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="selector"/> ou <paramref name="item"/> é null, mesmo que o valor também seja.
    /// </exception>
    /// <example>
    /// <code>
    /// var resultado = aluno.Ensure()
    ///     .That(a => a.Each(x => x.Notas, n => n.NotNull().InRange(0, 10)))
    ///     .ToResult();
    /// </code>
    /// </example>
    public static Rules<T, N, Step.None> Each<T, N, L, TItem, TNullability, TStep>(
        this Rules<T, N, L> rules,
        Func<T, IEnumerable<TItem?>?> selector,
        Func<Rules<TItem, MaybeNull, Step.None>, Rules<TItem, TNullability, TStep>> item,
        [CallerArgumentExpression(nameof(selector))] string expression = "")
        where T : notnull
        where TItem : struct
    {
        ArgumentNullException.ThrowIfNull(selector);
        ArgumentNullException.ThrowIfNull(item);
        return rules.ValidateChild(
            (Selector: selector, ItemRules: item),
            static (value, branch) => ItemBranches.Validate(
                branch.Selector(value),
                branch.ItemRules,
                static (element, itemRules) => itemRules(ChildBranch.OfNullable(element)).Errors),
            expression,
            SelectorPath.CollectionSegment);
    }
}

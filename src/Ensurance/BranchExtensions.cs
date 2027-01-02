using System.Runtime.CompilerServices;

namespace Ensurance;

/// <summary>
/// Ramos, que validam uma parte do valor, e o <c>When</c>, que aplica regras ao próprio valor só sob uma condição. Os ramos
/// de um membro ou item tipo-valor ficam em <see cref="BranchValueExtensions"/>.
/// </summary>
/// <example>
/// <code>
/// var resultado = pedido.Ensure().That(p => p.Member(x => x.Nome, n => n.Filled())).ToResult();
/// </code>
/// </example>
public static class BranchExtensions
{
    /// <summary>
    /// Valida um membro de referência num ramo independente, tratado sempre como anulável. Um erro crítico do membro para
    /// só o ramo dele: os outros membros e o valor atual continuam.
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
    /// // o erro do Cep tem Path = "pedido.Entrega.Cep"
    /// var resultado = pedido.Ensure()
    ///     .That(p => p
    ///         .Member(x => x.Nome, n => n.Filled())
    ///         .Member(x => x.Entrega, e => e.NotNull().Member(x => x.Cep, c => c.Filled())))
    ///     .ToResult();
    /// </code>
    /// </example>
    public static Rules<T, N, Step.None> Member<T, N, L, TMember, TNullability, TStep>(
        this Rules<T, N, L> rules,
        Func<T, TMember?> selector,
        Func<Rules<TMember, MaybeNull, Step.None>, Rules<TMember, TNullability, TStep>> member,
        [CallerArgumentExpression(nameof(selector))] string expression = "")
        where T : notnull
        where TMember : class
    {
        ArgumentNullException.ThrowIfNull(selector);
        ArgumentNullException.ThrowIfNull(member);
        return rules.ValidateChild(
            (Selector: selector, Member: member),
            static (value, branch) => branch.Member(ChildBranch.OfReference(branch.Selector(value))).Errors,
            expression,
            SelectorPath.MemberSegment);
    }

    /// <summary>
    /// Valida cada item de referência de uma coleção num ramo independente. Um erro crítico de um item para só o ramo dele: os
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
    /// // o erro do quarto item tem Path = "pedido.Itens[3].Nome"
    /// var resultado = pedido.Ensure()
    ///     .That(p => p.Each(x => x.Itens, i => i.NotNull().Member(x => x.Nome, n => n.Filled())))
    ///     .ToResult();
    /// </code>
    /// </example>
    public static Rules<T, N, Step.None> Each<T, N, L, TItem, TNullability, TStep>(
        this Rules<T, N, L> rules,
        Func<T, IEnumerable<TItem?>?> selector,
        Func<Rules<TItem, MaybeNull, Step.None>, Rules<TItem, TNullability, TStep>> item,
        [CallerArgumentExpression(nameof(selector))] string expression = "")
        where T : notnull
        where TItem : class
    {
        ArgumentNullException.ThrowIfNull(selector);
        ArgumentNullException.ThrowIfNull(item);
        return rules.ValidateChild(
            (Selector: selector, ItemRules: item),
            static (value, branch) => ItemBranches.Validate(
                branch.Selector(value),
                branch.ItemRules,
                static (element, itemRules) => itemRules(ChildBranch.OfReference(element)).Errors),
            expression,
            SelectorPath.CollectionSegment);
    }

    /// <summary>
    /// Aplica as regras ao valor atual só quando o predicado é verdadeiro, como um <c>if</c>. Um erro crítico dentro dele tem o
    /// mesmo efeito que teria fora: direto num <c>That</c>, para o resto dele e impede os <c>Modify</c> seguintes; num membro
    /// ou item, para só o ramo deles.
    /// </summary>
    /// <remarks>
    /// O predicado roda mesmo que um membro ou um item já tenha falhado, e uma exceção dele sobe: proteja o que ele lê com
    /// <c>?.</c>. Um <c>NotNull()</c> dentro do <c>When</c> não torna o tipo não anulável depois dele.
    /// <para>
    /// Com o valor null, o <c>When</c> inteiro é pulado, e um <c>NotNull()</c> ou <c>Filled()</c> dentro dele não acusa o null.
    /// Para exigir um campo sob condição, use o <c>When</c> no objeto, com um <c>Member</c> dentro, como no exemplo.
    /// </para>
    /// </remarks>
    /// <param name="rules">As regras do valor atual.</param>
    /// <param name="predicate">A condição. Não roda quando o valor é null nem depois de um erro crítico do próprio valor.</param>
    /// <param name="then">As regras aplicadas quando a condição é verdadeira.</param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="predicate"/> ou <paramref name="then"/> é null, mesmo que o valor também seja ou que a condição seja
    /// falsa.
    /// </exception>
    /// <example>
    /// <code>
    /// // o Cnpj só é exigido de uma pessoa jurídica
    /// var resultado = cadastro.Ensure()
    ///     .That(c => c.When(x => x.Tipo == TipoPessoa.Juridica, pj => pj.Member(x => x.Cnpj, n => n.Filled())))
    ///     .ToResult();
    /// </code>
    /// </example>
    public static Rules<T, N, Step.None> When<T, N, L, TNullability, TStep>(
        this Rules<T, N, L> rules,
        Func<T, bool> predicate,
        Func<Rules<T, N, Step.None>, Rules<T, TNullability, TStep>> then)
        where T : notnull
    {
        ArgumentNullException.ThrowIfNull(predicate);
        ArgumentNullException.ThrowIfNull(then);
        return rules.ApplyWhen(predicate, then);
    }
}

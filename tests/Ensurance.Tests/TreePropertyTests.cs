using CsCheck;
using static Ensurance.Tests.ChainModel;
using static Ensurance.Tests.TreeModel;

namespace Ensurance.Tests;

/// <summary>Árvores aleatórias de <c>Member</c> comparadas com o <see cref="TreeModel"/> (design D24).</summary>
public sealed class TreePropertyTests
{
    private const int MaxDepth = 3;

    // Poucos caracteres e limites pequenos, para que cada regra aprove e reprove com frequência.
    private static readonly Gen<string?> Values =
        Gen.OneOf(Gen.Const((string?)null), Gen.String[Gen.Char["a01 "], 0, 5].Select(static text => (string?)text));

    private static readonly Gen<TreeStep> RuleSteps =
        Gen.Select(
            Gen.Enum<RuleName>(),
            Gen.Int[0, 5],
            Gen.Bool,
            static (rule, limit, isCritical) => (TreeStep)new RuleStep(new(rule, limit, isCritical)));

    private static readonly Gen<TreeStep> NumberSteps =
        Gen.Select(
            Gen.Enum<NumberMember>(),
            Gen.Int[1, 5],
            Gen.Bool,
            static (member, max, isCritical) => (TreeStep)new NumberStep(member, max, isCritical));

    // Uma regra que nunca falha no fim de cada ramo dá a todos o mesmo último passo, que o tipo do lambda exige.
    private static readonly TreeStep AlwaysApproved =
        new RuleStep(new(RuleName.MaxLength, int.MaxValue, IsCritical: false));

    private static readonly Gen<(string? Value, TreeStep[] Steps)> Trees = Gen.Select(Values, StepsOf(MaxDepth));

    [Fact]
    public void Arvore_aleatoria_devolve_os_mesmos_erros_que_o_modelo()
        => Trees.Sample(
            static tree => Assert.Equal(
                Run(tree.Value, "input", tree.Steps, errorAfterModify: "Ensure.MinLength"),
                RunLibrary(tree.Value, tree.Steps)),
            iter: 20_000);

    private static Gen<TreeStep[]> StepsOf(int depth) => depth == 0
        ? Gen.OneOf(RuleSteps, NumberSteps).Array[0, 3]
        : Gen.OneOf(RuleSteps, NumberSteps, TextSteps(depth - 1)).Array[0, 4];

    private static Gen<TreeStep> TextSteps(int depth)
        => Gen.Select(
            Gen.Enum<TextMember>(),
            StepsOf(depth),
            static (member, steps) => (TreeStep)new TextStep(member, steps));

    // O `Modify` devolve um texto que o `MinLength` reprova: o erro só falta quando um crítico da raiz cancelou a cadeia.
    private static string RunLibrary(string? input, TreeStep[] steps)
        => steps.Any(IsHardening)
            ? Observe(input.Ensure().That(r => Apply<NotNull>(r, steps)).Modify(x => "").That(x => x.MinLength(1)).ToResult())
            : Observe(input.Ensure().That(r => Apply<MaybeNull>(r, steps)).Modify(x => "").That(x => x.MinLength(1)).ToResult());

    private static bool IsHardening(TreeStep step)
        => step is RuleStep { Call.Rule: RuleName.NotNull or RuleName.Filled };

    private static Rules<string, TFinal, Step.Rule> Apply<TFinal>(object start, TreeStep[] steps)
        => (Rules<string, TFinal, Step.Rule>)steps.Append(AlwaysApproved).Aggregate(start, ApplyNext);

    private static object ApplyNext(object rules, TreeStep step) => rules switch
    {
        Rules<string, MaybeNull, Step.None> typed => Call(typed, step),
        Rules<string, MaybeNull, Step.Rule> typed => Call(typed, step),
        Rules<string, NotNull, Step.None> typed   => Call(typed, step),
        Rules<string, NotNull, Step.Rule> typed   => Call(typed, step),
        _                                         => throw new ArgumentOutOfRangeException(nameof(rules)),
    };

    private static object Call<N, L>(Rules<string, N, L> rules, TreeStep step) => step switch
    {
        RuleStep { Call: var call }                    => CallRule(rules, call),
        TextStep text when text.Steps.Any(IsHardening) => CallText<N, L, NotNull>(rules, text),
        TextStep text                                  => CallText<N, L, MaybeNull>(rules, text),
        NumberStep number                              => CallNumber(rules, number),
        _                                              => throw new ArgumentOutOfRangeException(nameof(step)),
    };

    private static object CallText<N, L, TFinal>(Rules<string, N, L> rules, TextStep step) => step.Member switch
    {
        TextMember.Tail     => rules.Member(x => x.Tail(), c => Apply<TFinal>(c, step.Steps)),
        TextMember.Reversed => rules.Member(x => Reversed(x), c => Apply<TFinal>(c, step.Steps)),
        _                   => throw new ArgumentOutOfRangeException(nameof(step)),
    };

    private static object CallNumber<N, L>(Rules<string, N, L> rules, NumberStep step) => step.Member switch
    {
        NumberMember.Length     => rules.Member(x => x.Length, n => Mark(n.InRange(1, step.Max), step.IsCritical)),
        NumberMember.FirstDigit => rules.Member(x => x.FirstDigit(), n => Mark(n.InRange(1, step.Max), step.IsCritical)),
        _                       => throw new ArgumentOutOfRangeException(nameof(step)),
    };

    private static object CallRule<N, L>(Rules<string, N, L> rules, RuleCall call) => call.Rule switch
    {
        RuleName.NotNull    => Mark(rules.NotNull(), call.IsCritical),
        RuleName.Filled     => Mark(rules.Filled(), call.IsCritical),
        RuleName.MinLength  => Mark(rules.MinLength(call.Limit), call.IsCritical),
        RuleName.MaxLength  => Mark(rules.MaxLength(call.Limit), call.IsCritical),
        RuleName.OnlyDigits => Mark(rules.Matches(@"\A[0-9]+\z"), call.IsCritical),
        _                   => throw new ArgumentOutOfRangeException(nameof(call)),
    };

    private static Rules<T, N, Step.Rule> Mark<T, N>(Rules<T, N, Step.Rule> rules, bool isCritical)
        where T : notnull
        => isCritical ? rules.Critical() : rules;

    private static string Observe<T>(EnsureResult<T> result)
        => string.Join(", ", result switch
        {
            Invalid<T> invalid => invalid.Errors.Select(static e => $"{e.Path} {Describe(e.Code, e.IsCritical)}"),
            _                  => [],
        });
}

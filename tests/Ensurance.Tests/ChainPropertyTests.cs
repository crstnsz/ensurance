using CsCheck;
using static Ensurance.Tests.ChainModel;

namespace Ensurance.Tests;

/// <summary>Cadeias aleatórias comparadas com o <see cref="ChainModel"/> (design D24).</summary>
public sealed class ChainPropertyTests
{
    // Poucos caracteres e limites pequenos, para que cada regra aprove e reprove com frequência.
    private static readonly Gen<string?> Values =
        Gen.OneOf(Gen.Const((string?)null), Gen.String[Gen.Char["a1 "], 0, 4].Select(static text => (string?)text));

    private static readonly Gen<RuleCall> Calls =
        Gen.Select(
            Gen.Enum<RuleName>(),
            Gen.Int[0, 4],
            Gen.Bool,
            static (rule, limit, isCritical) => new RuleCall(rule, limit, isCritical));

    private static readonly Gen<(string? Value, RuleCall[][] Stages)> Chains =
        Gen.Select(Values, Calls.Array[1, 4].Array[1, 4]);

    [Fact]
    public void Cadeia_aleatoria_devolve_o_mesmo_que_o_modelo()
        => Chains.Sample(
            static chain => Assert.Equal(Run(chain.Value, chain.Stages), RunLibrary(chain.Value, chain.Stages)),
            iter: 20_000);

    private static Outcome RunLibrary(string? value, RuleCall[][] stages)
        => Continue(value.Ensure(), stages);

    // O marcador de nullability muda no meio da cadeia, e o tipo do lambda precisa ser conhecido antes de ele rodar: por
    // isso há uma versão para cada marcador.
    private static Outcome Continue(Ensuring<string, MaybeNull> chain, RuleCall[][] stages) => stages switch
    {
        []                                                    => Observe(chain.ToResult()),
        [var stage, .. var rest] when stage.Any(IsHardening)  => Continue(chain.That(r => Apply<NotNull>(r, stage)), rest),
        [var stage, .. var rest]                              => Continue(chain.That(r => Apply<MaybeNull>(r, stage)), rest),
    };

    private static Outcome Continue(Ensuring<string, NotNull> chain, RuleCall[][] stages) => stages switch
    {
        []                       => Observe(chain.ToResult()),
        [var stage, .. var rest] => Continue(chain.That(r => Apply<NotNull>(r, stage)), rest),
    };

    private static bool IsHardening(RuleCall call)
        => call.Rule is RuleName.NotNull or RuleName.Filled;

    private static Rules<string, TFinal, Step.Rule> Apply<TFinal>(object start, RuleCall[] stage)
        => (Rules<string, TFinal, Step.Rule>)stage.Aggregate(start, ApplyNext);

    private static object ApplyNext(object rules, RuleCall call) => rules switch
    {
        Rules<string, MaybeNull, Step.None> typed => Call(typed, call),
        Rules<string, MaybeNull, Step.Rule> typed => Call(typed, call),
        Rules<string, NotNull, Step.None> typed   => Call(typed, call),
        Rules<string, NotNull, Step.Rule> typed   => Call(typed, call),
        _                                         => throw new ArgumentOutOfRangeException(nameof(rules)),
    };

    private static object Call<N, L>(Rules<string, N, L> rules, RuleCall call) => call.Rule switch
    {
        RuleName.NotNull    => Mark(rules.NotNull(), call),
        RuleName.Filled     => Mark(rules.Filled(), call),
        RuleName.MinLength  => Mark(rules.MinLength(call.Limit), call),
        RuleName.MaxLength  => Mark(rules.MaxLength(call.Limit), call),
        RuleName.OnlyDigits => Mark(rules.Matches(@"\A[0-9]+\z"), call),
        _                   => throw new ArgumentOutOfRangeException(nameof(call)),
    };

    private static object Mark<N>(Rules<string, N, Step.Rule> rules, RuleCall call)
        => call.IsCritical ? rules.Critical() : rules;

    private static Outcome Observe<T>(EnsureResult<T> result) => result switch
    {
        Valid<T> valid     => new(Errors: "", valid.Value as string),
        Invalid<T> invalid => new(string.Join(", ", invalid.Errors.Select(static e => Describe(e.Code, e.IsCritical))), Value: null),
        _                  => throw new ArgumentOutOfRangeException(nameof(result)),
    };
}

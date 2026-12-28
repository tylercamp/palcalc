using PalCalc.Model;
using PalCalc.Solver.PalReference;
using PalCalc.Solver.PalReference.Properties;
using PalCalc.Solver.Processing.Attacks;
using PalCalc.Solver.Processing.Search;
using PalCalc.Solver.ResultPruning;
using PalCalc.Solver.Utils;

namespace PalCalc.Solver.Processing;

/// <summary>
/// Builds and reduces the owned and wild candidates which seed a solver run.
/// </summary>
internal sealed class InitialPalBuilder(
    BreedingSolverSettings settings,
    BreedingMechanics mechanics,
    PalBreedingDB breedingDB,
    AttackTargetContext attackTargets
)
{
    public List<IPalReference> Build(PalSpecifier target)
    {
        // This step selects concrete owned instances and creates composite
        // gender candidates before the frontier simplifies breeding paths.
        // Those choices cannot be recovered from effective properties alone.
        InitialOwnedState StateWithoutGender(OwnedPalReference reference) =>
            new(
                reference.Pal,
                new PassiveSetKey(
                    reference.ActualPassives
                        .Intersect(reference.EffectivePassives)
                        .ToList()
                ),
                new RelevantIVKey(reference.IVs),
                reference.AttackProfile,
                reference.LevelRequirements is not null
            );

        bool WithinBreedingSteps(Pal pal) =>
            breedingDB.MinBreedingSteps[pal][target.Pal] <= settings.MaxBreedingSteps;

        static IV_Value MakeIV(int minValue, int value) =>
            new(
                IsRelevant: minValue != 0 && value >= minValue,
                Min: value,
                Max: value
            );

        var initialContent = settings.OwnedPals
            .Where(p => WithinBreedingSteps(p.Pal))
            .Where(p =>
                p.PassiveSkills.Except(target.DesiredPassives).Count() <= settings.MaxInputIrrelevantPassives
            )
            .Select(p =>
            {
                var learnedAttacks = attackTargets.HasRequiredAttacks ? p.AvailableActiveSkills(settings.DB).ToArray() : [];
                return new OwnedPalReference(
                    instance: p,
                    effectivePassives: p.PassiveSkills.ToDedicatedPassives(target.DesiredPassives),
                    effectiveIVs: new IV_Set
                    {
                        HP = MakeIV(target.IV_HP, p.IV_HP),
                        Attack = MakeIV(target.IV_Attack, p.IV_Attack),
                        Defense = MakeIV(target.IV_Defense, p.IV_Defense),
                    },
                    attackProfile: attackTargets.HasRequiredAttacks
                        ? new(
                            learnedAttacks.Any(attack => !attack.CanInherit),
                            attackTargets.MaskOf(learnedAttacks)
                        )
                        : AttackProfile.Inactive
                );
            })
            .SelectMany(reference => TrainingVariants(reference).Cast<OwnedPalReference>())
            .GroupBy(pal => (
                State: StateWithoutGender(pal),
                pal.Gender
            ))
            .Select(group =>
                group
                    .OrderBy(p => p.ActualPassives.Count)
                    .ThenBy(p =>
                        PreferredLocationPruning.LocationOrderingOf(p.UnderlyingInstance.Location.Type)
                    )
                    .ThenByDescending(p =>
                        p.UnderlyingInstance.IV_HP +
                        p.UnderlyingInstance.IV_Attack +
                        p.UnderlyingInstance.IV_Defense
                    )
                    .ThenBy(p => p.LevelRequirements is { } levels ? levels.FinalLevel - levels.InitialLevel : 0)
                    .First()
            )
            .GroupBy(StateWithoutGender)
            .Select(group => group.ToList())
            .SelectMany(CombineGenders)
            .ToList();

        if (settings.MaxWildPals > 0)
            AddWildCandidates(initialContent, target, WithinBreedingSteps);

        return initialContent;
    }

    private static IEnumerable<IPalReference> CombineGenders(
        List<OwnedPalReference> group
    )
    {
        if (group.Count == 1 || group.Any(p => p.LevelRequirements is not null))
            return group;
        if (group.Count != 2)
            throw new NotImplementedException();

        var male = group.SingleOrDefault(pal => pal.Gender == PalGender.MALE);
        var female = group.SingleOrDefault(pal => pal.Gender == PalGender.FEMALE);

        if (!male.AttackProfile.Equals(female.AttackProfile))
            return [male, female];

        var composite = new CompositeOwnedPalReference(male, female);
        return male.EffectivePassivesHash == female.EffectivePassivesHash
            ? [composite]
            : [male, female, composite];
    }

    private void AddWildCandidates(
        List<IPalReference> initialContent,
        PalSpecifier target,
        Func<Pal, bool> withinBreedingSteps
    )
    {
        // Only the owned pals which made it this far count. If all of the ones we have for a species were filtered
        // out (e.g. too many irrelevant passives), catching a wild one is still worth considering.
        var usableOwnedPals = initialContent.Select(reference => reference.Pal).ToHashSet();

        initialContent.AddRange(
            settings.AllowedWildPals
                .Where(p => !usableOwnedPals.Contains(p))
                // we're being asked to find a breeding path to the target pal, don't consider catching a wild one
                .Where(p => p != target.Pal)
                .Where(withinBreedingSteps)
                .SelectMany(p =>
                {
                    var guaranteedPassives = p.GuaranteedPassiveSkills(settings.DB).ToArray();
                    var numIrrelevantGuaranteed = guaranteedPassives.Except(target.DesiredPassives).Count();
                    // Keep the base candidate even when its guaranteed passives exceed the limit.
                    var remainingPassiveBudget = Math.Max(0, settings.MaxInputIrrelevantPassives - numIrrelevantGuaranteed);

                    var wildAttacks = p.WildActiveSkills(settings.DB).ToArray();
                    var maxRandomPassives = Math.Min(remainingPassiveBudget, GameConstants.MaxTotalPassives - guaranteedPassives.Length);

                    return Enumerable
                        .Range(0, maxRandomPassives + 1)
                        .Select(numRandomPassives =>
                            new WildPalReference(
                                p,
                                guaranteedPassives,
                                numRandomPassives,
                                mechanics,
                                attackProfile: attackTargets.HasRequiredAttacks
                                    ? new(
                                        wildAttacks.Any(attack => !attack.CanInherit),
                                        attackTargets.MaskOf(wildAttacks)
                                    )
                                    : AttackProfile.Inactive,
                                levelRequirements: null
                            )
                        );
                })
                .SelectMany(TrainingVariants)
                .Where(candidate => candidate.BreedingEffort <= settings.MaxEffort)
        );
    }

    private IEnumerable<IPalReference> TrainingVariants(IPalReference reference)
    {
        yield return reference;
        if (!attackTargets.HasRequiredAttacks || !settings.TrainPals)
            yield break;

        var initialLevel = reference is OwnedPalReference owned
            ? owned.UnderlyingInstance.Level
            : reference.Pal.MinWildLevel ?? 1;
        var schedule = reference.Pal.AttackLeveling(settings.DB).ToArray();
        var initialMask = reference.AttackProfile.Masks.Single();
        var levels = schedule
            .Where(entry => entry.Level > initialLevel &&
                (attackTargets.MaskOf([entry.Attack]) & ~initialMask) != 0)
            .Select(entry => entry.Level).Distinct().Order();
        var previousMask = initialMask;
        foreach (var finalLevel in levels)
        {
            var gained = schedule.Where(entry => entry.Level > initialLevel && entry.Level <= finalLevel)
                .Select(entry => entry.Attack).ToArray();
            var mask = (byte)(initialMask | attackTargets.MaskOf(gained));
            if (mask == previousMask)
                continue;
            previousMask = mask;
            var profile = new AttackProfile(
                reference.AttackProfile.HasNoopAttack || gained.Any(attack => !attack.CanInherit),
                mask
            );
            var requirements = new LevelRequirements(initialLevel, finalLevel);
            yield return reference switch
            {
                OwnedPalReference own => own.WithLevelRequirements(requirements, profile),
                WildPalReference wild => wild.WithLevelRequirements(requirements, profile),
                _ => throw new InvalidOperationException("Only owned and wild pals can be trained.")
            };
        }
    }

    private readonly record struct InitialOwnedState(
        Pal Pal,
        PassiveSetKey Passives,
        RelevantIVKey IVs,
        AttackProfile AttackProfile,
        bool RequiresTraining
    );
}

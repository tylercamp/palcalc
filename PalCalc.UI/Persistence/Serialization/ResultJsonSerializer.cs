using Newtonsoft.Json;
using PalCalc.Model;
using PalCalc.Solver;
using PalCalc.Solver.PalReference;
using PalCalc.Solver.PalReference.Properties;
using PalCalc.UI.Model;
using PalCalc.UI.Persistence.Dto;
using PalCalc.UI.ViewModel.Solver;
using Serilog;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using GameSettingsModel = PalCalc.Model.GameSettings;

namespace PalCalc.UI.Persistence.Serialization
{
    internal static class ResultJsonSerializer
    {
        private static readonly ILogger logger = Log.ForContext(typeof(ResultJsonSerializer));

        public static BreedingResultListDto FromCurrentJson(string json) =>
            JsonConvert.DeserializeObject<BreedingResultListDto>(json)
            ?? throw new JsonSerializationException("Result document was empty.");

        public static string ToJson(BreedingResultListDto value) => JsonConvert.SerializeObject(value);

        public static BreedingResultListDto ToDto(
            BreedingResultListViewModel value,
            PalDB db,
            GameSettingsModel currentGameSettings,
            PalSpecifier target
        )
        {
            var settings = value.SettingsSnapshot ?? new BreedingResultListViewModelSettingsSnapshot
            {
                GameSettings = currentGameSettings,
                SolverSettings = new SerializableSolverSettings(),
            };

            return new BreedingResultListDto
            {
                GameSettings = ResultJsonSerializer.ToDto(settings.GameSettings ?? currentGameSettings),
                SolverSettings = ResultJsonSerializer.ToDto(settings.SolverSettings ?? new SerializableSolverSettings()),
                Results = (value.Results ?? []).Select(ToDto).ToList(),
                SelectedResultIndex = value.Results == null ? -1 : value.Results.IndexOf(value.SelectedResult),
            };

            BreedingResultDto ToDto(BreedingResultViewModel result) => new()
            {
                PalReference = ResultJsonSerializer.ToDto(result.DisplayedResult),
                CheckedNodes = result.CheckedNodeIndices,
            };
        }

        public static BreedingResultListViewModel FromDto(
            BreedingResultListDto value,
            PalDB db,
            CachedSaveGame cachedSave,
            GameSettingsModel currentGameSettings,
            PalSpecifier target,
            GameSettingsSnapshotDto storedGameSettings,
            SolverSettingsSnapshotDto storedSolverSettings)
        {
            var timer = Stopwatch.StartNew();
            var stage = new Stopwatch();
            var referenceTime = TimeSpan.Zero;
            var viewModelTime = TimeSpan.Zero;
            var gameSettings = FromDto(storedGameSettings ?? value.GameSettings);
            var solverSettings = FromDto(storedSolverSettings ?? value.SolverSettings, db);

            var result = new BreedingResultListViewModel
            {
                SettingsSnapshot = new BreedingResultListViewModelSettingsSnapshot
                {
                    GameSettings = gameSettings,
                    SolverSettings = solverSettings,
                },
                Results = value.Results.Select(item =>
                {
                    stage.Restart();
                    var displayedResult = FromDto(item.PalReference, db, gameSettings, solverSettings);
                    referenceTime += stage.Elapsed;
                    stage.Restart();
                    var vm = new BreedingResultViewModel(cachedSave, gameSettings, displayedResult, target.RequiredAttacks)
                    {
                        CheckedNodeIndices = item.CheckedNodes,
                    };
                    viewModelTime += stage.Elapsed;
                    return vm;
                }).ToList(),
            };

            if (value.SelectedResultIndex >= 0 && value.SelectedResultIndex < result.Results.Count)
                result.SelectedResult = result.Results[value.SelectedResultIndex];

            logger.Debug("Load profiling: results for {Pal}, {Results} results: references {ReferenceMs:F1} ms, result rows {ViewModelMs:F1} ms, total {TotalMs:F1} ms",
                target.Pal.InternalName, result.Results.Count,
                referenceTime.TotalMilliseconds, viewModelTime.TotalMilliseconds, timer.Elapsed.TotalMilliseconds);
            return result;
        }

        internal static GameSettingsSnapshotDto ToDto(GameSettingsModel value) => new()
        {
            BreedingTimeSeconds = (int)value.BreedingTime.TotalSeconds,
            MassiveEggIncubationTimeMinutes = (int)value.MassiveEggIncubationTime.TotalMinutes,
            MultipleBreedingFarms = value.MultipleBreedingFarms,
            MultipleIncubators = value.MultipleIncubators,
            PlayerPartySize = value.PlayerPartySize,
            LocationTypeGridWidths = value.LocationTypeGridWidths.ToDictionary(kvp => kvp.Key, kvp => kvp.Value),
            LocationTypeGridHeights = value.LocationTypeGridHeights.ToDictionary(kvp => kvp.Key, kvp => kvp.Value),
        };

        internal static GameSettingsModel FromDto(GameSettingsSnapshotDto value) => new()
        {
            BreedingTime = TimeSpan.FromSeconds(value.BreedingTimeSeconds),
            MassiveEggIncubationTime = TimeSpan.FromMinutes(value.MassiveEggIncubationTimeMinutes),
            MultipleBreedingFarms = value.MultipleBreedingFarms,
            MultipleIncubators = value.MultipleIncubators,
            PlayerPartySize = value.PlayerPartySize,
            LocationTypeGridWidths = value.LocationTypeGridWidths.ToDictionary(kvp => kvp.Key, kvp => kvp.Value),
            LocationTypeGridHeights = value.LocationTypeGridHeights.ToDictionary(kvp => kvp.Key, kvp => kvp.Value),
        };

        internal static SolverSettingsSnapshotDto ToDto(SerializableSolverSettings value) => new()
        {
            ExecutionBackend = value.ExecutionBackend,
            CorrectedIVs = value.ExecutionAccuracy?.CorrectedIVs,
            CorrectedPassives = value.ExecutionAccuracy?.CorrectedPassives,
            MaxBreedingSteps = value.MaxBreedingSteps,
            MaxSolverIterations = value.MaxSolverIterations,
            MaxWildPals = value.MaxWildPals,
            MaxInputIrrelevantPassives = value.MaxInputIrrelevantPassives,
            MaxBredIrrelevantPassives = value.MaxBredIrrelevantPassives,
            MaxThreads = value.MaxThreads,
            MaxGoldCost = value.MaxGoldCost,
            SkipSurgerySearch = value.SkipSurgerySearch,
            UseGenderReversers = value.UseGenderReversers,
            AllowSpecialCakesForPassives = value.AllowSpecialCakesForPassives,
            BannedBredPalInternalNames = value.BannedBredPalInternalNames.ToList(),
            BannedWildPalInternalNames = value.BannedWildPalInternalNames.ToList(),
            BannedSurgeryPassiveInternalNames = value.BannedSurgeryPassiveInternalNames.ToList(),
        };

        internal static SerializableSolverSettings FromDto(SolverSettingsSnapshotDto value, PalDB db) => new()
        {
            ExecutionBackend = value.ExecutionBackend,
            ExecutionAccuracy = value.CorrectedIVs.HasValue && value.CorrectedPassives.HasValue
                ? new PalCalc.Solver.Rust.PathworkAccuracyOptions(value.CorrectedIVs.Value, value.CorrectedPassives.Value)
                : null,
            MaxBreedingSteps = value.MaxBreedingSteps,
            MaxSolverIterations = value.MaxSolverIterations,
            MaxWildPals = value.MaxWildPals,
            MaxInputIrrelevantPassives = value.MaxInputIrrelevantPassives,
            MaxBredIrrelevantPassives = value.MaxBredIrrelevantPassives,
            MaxThreads = value.MaxThreads,
            MaxGoldCost = value.MaxGoldCost,
            SkipSurgerySearch = value.SkipSurgerySearch,
            UseGenderReversers = value.UseGenderReversers,
            AllowSpecialCakesForPassives = value.AllowSpecialCakesForPassives,
            BannedBredPalInternalNames = value.BannedBredPalInternalNames.ToList(),
            BannedWildPalInternalNames = value.BannedWildPalInternalNames.ToList(),
            BannedSurgeryPassiveInternalNames = value.BannedSurgeryPassiveInternalNames.ToList(),
        };

        internal static PalReferenceDto ToDto(IPalReference value) => value switch
        {
            OwnedPalReference owned => new()
            {
                RefType = "OWNED_PAL",
                LevelRequirements = owned.LevelRequirements,
                Instance = CustomizationsJsonSerializer.ToDto(owned.UnderlyingInstance),
                ActualGender = owned.Gender,
                IVs = ToDto(owned.IVs),
                EffectivePassiveInternalNames = owned.EffectivePassives.Select(passive => passive.InternalName).ToList(),
            },
            WildPalReference wild => new()
            {
                RefType = "WILD_PAL",
                LevelRequirements = wild.LevelRequirements,
                PalInternalName = wild.Pal.InternalName,
                GuaranteedPassiveInternalNames = wild.EffectivePassives.Where(passive => passive is not RandomPassiveSkill).Select(passive => passive.InternalName).ToList(),
                RandomPassiveCount = wild.EffectivePassives.Count(passive => passive is RandomPassiveSkill),
                Gender = wild.Gender,
            },
            BredPalReference bred => new()
            {
                RefType = "BRED_PAL",
                PalInternalName = bred.Pal.InternalName,
                EffectivePassiveInternalNames = bred.EffectivePassives.Select(passive => passive.InternalName).ToList(),
                Parent1 = ToDto(bred.Parent1),
                Parent2 = ToDto(bred.Parent2),
                Gender = bred.Gender,
                PassivesProbability = bred.PassivesProbability,
                IVs = ToDto(bred.IVs),
                IVsProbability = bred.IVsProbability,
                AvgRequiredBreedings = bred.AvgRequiredBreedings,
                MaterializedAttackInheritance = ToDtoInheritance(bred),
            },
            CompositeOwnedPalReference composite => new()
            {
                RefType = "COMPOSITE_PAL",
                Male = ToDto(composite.Male),
                Female = ToDto(composite.Female),
                Gender = composite.Gender,
            },
            SurgeryTablePalReference surgery => new()
            {
                RefType = "SURGERY_PAL",
                Input = ToDto(surgery.Input),
                Operations = surgery.Operations.Select(ToDto).ToList(),
            },
            _ => throw new InvalidOperationException($"Unsupported IPalReference type '{value?.GetType().Name}'."),
        };

        internal static IPalReference FromDto(PalReferenceDto value, PalDB db, GameSettingsModel settings, SerializableSolverSettings solverSettings)
        {
            return value.RefType switch
            {
                "OWNED_PAL" => FromOwned(value, db, solverSettings),
                "WILD_PAL" => FromWild(value, db, solverSettings),
                "BRED_PAL" => FromBred(value, db, settings, solverSettings),
                "COMPOSITE_PAL" => new CompositeOwnedPalReference(
                    (OwnedPalReference)FromDto(value.Male, db, settings, solverSettings),
                    (OwnedPalReference)FromDto(value.Female, db, settings, solverSettings)
                ).WithGuaranteedGender(db, value.Gender.Value, false),
                "SURGERY_PAL" => new SurgeryTablePalReference(
                    FromDto(value.Input, db, settings, solverSettings),
                    value.Operations.Select(operation => FromDto(operation, db)).ToList()
                ),
                _ => throw new InvalidOperationException($"Unsupported persisted IPalReference discriminator '{value.RefType}'."),
            };
        }

        private static OwnedPalReference FromOwned(PalReferenceDto value, PalDB db, SerializableSolverSettings solverSettings)
        {
            var instance = CustomizationsJsonSerializer.FromDto(value.Instance, db);
            var effectivePassives = value.EffectivePassiveInternalNames
                .Select(name => name.InternalToStandardPassive(db))
                .ToList();
            var result = new OwnedPalReference(instance, effectivePassives, FromDto(value.IVs), AttackProfile.Inactive, value.LevelRequirements);
            return value.ActualGender.Value == instance.Gender
                ? result
                : (OwnedPalReference)result.WithGuaranteedGender(db, value.ActualGender.Value, solverSettings.UseGenderReversers);
        }

        private static IPalReference FromWild(PalReferenceDto value, PalDB db, SerializableSolverSettings solverSettings)
        {
            var result = new WildPalReference(
                value.PalInternalName.InternalToPal(db),
                value.GuaranteedPassiveInternalNames.Select(name => name.InternalToStandardPassive(db)),
                value.RandomPassiveCount.Value,
                db.BreedingMechanics,
                AttackProfile.Inactive,
                value.LevelRequirements
            );
            return result.WithGuaranteedGender(db, value.Gender.Value, solverSettings.UseGenderReversers);
        }

        private static IPalReference FromBred(PalReferenceDto value, PalDB db, GameSettingsModel settings, SerializableSolverSettings solverSettings)
        {
            var materializedAttackInheritance = FromDto(value.MaterializedAttackInheritance, db);
            var result = new BredPalReference(
                settings,
                value.PalInternalName.InternalToPal(db),
                value.AvgRequiredBreedings is null ? PalGender.WILDCARD : value.Gender.Value,
                FromDto(value.Parent1, db, settings, solverSettings),
                FromDto(value.Parent2, db, settings, solverSettings),
                value.AvgRequiredBreedings,
                value.EffectivePassiveInternalNames.Select(name => name.InternalToStandardPassive(db)).ToList(),
                new BreedingOutcome(
                    value.MaterializedAttackInheritance?.Mode == AttackInheritanceMode.InheritAll
                        ? BreedingMethod.SpecialCake : BreedingMethod.Ordinary,
                    value.PassivesProbability.Value
                ),
                FromDto(value.IVs),
                value.IVsProbability.Value,
                AttackProfile.Inactive,
                materializedAttackInheritance,
                recordedSpecialCakes: value.MaterializedAttackInheritance?.SpecialCakes
            );
            return value.AvgRequiredBreedings is null
                ? result.WithGuaranteedGender(db, value.Gender.Value, solverSettings.UseGenderReversers)
                : result;
        }

        private static MaterializedAttackInheritanceDto ToDtoInheritance(BredPalReference bred)
        {
            var attacks = bred.MaterializedAttackInheritance;
            if (attacks is null && bred.Outcome.Method == BreedingMethod.Ordinary && bred.SelfSpecialCakes == 0)
                return null;

            // The existing format stores cake use with attack instructions.
            // Empty loadouts carry a passive-only cake step without instructions.
            return new MaterializedAttackInheritanceDto
            {
                Mode = bred.Outcome.Method == BreedingMethod.SpecialCake
                    ? AttackInheritanceMode.InheritAll
                    : attacks?.Mode ?? AttackInheritanceMode.Baseline,
                Parent1LoadoutInternalNames = attacks?.Parent1Loadout.Select(attack => attack.InternalName).ToList() ?? [],
                Parent2LoadoutInternalNames = attacks?.Parent2Loadout.Select(attack => attack.InternalName).ToList() ?? [],
                InheritedAttackInternalNames = attacks?.InheritedAttacks.Select(attack => attack.InternalName).ToList() ?? [],
                ChildLearnedAttackInternalNames = attacks?.ChildLearnedAttacks.Select(attack => attack.InternalName).ToList() ?? [],
                SpecialCakes = bred.SelfSpecialCakes,
                AttackProbability = attacks?.AttackProbability ?? 1,
            };
        }

        private static MaterializedAttackInheritance FromDto(MaterializedAttackInheritanceDto value, PalDB db) =>
            value == null || (value.Mode == AttackInheritanceMode.InheritAll &&
                value.Parent1LoadoutInternalNames.Count == 0 && value.Parent2LoadoutInternalNames.Count == 0 &&
                value.InheritedAttackInternalNames.Count == 0 && value.ChildLearnedAttackInternalNames.Count == 0)
                ? null
                : new MaterializedAttackInheritance(
                    value.Mode,
                    value.Parent1LoadoutInternalNames.Select(name => name.InternalToActive(db)).ToList(),
                    value.Parent2LoadoutInternalNames.Select(name => name.InternalToActive(db)).ToList(),
                    value.InheritedAttackInternalNames.Select(name => name.InternalToActive(db)).ToList(),
                    value.ChildLearnedAttackInternalNames.Select(name => name.InternalToActive(db)).ToList(),
                    value.AttackProbability
                );

        private static SurgeryOperationDto ToDto(ISurgeryOperation value) => value switch
        {
            AddPassiveSurgeryOperation add => new() { Type = "ADD_PASSIVE", AddedPassiveInternalName = add.AddedPassive.InternalName },
            ReplacePassiveSurgeryOperation replace => new()
            {
                Type = "REPLACE_PASSIVE",
                AddedPassiveInternalName = replace.AddedPassive.InternalName,
                RemovedPassiveInternalName = replace.RemovedPassive.InternalName,
            },
            _ => throw new InvalidOperationException($"Unsupported surgery operation type '{value?.GetType().Name}'."),
        };

        private static ISurgeryOperation FromDto(SurgeryOperationDto value, PalDB db) => value.Type switch
        {
            "ADD_PASSIVE" => new AddPassiveSurgeryOperation(value.AddedPassiveInternalName.InternalToStandardPassive(db)),
            "REPLACE_PASSIVE" => new ReplacePassiveSurgeryOperation(
                removedPassive: value.RemovedPassiveInternalName.InternalToStandardPassive(db),
                addedPassive: value.AddedPassiveInternalName.InternalToStandardPassive(db)
            ),
            _ => throw new InvalidOperationException($"Unsupported surgery operation discriminator '{value.Type}'."),
        };

        private static IvSetDto ToDto(IV_Set value) => new()
        {
            HP = ToDto(value.HP),
            Attack = ToDto(value.Attack),
            Defense = ToDto(value.Defense),
        };

        private static IV_Set FromDto(IvSetDto value) => new(FromDto(value.HP), FromDto(value.Attack), FromDto(value.Defense));

        private static IvValueDto ToDto(IV_Value value) => new()
        {
            IsRandom = value == IV_Value.Random,
            IsRelevant = value.IsRelevant,
            Min = value.Min,
            Max = value.Max,
        };

        private static IV_Value FromDto(IvValueDto value) => value.IsRandom
            ? IV_Value.Random
            : new IV_Value(value.IsRelevant, value.Min, value.Max);
    }
}

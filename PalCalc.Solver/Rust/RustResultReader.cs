#nullable enable
using System.Text.Json;
using PalCalc.Model;
using PalCalc.Solver.PalReference;
using PalCalc.Solver.PalReference.Properties;
using PalCalc.Solver.Utils;

namespace PalCalc.Solver.Rust;

/// <summary>
/// Rebuilds Rust result nodes (<c>ResultNode</c> in protocol.rs, see PROTOCOL.md) into the
/// C# solver's <see cref="IPalReference"/> types, built the same way the C# solver builds them,
/// so screens can show them unchanged.
/// </summary>
internal static class RustResultReader
{
    public static RustSolverResult Read(string json, BreedingSolverRequest request, RustGameData data)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        var target = request.Target;

        var nodes = ReadNodes(root, target, request.Settings, data);
        var results = root.GetProperty("results").EnumerateArray().Select(i => nodes[i.GetInt32()]).ToList();

        return new RustSolverResult
        {
            Results = results,
            IsCanceled = root.GetProperty("isCanceled").GetBoolean(),
            RawJson = json,
        };
    }

    /// <summary>
    /// Every Pal of the reply's <c>nodes</c> list, in order. Parents come before their
    /// children, so each Pal is built once and shared by every path that uses it, as in
    /// the C# solver.
    /// </summary>
    internal static List<IPalReference> ReadNodes(JsonElement root, PalSpecifier target, BreedingSolverSettings settings, RustGameData data)
    {
        var nodes = new List<IPalReference>();
        foreach (var node in root.GetProperty("nodes").EnumerateArray())
            nodes.Add(ReadNode(node, nodes, target, settings, data));
        return nodes;
    }

    /// <summary>A Pal with no parents (owned, a pair, or wild).</summary>
    internal static IPalReference ReadNode(JsonElement node, PalSpecifier target, BreedingSolverSettings settings, RustGameData data) =>
        ReadNode(node, [], target, settings, data);

    /// <param name="built">The Pals before this one in the node list; a bred Pal's parents are among them.</param>
    private static IPalReference ReadNode(JsonElement node, IReadOnlyList<IPalReference> built, PalSpecifier target, BreedingSolverSettings settings, RustGameData data)
    {
        var kind = node.GetProperty("kind").GetString();
        IPalReference reference = kind switch
        {
            // A Gender Reverser can give an owned Pal another gender.
            "owned" => ReadGender(node) is PalGender reversed
                ? ReadOwned(node, target, settings).WithGuaranteedGender(settings.DB, reversed, useReverser: true)
                : ReadOwned(node, target, settings),
            "compositeOwned" => new CompositeOwnedPalReference(
                ReadOwned(node.GetProperty("male"), target, settings),
                ReadOwned(node.GetProperty("female"), target, settings)),
            "wild" => ReadWild(node, settings, data),
            "bred" => ReadBred(node, built, settings, data),
            "surgery" => ReadSurgery(node, built, data),
            _ => throw new RustSolverException($"The Rust solver sent a result of an unknown kind '{kind}'."),
        };

        // A gender other than "either" is applied the way the C# solver does, so C#
        // works out the extra eggs or catches itself. A bred Pal with picked attack
        // loadouts already has its gender and exact eggs (see ReadBred).
        return kind != "owned" && !node.TryGetProperty("inheritance", out _) && ReadGender(node) is PalGender gender
            ? reference.WithGuaranteedGender(settings.DB, gender, settings.UseGenderReversers)
            : reference;
    }

    /// <summary>
    /// The <see cref="SurgeryTablePalReference"/> for a surgery node, built as the C# solver
    /// builds it: on the Pal it names (which may itself be a surgery Pal), with each swapped
    /// passive taken from that Pal's actual passives.
    /// </summary>
    private static SurgeryTablePalReference ReadSurgery(JsonElement node, IReadOnlyList<IPalReference> built, RustGameData data)
    {
        var index = node.GetProperty("input").GetInt32();
        var input = index >= 0 && index < built.Count
            ? built[index]
            : throw new RustSolverException($"The Rust solver sent a surgery Pal whose input (#{index}) isn't listed before it.");
        var operations = new List<ISurgeryOperation>();
        foreach (var op in node.GetProperty("operations").EnumerateArray())
        {
            var added = data.PassiveAt(op.GetProperty("add").GetInt32());
            if (!op.TryGetProperty("replace", out var replace))
            {
                operations.Add(new AddPassiveSurgeryOperation(added));
                continue;
            }
            var slot = replace.GetInt32();
            if (slot < 0 || slot >= input.ActualPassives.Count)
                throw new RustSolverException($"The Rust solver sent a surgery that swaps passive #{slot} of a Pal with {input.ActualPassives.Count}.");
            operations.Add(new ReplacePassiveSurgeryOperation(input.ActualPassives[slot], added));
        }
        return new SurgeryTablePalReference(input, operations);
    }

    private static PalGender? ReadGender(JsonElement node) =>
        node.TryGetProperty("gender", out var gender)
            ? ProtocolNames.ParseGender(gender.GetString())
            : null;

    /// <summary>
    /// The <see cref="BredPalReference"/> for a bred node, as the C# solver builds it:
    /// either gender first, with Rust's egg count; C# then works out the time. With picked
    /// attack loadouts (<c>inheritance</c>), as C#'s AttackResultMaterializer builds it:
    /// its own gender and exact egg count at once.
    /// </summary>
    private static BredPalReference ReadBred(JsonElement node, IReadOnlyList<IPalReference> built, BreedingSolverSettings settings, RustGameData data)
    {
        IPalReference Parent(string name)
        {
            var index = node.GetProperty(name).GetInt32();
            return index >= 0 && index < built.Count
                ? built[index]
                : throw new RustSolverException($"The Rust solver sent a Pal whose parent (#{index}) isn't listed before it.");
        }
        var parent1 = Parent("parent1");
        var parent2 = Parent("parent2");
        var method = node.GetProperty("method").GetString() switch
        {
            "ordinary" => BreedingMethod.Ordinary,
            "specialCake" => BreedingMethod.SpecialCake,
            var other => throw new RustSolverException($"The Rust solver sent an unknown breeding method '{other}'."),
        };
        MaterializedAttackInheritance? inheritance = null;
        var gender = PalGender.WILDCARD;
        if (node.TryGetProperty("inheritance", out var picked))
        {
            inheritance = ReadInheritance(picked, parent1, parent2, settings, data);
            gender = ReadGender(node) ?? PalGender.WILDCARD;
        }

        var passives = node.GetProperty("passives").EnumerateArray()
            .Select(p => p.ValueKind == JsonValueKind.Null ? new RandomPassiveSkill() : data.PassiveAt(p.GetInt32()))
            .ToList();
        var ivs = node.GetProperty("ivs").EnumerateArray()
            .Select(iv => iv.EnumerateArray().Select(x => x.GetInt32()).ToArray())
            .Select(iv => new IV_Value(iv[0] != 0, iv[1], iv[2]))
            .ToArray();
        return new BredPalReference(
            settings.GameSettings,
            data.PalAt(node.GetProperty("pal").GetInt32()),
            gender,
            parent1,
            parent2,
            avgRequiredBreedings: node.GetProperty("avgRequiredBreedings").GetInt32(),
            passives,
            new BreedingOutcome(method, node.GetProperty("passivesProbability").GetSingle()),
            new IV_Set(ivs[0], ivs[1], ivs[2]),
            node.GetProperty("ivsProbability").GetSingle(),
            ReadAttacks(node),
            materializedAttackInheritance: inheritance,
            recordedSpecialCakes: null);
    }

    private static MaterializedAttackInheritance ReadInheritance(
        JsonElement node, IPalReference parent1, IPalReference parent2, BreedingSolverSettings settings, RustGameData data)
    {
        List<ActiveSkill> Attacks(string name) =>
            node.GetProperty(name).EnumerateArray().Select(a => data.AttackAt(a.GetInt32())).ToList();

        IReadOnlyList<ActiveSkill> Loadout(string name, IPalReference parent) =>
            node.GetProperty(name).EnumerateArray().Select(slot => slot.ValueKind switch
            {
                JsonValueKind.Number => data.AttackAt(slot.GetInt32()),
                _ => slot.GetString() switch
                {
                    "any" => new RandomActiveSkill(),
                    "noop" => NoopFiller(parent, settings),
                    var other => throw new RustSolverException($"The Rust solver sent an unknown loadout entry '{other}'."),
                },
            }).ToList();

        return new MaterializedAttackInheritance(
            node.GetProperty("mode").GetString() switch
            {
                "baseline" => AttackInheritanceMode.Baseline,
                "normal" => AttackInheritanceMode.Normal,
                "inheritAll" => AttackInheritanceMode.InheritAll,
                var other => throw new RustSolverException($"The Rust solver sent an unknown attack inheritance mode '{other}'."),
            },
            Loadout("parent1Loadout", parent1),
            Loadout("parent2Loadout", parent2),
            Attacks("inherited"),
            Attacks("childLearned"),
            node.GetProperty("attackProbability").GetSingle());
    }

    /// <summary>
    /// The attack a parent equips so the other parent's attack is certain to pass on: one it
    /// knows that can't be passed on, picked as C#'s AttackResultMaterializer.LoadoutFor does.
    /// </summary>
    private static ActiveSkill NoopFiller(IPalReference parent, BreedingSolverSettings settings) =>
        LearnedAttacks(parent, settings)
            .Where(attack => !attack.CanInherit)
            .OrderBy(attack => attack.InternalName, StringComparer.Ordinal)
            .FirstOrDefault()
            ?? throw new RustSolverException("A parent should equip an attack that can't be passed on, but knows none.");

    // C# AttackResultMaterializer.LearnedAttacks.
    internal static IEnumerable<ActiveSkill> LearnedAttacks(IPalReference reference, BreedingSolverSettings settings) =>
        reference switch
        {
            OwnedPalReference owned => owned.UnderlyingInstance.AvailableActiveSkills(settings.DB).Concat(TrainingAttacks(owned, settings)),
            WildPalReference wild => wild.Pal.WildActiveSkills(settings.DB).Concat(TrainingAttacks(wild, settings)),
            CompositeOwnedPalReference composite => composite.Male.UnderlyingInstance.AvailableActiveSkills(settings.DB),
            BredPalReference { MaterializedAttackInheritance: not null } bred => bred.MaterializedAttackInheritance.ChildLearnedAttacks,
            _ => reference.Pal.Level1ActiveSkills(settings.DB),
        };

    private static IEnumerable<ActiveSkill> TrainingAttacks(IPalReference reference, BreedingSolverSettings settings) =>
        reference.LevelRequirements is { } levels
            ? reference.Pal.AttackLeveling(settings.DB)
                .Where(entry => entry.Level > levels.InitialLevel && entry.Level <= levels.FinalLevel)
                .Select(entry => entry.Attack)
            : [];

    private static OwnedPalReference ReadOwned(JsonElement node, PalSpecifier target, BreedingSolverSettings settings)
    {
        var pal = settings.OwnedPals[node.GetProperty("owned").GetInt32()];
        return Owned(pal, target, ReadAttacks(node), ReadTraining(node));
    }

    /// <summary>
    /// The <see cref="OwnedPalReference"/> the C# solver builds for an owned Pal
    /// (InitialPalBuilder.Build): wanted passives kept, others "random"; exact IVs.
    /// </summary>
    internal static OwnedPalReference Owned(PalInstance pal, PalSpecifier target, AttackProfile attacks, LevelRequirements? training)
    {
        static IV_Value MakeIV(int minValue, int value) =>
            new(IsRelevant: minValue != 0 && value >= minValue, Min: value, Max: value);

        return new OwnedPalReference(
            instance: pal,
            effectivePassives: pal.PassiveSkills.ToDedicatedPassives(target.DesiredPassives),
            effectiveIVs: new IV_Set
            {
                HP = MakeIV(target.IV_HP, pal.IV_HP),
                Attack = MakeIV(target.IV_Attack, pal.IV_Attack),
                Defense = MakeIV(target.IV_Defense, pal.IV_Defense),
            },
            attackProfile: attacks,
            levelRequirements: training);
    }

    private static WildPalReference ReadWild(JsonElement node, BreedingSolverSettings settings, RustGameData data)
    {
        var pal = data.PalAt(node.GetProperty("pal").GetInt32());
        return new WildPalReference(
            pal,
            pal.GuaranteedPassiveSkills(settings.DB),
            node.GetProperty("randomPassives").GetInt32(),
            data.Mechanics,
            ReadAttacks(node),
            ReadTraining(node));
    }

    /// <summary>Absent means attacks aren't part of the search (<see cref="AttackProfile.Inactive"/>).</summary>
    private static AttackProfile ReadAttacks(JsonElement node)
    {
        if (!node.TryGetProperty("attacks", out var attacks))
            return AttackProfile.Inactive;
        var masks = attacks.GetProperty("masks").EnumerateArray().Select(m => m.GetByte()).ToArray();
        return new AttackProfile(attacks.GetProperty("noop").GetBoolean(), masks);
    }

    private static LevelRequirements? ReadTraining(JsonElement node) =>
        node.TryGetProperty("training", out var t)
            ? new LevelRequirements(t.GetProperty("from").GetInt32(), t.GetProperty("to").GetInt32())
            : null;
}

#nullable enable
using System.Buffers;
using System.Text.Json;
using PalCalc.Model;

namespace PalCalc.Solver.Rust;

/// <summary>
/// Game data loaded into the Rust library: Pals, passives, attacks, and the breeding table,
/// each given an index. Requests and results use those indexes (see PROTOCOL.md).
/// Loaded per run so a mutable custom database cannot leave a stale cache.
/// </summary>
public sealed class RustGameData : IDisposable
{
    private readonly Dictionary<Pal, int> palIndex;
    private readonly Dictionary<string, int> passiveIndex;
    private readonly Dictionary<string, int> attackIndex;
    private long handle;

    private readonly List<Pal> palList;
    private readonly List<PassiveSkill> passiveList;
    private readonly List<ActiveSkill> attackList;

    private RustGameData(PalDB db, BreedingMechanics mechanics, long handle, List<Pal> pals, List<PassiveSkill> passives, List<ActiveSkill> attacks, Dictionary<string, int> passiveIndex, Dictionary<string, int> attackIndex)
    {
        DB = db;
        Mechanics = mechanics;
        this.handle = handle;
        palList = pals;
        passiveList = passives;
        attackList = attacks;
        palIndex = pals.Select((pal, i) => (pal, i)).ToDictionary(x => x.pal, x => x.i);
        this.passiveIndex = passiveIndex;
        this.attackIndex = attackIndex;
    }

    ~RustGameData() => Release();

    public PalDB DB { get; }
    internal BreedingMechanics Mechanics { get; }

    /// <summary>The Rust-side handle, as sent in each request.</summary>
    public ulong Handle => (ulong)Interlocked.Read(ref handle);

    /// <summary>Loads a fresh database snapshot. The caller must dispose it.</summary>
    public static RustGameData Load(PalDB db, PalBreedingDB breedingDB, bool includeSourceVersion = false)
    {
        var data = Prepare(db, breedingDB, out var json, includeSourceVersion);
        var reply = RustSolverLibrary.LoadGameData(json);
        if (!reply.IsSuccess)
            throw new RustSolverException(reply.Error!);

        using var doc = JsonDocument.Parse(reply.Json!);
        Interlocked.Exchange(ref data.handle, (long)doc.RootElement.GetProperty("handle").GetUInt64());
        return data;
    }

    private static readonly Lazy<string> EmbeddedFingerprint = new(() =>
    {
        // Matches palcalc-data's FNV-1a fingerprint over the two raw embedded
        // resources separated by a NUL. Do not compare reserialized JSON.
        var assembly = typeof(PalDB).Assembly;
        var prefix = assembly.GetName().Name;
        ulong hash = 0xcbf29ce484222325UL;
        void Append(Stream stream)
        {
            var bytes = new byte[8192];
            int n;
            while ((n = stream.Read(bytes, 0, bytes.Length)) > 0)
                for (var i = 0; i < n; i++)
                    hash = unchecked((hash ^ bytes[i]) * 0x100000001b3UL);
        }
        using (var db = assembly.GetManifestResourceStream($"{prefix}.db.json")
            ?? throw new RustSolverException("PalCalc's embedded database resource is missing."))
            Append(db);
        hash = unchecked(hash * 0x100000001b3UL);
        using (var breeding = assembly.GetManifestResourceStream($"{prefix}.breeding.json")
            ?? throw new RustSolverException("PalCalc's embedded breeding resource is missing."))
            Append(breeding);
        return hash.ToString("x16");
    });

    public static string EmbeddedBundleFingerprint => EmbeddedFingerprint.Value;

    /// <summary>Maps the native bundle's ordered identities rather than uploading C# tables.</summary>
    public static RustGameData LoadBundled(PalDB db, PalBreedingDB breedingDB)
    {
        if (!ReferenceEquals(db, PalDB.LoadEmbedded()) || !ReferenceEquals(breedingDB, PalBreedingDB.LoadEmbedded(db)))
            throw new RustSolverException("The bundled Pathwork backend requires PalCalc's embedded game database. Custom databases are not supported on this path.");
        ValidateMechanics(db.BreedingMechanics);
        var reply = RustSolverLibrary.LoadBundledGameData();
        if (!reply.IsSuccess) throw new RustSolverException(reply.Error!);
        ulong nativeHandle = 0;
        try
        {
            using var doc = JsonDocument.Parse(reply.Json!);
            var value = doc.RootElement;
            nativeHandle = value.GetProperty("handle").GetUInt64();
            if (nativeHandle == 0) throw new RustSolverException("Pathwork returned an invalid bundled data handle.");
            var version = value.GetProperty("version").GetString();
            var fingerprint = value.GetProperty("fingerprint").GetString();
            if (version != db.Version || !string.Equals(fingerprint, EmbeddedFingerprint.Value, StringComparison.OrdinalIgnoreCase))
                throw new RustSolverException($"Pathwork's bundled database ({version}, {fingerprint}) differs from PalCalc's embedded database ({db.Version}, {EmbeddedFingerprint.Value}). Use a matching Pathwork DLL or Classic.");

            var palLookup = db.Pals.ToDictionary(p => p.InternalName, StringComparer.Ordinal);
            var passiveLookup = db.PassiveSkills.Where(p => p.InternalName != null)
                .GroupBy(p => p.InternalName, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
            var attackLookup = db.ActiveSkills.Where(a => a.InternalName != null)
                .GroupBy(a => a.InternalName, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);

            List<string> Names(string key) => value.GetProperty(key).EnumerateArray()
                .Select(item => item.GetString() ?? throw new RustSolverException($"Invalid {key} identity in native bundle.")).ToList();
            var pals = Names("pals").Select(name => palLookup.TryGetValue(name, out var pal) ? pal
                : throw new RustSolverException($"Pal '{name}' in Pathwork's bundle is not in the matching PalCalc database.")).ToList();
            var passiveNames = Names("passives");
            var attackNames = Names("attacks");
            var passives = passiveNames.Select(name => passiveLookup.TryGetValue(name, out var passive)
                ? passive : name.InternalToStandardPassive(db)).ToList();
            var attacks = attackNames.Select(name => attackLookup.TryGetValue(name, out var attack)
                ? attack : name.InternalToActive(db)).ToList();
            var passiveIndex = passiveNames.Select((name, i) => (name, i)).ToDictionary(x => x.name, x => x.i, StringComparer.Ordinal);
            var attackIndex = attackNames.Select((name, i) => (name, i)).ToDictionary(x => x.name, x => x.i, StringComparer.Ordinal);
            var data = new RustGameData(db, db.BreedingMechanics, (long)nativeHandle, pals, passives, attacks, passiveIndex, attackIndex);
            nativeHandle = 0;
            return data;
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException or ArgumentException or KeyNotFoundException)
        {
            throw new RustSolverException($"Pathwork returned invalid bundled data identities: {ex.Message}");
        }
        finally
        {
            if (nativeHandle != 0) RustSolverLibrary.UnloadGameData(nativeHandle);
        }
    }

    /// <summary>
    /// The game data and its JSON, not yet sent to the Rust library (<see cref="Handle"/> is 0).
    /// rust/parity/PalCalc.ParityDump uses this to show what C# sends, without the library.
    /// </summary>
    internal static RustGameData Prepare(PalDB db, PalBreedingDB breedingDB, out byte[] gameDataJson, bool includeSourceVersion = false)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(breedingDB);

        var mechanics = db.BreedingMechanics;
        ValidateMechanics(mechanics);
        var pals = db.Pals.OrderBy(p => p.InternalIndex).ThenBy(p => p.InternalName, StringComparer.Ordinal).ToList();
        var palIndex = pals.Select((pal, i) => (pal, i)).ToDictionary(x => x.pal, x => x.i);

        // First entry wins if the database lists an internal name twice.
        var passiveIndex = new Dictionary<string, int>(StringComparer.Ordinal);
        var passives = new List<PassiveSkill>();
        foreach (var passive in db.PassiveSkills.Where(p => p.InternalName is not null))
        {
            if (passiveIndex.TryAdd(passive.InternalName, passives.Count))
                passives.Add(passive);
        }

        var attackIndex = new Dictionary<string, int>(StringComparer.Ordinal);
        var attacks = new List<ActiveSkill>();
        foreach (var attack in db.ActiveSkills.Where(a => a.InternalName is not null))
        {
            if (attackIndex.TryAdd(attack.InternalName, attacks.Count))
                attacks.Add(attack);
        }

        // Pals can name attacks and passives the database doesn't list. C# turns those into
        // "unrecognized" placeholders (an unrecognized attack can't be inherited), so they
        // are added here too, after the listed ones, so Rust treats them the same way.
        int AttackIndexOf(string internalId)
        {
            var attack = internalId.InternalToActive(db);
            if (!attackIndex.TryGetValue(attack.InternalName, out var i))
            {
                i = attacks.Count;
                attackIndex.Add(attack.InternalName, i);
                attacks.Add(attack);
            }
            return i;
        }
        int PassiveIndexOf(string internalId)
        {
            var passive = internalId.InternalToStandardPassive(db);
            if (!passiveIndex.TryGetValue(passive.InternalName, out var i))
            {
                i = passives.Count;
                passiveIndex.Add(passive.InternalName, i);
                passives.Add(passive);
            }
            return i;
        }

        var buffer = new ArrayBufferWriter<byte>(16 * 1024 * 1024);
        using (var json = new Utf8JsonWriter(buffer))
        {
            json.WriteStartObject();
            if (includeSourceVersion)
                json.WriteString("sourceVersion", db.Version ?? "unknown");

            json.WriteStartObject("mechanics");
            json.WriteStartArray("ivInheritanceWeights");
            foreach (var weight in mechanics.IVInheritanceWeights)
                json.WriteNumberValue(weight);
            json.WriteEndArray();
            WriteWeights(json, "passiveInheritanceWeights", mechanics.PassiveInheritanceWeights);
            WriteWeights(json, "passiveRandomWeights", mechanics.PassiveRandomWeights);
            json.WriteEndObject();

            json.WriteStartArray("pals");
            foreach (var pal in pals)
            {
                json.WriteStartObject();
                json.WriteString("internalName", pal.InternalName);
                json.WriteString("name", pal.Name);
                // With isVariant, orders Pals like PalId (the search sorts by it).
                json.WriteNumber("dexNo", pal.Id?.PalDexNo ?? 0);
                json.WriteStartArray("attackLeveling");
                foreach (var entry in pal.InternalAttackLeveling)
                {
                    if (entry.AttackInternalId is null)
                        continue;
                    json.WriteStartArray();
                    json.WriteNumberValue(AttackIndexOf(entry.AttackInternalId));
                    json.WriteNumberValue(entry.Level);
                    json.WriteEndArray();
                }
                json.WriteEndArray();
                json.WriteStartArray("guaranteedPassives");
                foreach (var id in pal.GuaranteedPassivesInternalIds)
                {
                    if (id is not null)
                        json.WriteNumberValue(PassiveIndexOf(id));
                }
                json.WriteEndArray();
                if (pal.MinWildLevel is int minWild)
                    json.WriteNumber("minWildLevel", minWild);
                else
                    json.WriteNull("minWildLevel");
                json.WriteNumber("price", pal.Price);
                json.WriteBoolean("isVariant", pal.Id?.IsVariant ?? false);
                json.WriteString("eggSize", ProtocolNames.EggSize(pal.EggSize));
                // Floats are written shortest-round-trip, so Rust reads back the same f32.
                var genderOdds = db.BreedingGenderProbability.GetValueOrDefault(pal);
                json.WriteNumber("maleProbability", genderOdds?.GetValueOrDefault(PalGender.MALE, 0.5f) ?? 0.5f);
                json.WriteNumber("femaleProbability", genderOdds?.GetValueOrDefault(PalGender.FEMALE, 0.5f) ?? 0.5f);
                json.WriteEndObject();
            }
            json.WriteEndArray();

            json.WriteStartArray("passives");
            foreach (var passive in passives)
            {
                json.WriteStartObject();
                json.WriteString("internalName", passive.InternalName);
                json.WriteString("name", passive.Name);
                json.WriteBoolean("supportsSurgery", passive.SupportsSurgery);
                json.WriteNumber("surgeryCost", passive.SurgeryCost);
                json.WriteStartArray("effects");
                foreach (var effect in passive.TrackedEffects ?? [])
                {
                    if (effect?.InternalName is { } effectName)
                        json.WriteStringValue(effectName);
                }
                json.WriteEndArray();
                json.WriteEndObject();
            }
            json.WriteEndArray();

            json.WriteStartArray("attacks");
            foreach (var attack in attacks)
            {
                json.WriteStartObject();
                json.WriteString("internalName", attack.InternalName);
                json.WriteString("name", attack.Name);
                json.WriteBoolean("canInherit", attack.CanInherit);
                json.WriteEndObject();
            }
            json.WriteEndArray();

            json.WriteStartArray("breeding");
            foreach (var row in breedingDB.Breeding)
            {
                json.WriteStartObject();
                json.WriteNumber("parent1", palIndex[row.Parent1.Pal]);
                json.WriteString("parent1Gender", ProtocolNames.Gender(row.Parent1.Gender));
                json.WriteNumber("parent2", palIndex[row.Parent2.Pal]);
                json.WriteString("parent2Gender", ProtocolNames.Gender(row.Parent2.Gender));
                json.WriteNumber("child", palIndex[row.Child]);
                json.WriteEndObject();
            }
            json.WriteEndArray();

            // Fewest breedings from each Pal to each other Pal (PalBreedingDB.MinBreedingSteps).
            json.WriteStartArray("minBreedingSteps");
            foreach (var from in pals)
            {
                var row = breedingDB.MinBreedingSteps.GetValueOrDefault(from);
                json.WriteStartArray();
                foreach (var to in pals)
                    json.WriteNumberValue(row?.GetValueOrDefault(to, PalBreedingDB.NotReachableBreedingSteps) ?? PalBreedingDB.NotReachableBreedingSteps);
                json.WriteEndArray();
            }
            json.WriteEndArray();

            json.WriteEndObject();
        }

        gameDataJson = buffer.WrittenSpan.ToArray();
        return new RustGameData(db, mechanics, 0, pals, passives, attacks, passiveIndex, attackIndex);
    }

    private static void ValidateMechanics(BreedingMechanics mechanics)
    {
        static bool ValidWeights(IEnumerable<int> weights)
        {
            var values = weights.ToArray();
            return values.All(v => v >= 0) && values.Sum(v => (long)v) is > 0 and <= int.MaxValue;
        }

        if (mechanics is null || mechanics.IVInheritanceWeights.Length != 3 ||
            !ValidWeights(mechanics.IVInheritanceWeights) ||
            mechanics.PassiveInheritanceWeights.Keys.Any(k => k is < 0 or > 4) ||
            mechanics.PassiveRandomWeights.Keys.Any(k => k is < 0 or > 4) ||
            !ValidWeights(mechanics.PassiveInheritanceWeights.Values) ||
            !ValidWeights(mechanics.PassiveRandomWeights.Values))
            throw new RustSolverException("Pathwork requires valid raw inheritance weights. Use the managed solver for unsupported custom mechanics.");

        // BreedingMechanics exposes mutable raw weights but its derived tables
        // are captured at construction. Refuse contradictory input rather than
        // silently derive different probabilities from the managed solver.
        var rebuilt = new BreedingMechanics(mechanics.IVInheritanceWeights.ToArray(),
            new(mechanics.PassiveInheritanceWeights), new(mechanics.PassiveRandomWeights));
        for (var count = 0; count <= 4; count++)
        {
            if (rebuilt.PassiveProbabilityDirect[count] != mechanics.PassiveProbabilityDirect[count] ||
                rebuilt.PassiveRandomAddedProbability[count] != mechanics.PassiveRandomAddedProbability[count] ||
                rebuilt.PassivesWildAtMostN[count] != mechanics.PassivesWildAtMostN[count])
                throw new RustSolverException("Pathwork cannot use inconsistent customized mechanics; rebuild the mechanics object from its weights or use the managed solver.");
        }
        for (var mask = 0; mask < 8; mask++)
        {
            bool hp = (mask & 1) != 0, attack = (mask & 2) != 0, defense = (mask & 4) != 0;
            if (rebuilt.ProbabilityOfInheritingDesiredIVs(hp, attack, defense) != mechanics.ProbabilityOfInheritingDesiredIVs(hp, attack, defense))
                throw new RustSolverException("Pathwork cannot use inconsistent customized IV mechanics; rebuild the mechanics object from its weights or use the managed solver.");
        }
    }

    private static void WriteWeights(Utf8JsonWriter json, string name, Dictionary<int, int> weights)
    {
        // [count, weight] pairs; Rust's MechanicsData reads them as tuples.
        json.WriteStartArray(name);
        foreach (var (count, weight) in weights.OrderBy(kv => kv.Key))
        {
            json.WriteStartArray();
            json.WriteNumberValue(count);
            json.WriteNumberValue(weight);
            json.WriteEndArray();
        }
        json.WriteEndArray();
    }

    internal int IndexOf(Pal pal) =>
        palIndex.TryGetValue(pal, out var i)
            ? i
            : throw new RustSolverException($"{pal?.Name ?? "A Pal"} isn't in the game data sent to the Rust solver.");

    internal Pal PalAt(int index) => palList[index];

    internal PassiveSkill PassiveAt(int index) => passiveList[index];

    internal ActiveSkill AttackAt(int index) => attackList[index];

    /// <summary>Null for a passive the game data doesn't list (e.g. from a newer game version).</summary>
    internal int? IndexOf(PassiveSkill passive) =>
        passive?.InternalName is { } name && passiveIndex.TryGetValue(name, out var i) ? i : null;

    internal int? IndexOf(ActiveSkill attack) =>
        attack?.InternalName is { } name && attackIndex.TryGetValue(name, out var i) ? i : null;

    public void Dispose()
    {
        Release();
        GC.SuppressFinalize(this);
    }

    private void Release()
    {
        var old = Interlocked.Exchange(ref handle, 0);
        if (old != 0)
            RustSolverLibrary.UnloadGameData((ulong)old);
    }
}

/// <summary>A failure reported by, or about, the Rust solver, with a readable message.</summary>
public sealed class RustSolverException(string message) : Exception(message);

/// <summary>Enum spellings shared with crates/palcalc-solver/src/protocol.rs.</summary>
internal static class ProtocolNames
{
    public static string Gender(PalGender gender) => gender switch
    {
        PalGender.MALE => "male",
        PalGender.FEMALE => "female",
        PalGender.WILDCARD => "wildcard",
        PalGender.OPPOSITE_WILDCARD => "oppositeWildcard",
        _ => throw new ArgumentOutOfRangeException(nameof(gender), gender, null),
    };

    public static string EggSize(EggSize size) => size switch
    {
        Model.EggSize.None => "none",
        Model.EggSize.Normal => "normal",
        Model.EggSize.Large => "large",
        Model.EggSize.Huge => "huge",
        _ => throw new ArgumentOutOfRangeException(nameof(size), size, null),
    };

    public static PalGender ParseGender(string? name) => name switch
    {
        "male" => PalGender.MALE,
        "female" => PalGender.FEMALE,
        "wildcard" => PalGender.WILDCARD,
        "oppositeWildcard" => PalGender.OPPOSITE_WILDCARD,
        _ => throw new RustSolverException($"The Rust solver sent an unknown gender '{name}'."),
    };

    public static string Location(LocationType type) => type switch
    {
        LocationType.PlayerParty => "playerParty",
        LocationType.Palbox => "palbox",
        LocationType.Base => "base",
        LocationType.ViewingCage => "viewingCage",
        LocationType.Custom => "custom",
        LocationType.DimensionalPalStorage => "dimensionalPalStorage",
        LocationType.GlobalPalStorage => "globalPalStorage",
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, null),
    };

    public static string CakePolicy(SpecialCakePolicy policy) => policy switch
    {
        SpecialCakePolicy.Never => "never",
        SpecialCakePolicy.AttackInheritanceOnly => "attackInheritanceOnly",
        SpecialCakePolicy.AttacksAndPassives => "attacksAndPassives",
        _ => throw new ArgumentOutOfRangeException(nameof(policy), policy, null),
    };
}

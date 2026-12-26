#nullable enable
using System.Buffers;
using System.Text.Json;
using PalCalc.Model;

namespace PalCalc.Solver.Rust;

/// <summary>
/// Turns a <see cref="BreedingSolverRequest"/> into the JSON search request read by
/// crates/palcalc-solver/src/protocol.rs (<c>SolveRequest</c>). See PROTOCOL.md.
/// </summary>
internal static class SolveRequestWriter
{
    public static byte[] Write(BreedingSolverRequest request, RustGameData data, TimeSpan statusInterval, PathworkAccuracyOptions? accuracy = null)
    {
        var settings = request.Settings;
        // Request.Target is already normalized: no duplicates, optional excludes required.
        var target = request.Target;

        var buffer = new ArrayBufferWriter<byte>(64 * 1024);
        using (var json = new Utf8JsonWriter(buffer))
        {
            json.WriteStartObject();
            json.WriteNumber("gameData", data.Handle);
            if (accuracy != null)
            {
                json.WriteStartObject("accuracy");
                json.WriteBoolean("correctedIvs", accuracy.CorrectedIVs);
                json.WriteBoolean("correctedPassives", accuracy.CorrectedPassives);
                json.WriteEndObject();
            }

            json.WriteStartObject("target");
            json.WriteNumber("pal", data.IndexOf(target.Pal));
            json.WriteString("gender", ProtocolNames.Gender(target.RequiredGender));
            WriteKnownPassives(json, "requiredPassives", target.RequiredPassives, data, mustBeKnown: true);
            WriteKnownPassives(json, "optionalPassives", target.OptionalPassives, data, mustBeKnown: true);
            json.WriteStartArray("requiredAttacks");
            foreach (var attack in target.RequiredAttacks)
            {
                json.WriteNumberValue(data.IndexOf(attack)
                    ?? throw new RustSolverException($"The attack {attack.Name} isn't in the game data sent to the Rust solver."));
            }
            json.WriteEndArray();
            json.WriteNumber("ivHp", target.IV_HP);
            json.WriteNumber("ivAttack", target.IV_Attack);
            json.WriteNumber("ivDefense", target.IV_Defense);
            json.WriteEndObject();

            json.WriteStartObject("settings");
            json.WriteStartObject("gameSettings");
            WriteGameSettings(json, settings.GameSettings);
            json.WriteEndObject();
            json.WriteNumber("maxBreedingSteps", settings.MaxBreedingSteps);
            json.WriteNumber("maxSolverIterations", settings.MaxSolverIterations);
            json.WriteNumber("maxWildPals", settings.MaxWildPals);
            WritePals(json, "allowedWildPals", settings.AllowedWildPals, data);
            WritePals(json, "bannedBredPals", settings.BannedBredPals, data);
            json.WriteNumber("maxInputIrrelevantPassives", settings.MaxInputIrrelevantPassives);
            json.WriteNumber("maxBredIrrelevantPassives", settings.MaxBredIrrelevantPassives);
            json.WriteNumber("maxEffortTicks", settings.MaxEffort.Ticks);
            json.WriteNumber("maxThreads", settings.MaxThreads);
            json.WriteNumber("maxSurgeryCost", settings.MaxSurgeryCost);
            WriteKnownPassives(json, "surgeryPassives", settings.SurgeryPassives, data, mustBeKnown: false);
            json.WriteBoolean("skipSurgeryPassivesDuringSearch", settings.SkipSurgeryPassivesDuringSearch);
            json.WriteBoolean("useGenderReversers", settings.UseGenderReversers);
            json.WriteString("specialCakePolicy", ProtocolNames.CakePolicy(settings.SpecialCakePolicy));
            json.WriteBoolean("trainPals", settings.TrainPals);
            json.WriteEndObject();

            json.WriteStartArray("ownedPals");
            foreach (var pal in settings.OwnedPals)
            {
                json.WriteStartObject();
                json.WriteNumber("pal", data.IndexOf(pal.Pal));
                json.WriteString("gender", ProtocolNames.Gender(pal.Gender));
                json.WriteStartArray("passives");
                var unknownPassives = new List<string>();
                foreach (var passive in pal.PassiveSkills ?? [])
                {
                    // Unknown passives still count against the extra-passive limit.
                    if (data.IndexOf(passive) is int p)
                    {
                        json.WriteNumberValue(p);
                    }
                    else
                    {
                        json.WriteNullValue();
                        // C# compares passives by name, so two Pals sharing an unknown
                        // passive pass it on as one.
                        unknownPassives.Add(passive?.InternalName ?? "");
                    }
                }
                json.WriteEndArray();
                json.WriteStartArray("unknownPassives");
                foreach (var name in unknownPassives)
                    json.WriteStringValue(name);
                json.WriteEndArray();
                json.WriteStartArray("activeSkills");
                var hasUnlistedAttack = false;
                foreach (var attack in pal.ActiveSkills ?? [])
                {
                    if (data.IndexOf(attack) is int a)
                        json.WriteNumberValue(a);
                    else if (attack is not null && !attack.CanInherit)
                        hasUnlistedAttack = true;
                }
                json.WriteEndArray();
                json.WriteBoolean("hasUnlistedAttack", hasUnlistedAttack);
                json.WriteString("location", ProtocolNames.Location(pal.Location?.Type ?? LocationType.Custom));
                // Paths borrowing from fewer players are preferred.
                json.WriteString("owner", pal.OwnerPlayerId ?? "");
                json.WriteNumber("level", Math.Max(0, pal.Level));
                json.WriteNumber("ivHp", pal.IV_HP);
                json.WriteNumber("ivAttack", pal.IV_Attack);
                json.WriteNumber("ivDefense", pal.IV_Defense);
                json.WriteEndObject();
            }
            json.WriteEndArray();

            json.WriteNumber("statusIntervalMs", (ulong)Math.Max(0, statusInterval.TotalMilliseconds));
            json.WriteEndObject();
        }

        return buffer.WrittenSpan.ToArray();
    }

    /// <summary>Times as ticks, so Rust gets them exactly. Also used by the math checks.</summary>
    internal static void WriteGameSettings(Utf8JsonWriter json, GameSettings settings)
    {
        json.WriteNumber("breedingTimeTicks", settings.BreedingTime.Ticks);
        json.WriteBoolean("multipleBreedingFarms", settings.MultipleBreedingFarms);
        json.WriteNumber("massiveEggIncubationTimeTicks", settings.MassiveEggIncubationTime.Ticks);
        json.WriteBoolean("multipleIncubators", settings.MultipleIncubators);
    }

    private static void WritePals(Utf8JsonWriter json, string name, IEnumerable<Pal> pals, RustGameData data)
    {
        json.WriteStartArray(name);
        foreach (var pal in pals)
            json.WriteNumberValue(data.IndexOf(pal));
        json.WriteEndArray();
    }

    private static void WriteKnownPassives(Utf8JsonWriter json, string name, IEnumerable<PassiveSkill> passives, RustGameData data, bool mustBeKnown)
    {
        json.WriteStartArray(name);
        foreach (var passive in passives)
        {
            if (data.IndexOf(passive) is int p)
                json.WriteNumberValue(p);
            else if (mustBeKnown)
                throw new RustSolverException($"The passive {passive.Name} isn't in the game data sent to the Rust solver.");
        }
        json.WriteEndArray();
    }
}

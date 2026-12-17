using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using PalCalc.Model;
using PalCalc.SaveReader;
using PalCalc.Solver;
using PalCalc.Solver.PalReference;
using PalCalc.Solver.PalReference.Properties;
using PalCalc.UI.Model;
using PalCalc.UI.Persistence;
using PalCalc.UI.Persistence.Dto;
using PalCalc.UI.Persistence.Serialization;
using PalCalc.UI.ViewModel;
using PalCalc.UI.ViewModel.Mapped;
using PalCalc.UI.ViewModel.PalDerived;
using PalCalc.UI.ViewModel.Solver;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace PalCalc.UI.Tests
{
    [TestClass]
    public class PersistenceTests
    {
    [TestMethod]
    public void RefreshingCachedSaveUpdatesContainerGuild()
    {
        var db = PalDB.LoadEmbedded();
        using var save = new VirtualSaveGame("player", "world", null, null, null, null);
        var cached = Snapshot("original-guild");
        Assert.AreEqual("original-guild", cached.GuildsByContainerId["base-container"].Id);

        cached.CopyFrom(Snapshot("new-guild"));

        Assert.AreEqual("new-guild", cached.GuildsByContainerId["base-container"].Id);

        CachedSaveGame Snapshot(string guildId)
        {
            var snapshot = CachedSaveGame.FromJson($$"""
                {
                    "Players": [],
                    "Guilds": [{ "Id": "{{guildId}}" }],
                    "OwnedPals": [],
                    "Bases": [{ "Id": "base", "OwnerGuildId": "{{guildId}}" }],
                    "PalContainers": [{ "Type": "Base", "Id": "base-container", "BaseId": "base" }]
                }
                """, db);
            snapshot.UnderlyingSave = save;
            return snapshot;
        }
    }

    [TestMethod]
    public void FreshStorageReceivesCurrentManifest()
    {
        WithTemporaryDirectory(path =>
        {
            Directory.CreateDirectory(Path.Combine(path, "empty-save-directory"));
            StorageMigrationRunner.EnsureCurrent(path);

            var manifest = JsonConvert.DeserializeObject<StorageManifest>(
                File.ReadAllText(Path.Combine(path, StorageFormat.ManifestFileName))
            );

            Assert.IsNotNull(manifest);
            Assert.AreEqual(StorageFormat.CurrentVersion, manifest.Version);

            StorageMigrationRunner.EnsureCurrent(path);
            Assert.IsFalse(Directory.Exists(path + "-backups"));
        });
    }

    [TestMethod]
    public void LegacyStorageMigratesBeforeManifestCommit()
    {
        WithTemporaryDirectory(path =>
        {
            var results = Directory.CreateDirectory(Path.Combine(path, "results"));
            File.WriteAllText(Path.Combine(results.FullName, "legacy.txt"), "legacy");
            Directory.CreateDirectory(Path.Combine(path, "empty"));

            var settings = new AppSettings
            {
                IsDarkTheme = false,
                SolverSettings = new SerializableSolverSettings
                {
                    BannedSurgeryPassiveInternalNames = ["user-choice"],
                },
            };
            File.WriteAllText(Path.Combine(path, "settings.json"), JsonConvert.SerializeObject(settings));

            var savePath = Directory.CreateDirectory(Path.Combine(path, "save-1"));
            File.WriteAllText(
                Path.Combine(savePath.FullName, "game-settings.json"),
                "{\"BreedingTimeMinutes\":5,\"MultipleBreedingFarms\":true,\"PalboxTabWidth\":42,\"PalboxTabHeight\":43}"
            );

            StorageMigrationRunner.EnsureCurrent(path);

            Assert.AreEqual("legacy", File.ReadAllText(Path.Combine(path, "legacy.txt")));
            Assert.IsFalse(Directory.Exists(results.FullName));
            Assert.IsEmpty(Directory.GetFiles(path, "*.bak", SearchOption.AllDirectories));

            var currentSettings = AppSettingsJsonSerializer.FromCurrentJson(
                File.ReadAllText(Path.Combine(path, "settings.json"))
            );
            Assert.IsFalse(currentSettings.IsDarkTheme);
            CollectionAssert.Contains(currentSettings.SolverSettings.BannedSurgeryPassiveInternalNames, "user-choice");
            CollectionAssert.Contains(currentSettings.SolverSettings.BannedSurgeryPassiveInternalNames, "SwimSpeed_up_3");

            var currentGameSettings = GameSettingsJsonSerializer.FromCurrentJson(
                File.ReadAllText(Path.Combine(savePath.FullName, "game-settings.json"))
            );
            Assert.AreEqual(300, currentGameSettings.BreedingTimeSeconds);
            Assert.AreEqual(0, currentGameSettings.MassiveEggIncubationTimeMinutes);
            Assert.IsTrue(currentGameSettings.MultipleBreedingFarms);

            var snapshot = Directory.GetDirectories(path + "-backups").Single();
            Assert.IsFalse(File.Exists(StorageFormat.ManifestPath(snapshot)));
            Assert.AreEqual("legacy", File.ReadAllText(Path.Combine(snapshot, "results", "legacy.txt")));
            Assert.IsTrue(Directory.Exists(Path.Combine(snapshot, "empty")));
            Assert.AreEqual(JsonConvert.SerializeObject(settings), File.ReadAllText(Path.Combine(snapshot, "settings.json")));
        });
    }

    [TestMethod]
    public void MigrationRetryKeepsTheSnapshotFromBeforeTheFirstStep()
    {
        WithTemporaryDirectory(path =>
        {
            var manifestPath = StorageFormat.ManifestPath(path);
            const string originalManifest = """{"version":7}""";
            File.WriteAllText(manifestPath, originalManifest);
            var settingsPath = Path.Combine(path, "settings.json");
            const string originalSettings = """{"SolverSettings":{"BannedWildPalInternalNames":[]}}""";
            File.WriteAllText(settingsPath, originalSettings);
            var savePath = Directory.CreateDirectory(Path.Combine(path, "save-1"));
            var customizationsPath = Path.Combine(savePath.FullName, "custom-containers.json");
            File.WriteAllText(customizationsPath, "invalid json");

            Assert.Throws<JsonReaderException>(() => StorageMigrationRunner.EnsureCurrent(path));
            Assert.AreEqual(8, JObject.Parse(File.ReadAllText(manifestPath))["version"]!.Value<int>());

            File.WriteAllText(customizationsPath, """{"CustomContainers":[]}""");
            StorageMigrationRunner.EnsureCurrent(path);
            StorageMigrationRunner.EnsureCurrent(path);

            Assert.AreEqual(StorageFormat.CurrentVersion, JObject.Parse(File.ReadAllText(manifestPath))["version"]!.Value<int>());
            var snapshot = Directory.GetDirectories(path + "-backups").Single();
            Assert.AreEqual(originalManifest, File.ReadAllText(StorageFormat.ManifestPath(snapshot)));
            Assert.AreEqual($"backup-pre-{App.Version}__1", Path.GetFileName(snapshot));
            Assert.AreEqual(originalSettings, File.ReadAllText(Path.Combine(snapshot, "settings.json")));
            Assert.AreEqual("invalid json", File.ReadAllText(Path.Combine(snapshot, "save-1", "custom-containers.json")));
        });
    }

    [TestMethod]
    public void MigrationBackupUsesTheFirstAvailableNumber()
    {
        WithTemporaryDirectory(path =>
        {
            var backupRoot = path + "-backups";
            var firstBackup = Directory.CreateDirectory(Path.Combine(backupRoot, $"backup-pre-{App.Version}__1"));
            File.WriteAllText(Path.Combine(firstBackup.FullName, "keep.txt"), "original backup");
            Directory.CreateDirectory(Path.Combine(backupRoot, $"backup-pre-{App.Version}__3"));
            File.WriteAllText(StorageFormat.ManifestPath(path), """{"version":8}""");

            StorageMigrationRunner.EnsureCurrent(path);

            var snapshot = Path.Combine(backupRoot, $"backup-pre-{App.Version}__2");
            Assert.AreEqual(8, JObject.Parse(File.ReadAllText(StorageFormat.ManifestPath(snapshot)))["version"]!.Value<int>());
            Assert.AreEqual("original backup", File.ReadAllText(Path.Combine(firstBackup.FullName, "keep.txt")));
            Assert.HasCount(3, Directory.GetDirectories(backupRoot));
        });
    }

    [TestMethod]
    public void BackupFailureLeavesTheDataAndManifestUntouched()
    {
        WithTemporaryDirectory(path =>
        {
            var manifestPath = StorageFormat.ManifestPath(path);
            const string originalManifest = """{"version":7}""";
            File.WriteAllText(manifestPath, originalManifest);
            var settingsPath = Path.Combine(path, "settings.json");
            const string originalSettings = """{"SolverSettings":{"BannedWildPalInternalNames":[]}}""";
            File.WriteAllText(settingsPath, originalSettings);

            using (File.Open(settingsPath, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            {
                var error = Assert.Throws<StorageMigrationBackupException>(() => StorageMigrationRunner.EnsureCurrent(path));
                StringAssert.Contains(error.Message, path + "-backups");
            }

            Assert.AreEqual(originalManifest, File.ReadAllText(manifestPath));
            Assert.AreEqual(originalSettings, File.ReadAllText(settingsPath));
            Assert.IsEmpty(Directory.GetFileSystemEntries(path + "-backups"));

            StorageMigrationRunner.EnsureCurrent(path);
            Assert.AreEqual(originalManifest, File.ReadAllText(StorageFormat.ManifestPath(Directory.GetDirectories(path + "-backups").Single())));
        });
    }

    [TestMethod]
    public void CurrentSettingsRequireEveryField()
    {
        Assert.Throws<JsonSerializationException>(() => AppSettingsJsonSerializer.FromCurrentJson("{}"));
        Assert.Throws<JsonSerializationException>(() => GameSettingsJsonSerializer.FromCurrentJson("{}"));
    }

    [TestMethod]
    public void FutureStorageIsRejectedWithoutChangingFiles()
    {
        WithTemporaryDirectory(path =>
        {
            File.WriteAllText(
                Path.Combine(path, StorageFormat.ManifestFileName),
                JsonConvert.SerializeObject(new StorageManifest { Version = StorageFormat.CurrentVersion + 1 }));
            File.WriteAllText(Path.Combine(path, "settings.json"), "keep");

            Assert.Throws<StorageFormatException>(() => StorageMigrationRunner.EnsureCurrent(path));
            Assert.AreEqual("keep", File.ReadAllText(Path.Combine(path, "settings.json")));
        });
    }

    [TestMethod]
    public void LegacyTargetAndResultAliasesNormalizeToCurrentDtos()
    {
        WithTemporaryDirectory(path =>
        {
            var savePath = Directory.CreateDirectory(Path.Combine(path, "save-1"));
            var targetsPath = Directory.CreateDirectory(Path.Combine(savePath.FullName, "targets"));
            File.WriteAllText(
                Path.Combine(savePath.FullName, "pal-target-ids.json"),
                "{\"OrderedTargetIds\":[\"target-1\"],\"SourcePals\":{\"PalSourceSelections\":[\"ANY\"]}}"
            );
            File.WriteAllText(
                Path.Combine(targetsPath.FullName, "target-1.json"),
                """
                {
                  "Id": "target-1",
                  "TargetPal": "Pal_Internal",
                  "Trait1": "Swift_Internal",
                  "OptionalTrait1": "Runner_Internal",
                  "MinIV_Attack": 25,
                  "CurrentResults": {
                    "Settings": {
                      "GameSettings": { "BreedingTimeMinutes": 5 },
                      "SolverSettings": {
                        "UseGenderReversers": true,
                        "BannedBredPals": [{ "InternalName": "Bred_Internal" }],
                        "BannedWildPals": [{ "InternalName": "Wild_Internal" }]
                      }
                    },
                    "Results": [
                      { "PalReference": { "RefType": "WILD_PAL", "Content": {
                        "PalInternalName": "Pal_Internal", "GuaranteedTraits": ["Swift_Internal"], "NumTraits": 2
                      } } }
                    ]
                  }
                }
                """
            );

            StorageMigrationRunner.EnsureCurrent(path);

            var dto = TargetJsonSerializer.FromCurrentTargetJson(
                File.ReadAllText(Path.Combine(targetsPath.FullName, "target-1.json")));
            Assert.AreEqual("target-1", dto.Id);
            Assert.AreEqual("Pal_Internal", dto.TargetPalInternalName);
            CollectionAssert.AreEqual(new[] { "Swift_Internal", null, null, null }, dto.RequiredPassiveInternalNames);
            Assert.AreEqual(25, dto.MinimumIV_Attack);
            Assert.IsNotNull(dto.CurrentResults);
            Assert.AreEqual(-1, dto.CurrentResults.SelectedResultIndex);
            Assert.AreEqual(300, dto.CurrentResults.GameSettings.BreedingTimeSeconds);
            CollectionAssert.AreEqual(
                new[] { "Bred_Internal" },
                dto.CurrentResults.SolverSettings.BannedBredPalInternalNames);
            CollectionAssert.AreEqual(
                new[] { "Wild_Internal" },
                dto.CurrentResults.SolverSettings.BannedWildPalInternalNames);
            Assert.AreEqual("WILD_PAL", dto.CurrentResults.Results[0].PalReference.RefType);
            Assert.AreEqual(2, dto.CurrentResults.Results[0].PalReference.RandomPassiveCount);
        });
    }

    [TestMethod]
    public void LegacyTargetFilesAreMigratedBeforeCurrentManifest()
    {
        WithTemporaryDirectory(path =>
        {
            var savePath = Directory.CreateDirectory(Path.Combine(path, "save-1"));
            var targetsPath = Directory.CreateDirectory(Path.Combine(savePath.FullName, "targets"));
            File.WriteAllText(Path.Combine(savePath.FullName, "pal-target-ids.json"),
                "{\"OrderedTargetIds\":[\"target-1\"],\"SourcePals\":{\"PalSourceSelections\":[\"ANY\"]}}");
            File.WriteAllText(Path.Combine(targetsPath.FullName, "target-1.json"),
                "{\"Id\":\"target-1\",\"TargetPal\":\"Pal_Internal\",\"Trait1\":\"Swift_Internal\",\"CurrentResults\":null}");

            StorageMigrationRunner.EnsureCurrent(path);

            var migrated = TargetJsonSerializer.FromCurrentTargetJson(
                File.ReadAllText(Path.Combine(targetsPath.FullName, "target-1.json")));
            Assert.AreEqual("Pal_Internal", migrated.TargetPalInternalName);
            Assert.AreEqual("Swift_Internal", migrated.RequiredPassiveInternalNames[0]);
            var manifest = JsonConvert.DeserializeObject<StorageManifest>(
                File.ReadAllText(Path.Combine(path, StorageFormat.ManifestFileName)));
            Assert.IsNotNull(manifest);
            Assert.AreEqual(StorageFormat.CurrentVersion, manifest.Version);
        });
    }

    [TestMethod]
    public void LegacyPalIdentitiesUseInternalNamesAndCurrentDatabaseIds()
    {
        WithTemporaryDirectory(path =>
        {
            var savePath = Directory.CreateDirectory(Path.Combine(path, "save-1"));
            var targetsPath = Directory.CreateDirectory(Path.Combine(savePath.FullName, "targets"));
            File.WriteAllText(
                Path.Combine(savePath.FullName, "pal-target-ids.json"),
                "{\"OrderedTargetIds\":[\"direct\",\"matching\",\"unknown\"],\"SourcePals\":{\"SelectionIds\":[\"ANY\"],\"IncludeBasePals\":true,\"IncludeCustomPals\":true,\"IncludeCagedPals\":true,\"IncludeGlobalStoragePals\":true,\"IncludeExpeditionPals\":true}}"
            );

            var db = PalDB.LoadEmbedded();
            var matchingPal = db.Pals.Skip(1).First();
            var fallbackPal = db.Pals.First();
            File.WriteAllText(
                Path.Combine(targetsPath.FullName, "direct.json"),
                "{\"Id\":\"direct\",\"TargetPal\":\"DirectInternalName\",\"CurrentResults\":null}"
            );
            File.WriteAllText(
                Path.Combine(targetsPath.FullName, "matching.json"),
                $"{{\"Id\":\"matching\",\"TargetPal\":{{\"PalDexNo\":{matchingPal.Id.PalDexNo},\"IsVariant\":{matchingPal.Id.IsVariant.ToString().ToLowerInvariant()}}},\"CurrentResults\":null}}"
            );
            File.WriteAllText(
                Path.Combine(targetsPath.FullName, "unknown.json"),
                "{\"Id\":\"unknown\",\"TargetPal\":-1,\"CurrentResults\":null}"
            );

            StorageMigrationRunner.EnsureCurrent(path);

            Assert.AreEqual(
                "DirectInternalName",
                TargetJsonSerializer.FromCurrentTargetJson(File.ReadAllText(Path.Combine(targetsPath.FullName, "direct.json"))).TargetPalInternalName);
            Assert.AreEqual(
                matchingPal.InternalName,
                TargetJsonSerializer.FromCurrentTargetJson(File.ReadAllText(Path.Combine(targetsPath.FullName, "matching.json"))).TargetPalInternalName);
            Assert.AreEqual(
                fallbackPal.InternalName,
                TargetJsonSerializer.FromCurrentTargetJson(File.ReadAllText(Path.Combine(targetsPath.FullName, "unknown.json"))).TargetPalInternalName);
        });
    }

    [TestMethod]
    public void TargetIndexInvalidEntriesAreSanitizedInOrder()
    {
        var index = TargetJsonSerializer.FromCurrentJson(
            """
            {
              "OrderedTargetIds": ["target-1", " ", "target-1", "../escape", "target-2"],
              "SourcePals": {
                "SelectionIds": ["ANY", "", "ANY", "BASE"],
                "IncludeBasePals": true,
                "IncludeCustomPals": true,
                "IncludeCagedPals": true,
                "IncludeGlobalStoragePals": true,
                "IncludeExpeditionPals": true
              }
            }
            """);

        TargetPersistenceService.SanitizeIndex(index);

        CollectionAssert.AreEqual(new[] { "target-1", "target-2" }, index.OrderedTargetIds);
        CollectionAssert.AreEqual(new[] { "ANY", "BASE" }, index.SourcePals.SelectionIds);
    }

    [TestMethod]
    public void V1SettingsReceiveFrozenDisposableImplantsWithoutCurrentReader()
    {
        WithTemporaryDirectory(path =>
        {
            File.WriteAllText(Path.Combine(path, StorageFormat.ManifestFileName), "{\"version\":1}");
            File.WriteAllText(
                Path.Combine(path, "settings.json"),
                """
                {
                  "ExtraSaveLocations": [],
                  "FakeSaveNames": [],
                  "SolverSettings": {
                    "MaxBreedingSteps": 10,
                    "MaxSolverIterations": 20,
                    "MaxWildPals": 1,
                    "MaxInputIrrelevantPassives": 3,
                    "MaxBredIrrelevantPassives": 1,
                    "MaxThreads": 0,
                    "MaxGoldCost": 0,
                    "UseGenderReversers": false,
                    "BannedBredPalInternalNames": [],
                    "BannedWildPalInternalNames": ["PlantSlime_Flower"],
                    "BannedSurgeryPassiveInternalNames": ["user-choice"]
                  },
                  "PassiveSkillsPresets": [],
                  "PalListPresets": [],
                  "SelectedGameIdentifier": null,
                  "Locale": 1,
                  "IsDarkTheme": true,
                  "BreedingResultListColumns": {"ColumnVisibility": {}, "ColumnOrder": []},
                  "UiLayout": {"Windows": {}, "Grids": {}},
                  "SkippedAppVersion": null,
                  "UnknownFutureProperty": {"keep": true}
                }
                """
            );

            StorageMigrationRunner.EnsureCurrent(path);

            var raw = JObject.Parse(File.ReadAllText(Path.Combine(path, "settings.json")));
            var unknownPropertyWasPreserved = raw["UnknownFutureProperty"]?["keep"]?.Value<bool>();
            Assert.IsNotNull(unknownPropertyWasPreserved);
            Assert.IsTrue(unknownPropertyWasPreserved.Value);

            var settings = AppSettingsJsonSerializer.FromCurrentJson(raw.ToString(Formatting.None));
            Assert.IsFalse(settings.SolverSettings.SkipSurgerySearch);
            CollectionAssert.Contains(settings.SolverSettings.BannedSurgeryPassiveInternalNames, "user-choice");
            CollectionAssert.Contains(settings.SolverSettings.BannedSurgeryPassiveInternalNames, "SwimSpeed_up_3");
            CollectionAssert.Contains(settings.SolverSettings.BannedSurgeryPassiveInternalNames, "PAL_ALLAttack_up3");
        });
    }

    [TestMethod]
    public void LegacyCustomizationsNormalizeToCurrentDto()
    {
        WithTemporaryDirectory(path =>
        {
            var savePath = Directory.CreateDirectory(Path.Combine(path, "save-1"));
            File.WriteAllText(
                Path.Combine(savePath.FullName, "custom-containers.json"),
                """
                {
                  "CustomContainers": [
                    {
                      "Label": "favorites",
                      "Contents": [
                        {
                          "InternalName": "Pal_Internal",
                          "Location": {"ContainerId": null, "Type": "Custom", "Index": 2},
                          "Gender": "MALE",
                          "Traits": ["Swift_Internal"],
                          "OwnerPlayerId": null,
                          "NickName": null,
                          "InstanceId": null,
                          "Level": 1,
                          "IV_HP": 10,
                          "IV_Melee": 20,
                          "IV_Shot": 30,
                          "IV_Defense": 40,
                          "IsOnExpedition": false
                        }
                      ]
                    }
                  ]
                }
                """
            );

            StorageMigrationRunner.EnsureCurrent(path);

            var dto = CustomizationsJsonSerializer.FromCurrentJson(
                File.ReadAllText(Path.Combine(savePath.FullName, "custom-containers.json")));
            Assert.AreEqual("favorites", dto.CustomContainers[0].Label);
            Assert.AreEqual("Pal_Internal", dto.CustomContainers[0].Contents[0].InternalName);
            CollectionAssert.AreEqual(new[] { "Swift_Internal" }, dto.CustomContainers[0].Contents[0].PassiveSkills);
            Assert.AreEqual(40, dto.CustomContainers[0].Contents[0].IV_Defense);
        });
    }

    [TestMethod]
    public void VersionThreeDocumentsGainAttackInheritanceFields()
    {
        WithTemporaryDirectory(path =>
        {
            File.WriteAllText(
                StorageFormat.ManifestPath(path),
                JsonConvert.SerializeObject(new StorageManifest { Version = 3 })
            );
            File.WriteAllText(
                Path.Combine(path, "settings.json"),
                """{"SolverSettings":{"BannedWildPalInternalNames":[]}}"""
            );
            var targetsPath = Directory.CreateDirectory(Path.Combine(path, "save-1", "targets"));
            var targetPath = Path.Combine(targetsPath.FullName, "target.json");
            File.WriteAllText(
                targetPath,
                """
                {
                  "CurrentResults": {
                    "SolverSettings": {},
                    "Results": [
                      {
                        "PalReference": {
                          "RefType": "BRED_PAL",
                          "Parent1": {"RefType": "WILD_PAL"},
                          "Parent2": {"RefType": "WILD_PAL"}
                        }
                      }
                    ]
                  }
                }
                """
            );

            StorageMigrationRunner.EnsureCurrent(path);

            var settings = JObject.Parse(File.ReadAllText(Path.Combine(path, "settings.json")));
            var target = JObject.Parse(File.ReadAllText(targetPath));
            var reference = (JObject)target["CurrentResults"]!["Results"]![0]!["PalReference"]!;

            Assert.IsInstanceOfType<JArray>(target["RequiredAttackInternalNames"]);
            Assert.AreEqual(JTokenType.Null, reference["AvgRequiredBreedings"]!.Type);
            Assert.AreEqual(JTokenType.Null, reference["MaterializedAttackInheritance"]!.Type);
            Assert.AreEqual(JTokenType.Null, reference["Parent1"]!["MaterializedAttackInheritance"]!.Type);
        });
    }

    [TestMethod]
    public void LegacyAttackSettingsAndTargetsSurviveFormalization()
    {
        WithTemporaryDirectory(path =>
        {
            var savePath = Directory.CreateDirectory(Path.Combine(path, "save-1"));
            var monolithPath = Path.Combine(savePath.FullName, "pal-targets.json");
            const string monolith = """
                {
                  "Targets": [
                    {
                      "Id": "attack-target",
                      "TargetPal": "Pal_Internal",
                      "RequiredAttacks": ["Attack_A", "Attack_B"],
                      "CurrentResults": null
                    }
                  ]
                }
                """;
            File.WriteAllText(monolithPath, monolith);

            StorageMigrationRunner.EnsureCurrent(path);

            var snapshot = Directory.GetDirectories(path + "-backups").Single();
            Assert.AreEqual(monolith, File.ReadAllText(Path.Combine(snapshot, "save-1", "pal-targets.json")));
            Assert.IsFalse(File.Exists(monolithPath));
            Assert.IsEmpty(Directory.GetFiles(path, "*.bak", SearchOption.AllDirectories));

            var target = JObject.Parse(File.ReadAllText(
                Path.Combine(savePath.FullName, "targets", "attack-target.json")
            ));

            CollectionAssert.AreEqual(
                new[] { "Attack_A", "Attack_B" },
                target["RequiredAttackInternalNames"]!.Values<string>().ToArray()
            );
        });
    }

    [TestMethod]
    public void LegacyTargetIdCannotEscapeTheTargetsDirectory()
    {
        Assert.Throws<StorageFormatException>(() => TargetPersistenceService.TargetFileName("../outside"));
    }

    [TestMethod]
    public void EveryProductionPalReferenceVariantRoundTrips()
    {
        var db = PalDB.LoadEmbedded();
        var pal = "Beakon".ToPal(db);
        var swift = "Swift".ToStandardPassive(db);
        var ivs = new IV_Set(
            new IV_Value(true, 80, 100),
            IV_Value.Random,
            new IV_Value(false, 0, 50));

        OwnedPalReference Owned(PalGender gender) => new(
            new PalInstance
            {
                Pal = pal,
                Location = new PalLocation { Type = LocationType.Palbox, ContainerId = "box", Index = 1 },
                Gender = gender,
                PassiveSkills = [swift],
                ActiveSkills = [],
                EquippedActiveSkills = [],
            },
            [swift],
            ivs,
            AttackProfile.Inactive);

        var male = Owned(PalGender.MALE);
        var female = Owned(PalGender.FEMALE);
        var wild = new WildPalReference(pal, [], 1, db.BreedingMechanics, AttackProfile.Inactive, null);
        var bred = new BredPalReference(GameSettings.Defaults, pal, PalGender.WILDCARD, male, wild, null, [swift], new(BreedingMethod.Ordinary, 1), ivs, 1, AttackProfile.Inactive, null, null);
        var composite = new CompositeOwnedPalReference(male, female);
        var surgery = new SurgeryTablePalReference(wild, [new AddPassiveSurgeryOperation(swift)]);
        var settings = new SerializableSolverSettings();

        foreach (var original in new IPalReference[] { male, wild, bred, composite, surgery })
        {
            var json = JsonConvert.SerializeObject(ResultJsonSerializer.ToDto(original));
            var dto = JsonConvert.DeserializeObject<PalReferenceDto>(json);
            Assert.IsNotNull(dto);

            var roundTripped = ResultJsonSerializer.FromDto(dto, db, GameSettings.Defaults, settings);
            Assert.AreEqual(original.GetType(), roundTripped.GetType());
            Assert.AreEqual(original.Pal.InternalName, roundTripped.Pal.InternalName);
            CollectionAssert.AreEqual(
                original.EffectivePassives.ConvertAll(passive => passive.InternalName),
                roundTripped.EffectivePassives.ConvertAll(passive => passive.InternalName));
        }
    }

    [TestMethod]
    public void OwnedPalResultRoundTripPreservesRealSaveLocation()
    {
        var db = PalDB.LoadEmbedded();
        var containerId = Guid.NewGuid().ToString();
        var original = new OwnedPalReference(
            new PalInstance
            {
                Pal = "Beakon".ToPal(db),
                Location = new PalLocation
                {
                    ContainerId = containerId,
                    Type = LocationType.Base,
                    Index = 7,
                },
                Gender = PalGender.MALE,
                PassiveSkills = [],
                ActiveSkills = [],
                EquippedActiveSkills = [],
            },
            [],
            new IV_Set(IV_Value.Random, IV_Value.Random, IV_Value.Random),
            AttackProfile.Inactive);

        var dto = JsonConvert.DeserializeObject<PalReferenceDto>(
            JsonConvert.SerializeObject(ResultJsonSerializer.ToDto(original)));
        var restored = (OwnedPalReference)ResultJsonSerializer.FromDto(
            dto,
            db,
            GameSettings.Defaults,
            new SerializableSolverSettings());

        Assert.AreEqual(LocationType.Base, restored.UnderlyingInstance.Location.Type);
        Assert.AreEqual(containerId, restored.UnderlyingInstance.Location.ContainerId);
        Assert.AreEqual(original.UnderlyingInstance.Location.ToString(), restored.UnderlyingInstance.Location.ToString());
    }

    [TestMethod]
    public void PalInstanceSnapshotRoundTripPreservesRank()
    {
        var db = PalDB.LoadEmbedded();
        var dto = CustomizationsJsonSerializer.ToDto(MakeInstanceWithRank(db, 4));

        var restored = CustomizationsJsonSerializer.FromDto(
            JsonConvert.DeserializeObject<PalInstanceSnapshotDto>(JsonConvert.SerializeObject(dto)),
            db);

        Assert.AreEqual(4, restored.Rank);
    }

    [TestMethod]
    public void CustomPalsDefaultToRankOne()
    {
        var db = PalDB.LoadEmbedded();
        var instance = MakeInstanceWithRank(db, 4);
        instance.Location.Type = LocationType.Custom;

        Assert.AreEqual(1, new CustomPalInstanceViewModel(instance).ModelObject.Rank);
    }

    [TestMethod]
    public void VersionSixMigratesRankOnCustomPalsAndNestedResults()
    {
        WithTemporaryDirectory(path =>
        {
            File.WriteAllText(StorageFormat.ManifestPath(path), JsonConvert.SerializeObject(new StorageManifest { Version = 6 }));
            var db = PalDB.LoadEmbedded();
            var pal = "Beakon".ToPal(db);
            var ivs = new IV_Set(IV_Value.Random, IV_Value.Random, IV_Value.Random);
            OwnedPalReference Owned(PalGender gender, int rank) => new(MakeInstanceWithRank(db, rank, gender), [], ivs, AttackProfile.Inactive);

            var saveDirectory = Directory.CreateDirectory(Path.Combine(path, "save"));
            var customizations = JObject.FromObject(CustomizationsJsonSerializer.ToDto(new SaveCustomizations
            {
                CustomContainers = [new CustomContainer { Label = "favorites", Contents = [MakeInstanceWithRank(db, 1)] }],
            }));
            ((JObject)customizations.SelectToken("$.CustomContainers[0].Contents[0]")!).Remove("Rank");
            var customizationsPath = Path.Combine(saveDirectory.FullName, "custom-containers.json");
            File.WriteAllText(customizationsPath, customizations.ToString());

            var composite = new CompositeOwnedPalReference(Owned(PalGender.MALE, 1), Owned(PalGender.FEMALE, 1));
            var root = new BredPalReference(new GameSettings(), pal, PalGender.WILDCARD, composite, Owned(PalGender.MALE, 4),
                null, [], new(BreedingMethod.Ordinary, 1), ivs, 1, AttackProfile.Inactive, null, null);
            var reference = JObject.FromObject(ResultJsonSerializer.ToDto(root));
            foreach (var instance in reference.SelectTokens("$..Instance").OfType<JObject>().Where(i => i["Rank"]!.ToObject<int>() != 4).ToList())
                instance.Remove("Rank");
            var results = JObject.FromObject(new BreedingResultListDto
            {
                GameSettings = ResultJsonSerializer.ToDto(new GameSettings()),
                SolverSettings = ResultJsonSerializer.ToDto(new SerializableSolverSettings()),
                Results = [new BreedingResultDto { PalReference = ResultJsonSerializer.ToDto(root) }],
                SelectedResultIndex = 0
            });
            results["Results"]![0]!["PalReference"] = reference;
            var targets = Directory.CreateDirectory(Path.Combine(saveDirectory.FullName, "targets"));
            var targetPath = Path.Combine(targets.FullName, "target.json");
            var targetDocument = JObject.FromObject(TargetJsonSerializer.ToDto(
                new PalSpecifierViewModel("target", new PalSpecifier { Pal = pal }), db, new GameSettings()));
            targetDocument["CurrentResults"] = results;
            File.WriteAllText(targetPath, targetDocument.ToString());

            StorageMigrationRunner.EnsureCurrent(path);

            var restored = CustomizationsJsonSerializer.ToRuntime(
                CustomizationsJsonSerializer.FromCurrentJson(File.ReadAllText(customizationsPath)), db);
            Assert.AreEqual(1, restored.CustomContainers.Single().Contents.Single().Rank);

            var migratedTarget = JObject.Parse(File.ReadAllText(targetPath));
            Assert.IsNotNull(TargetJsonSerializer.FromCurrentTargetJson(migratedTarget.ToString()));
            CollectionAssert.AreEquivalent(
                new[] { 1, 1, 4 },
                migratedTarget.SelectTokens("$..Instance").OfType<JObject>().Select(i => i["Rank"]!.ToObject<int>()).ToArray());

            Assert.AreEqual(StorageFormat.CurrentVersion, JsonConvert.DeserializeObject<StorageManifest>(File.ReadAllText(StorageFormat.ManifestPath(path)))!.Version);
        });
    }

    private static PalInstance MakeInstanceWithRank(PalDB db, int rank, PalGender gender = PalGender.MALE) => new()
    {
        Pal = "Beakon".ToPal(db),
        Location = new PalLocation { Type = LocationType.Palbox, ContainerId = "box", Index = 1 },
        Gender = gender,
        PassiveSkills = [],
        ActiveSkills = [],
        EquippedActiveSkills = [],
        Rank = rank,
    };

    [TestMethod]
    public void SavedResultsDeferGraphsAndPreserveSelectionAndCheckmarks()
    {
        var db = PalDB.LoadEmbedded();
        var pal = "Beakon".ToPal(db);
        var wild = new WildPalReference(pal, [], 1, db.BreedingMechanics, AttackProfile.Inactive, null);
        var dto = new BreedingResultListDto
        {
            GameSettings = ResultJsonSerializer.ToDto(GameSettings.Defaults),
            SolverSettings = ResultJsonSerializer.ToDto(new SerializableSolverSettings()),
            Results =
            [
                new BreedingResultDto { PalReference = ResultJsonSerializer.ToDto(wild), CheckedNodes = [0] },
                new BreedingResultDto { PalReference = ResultJsonSerializer.ToDto(wild), CheckedNodes = [0] },
            ],
            SelectedResultIndex = 1,
        };

        var json = JsonConvert.SerializeObject(dto);
        var restoredDto = JsonConvert.DeserializeObject<BreedingResultListDto>(json);
        Assert.AreEqual(1, restoredDto!.SelectedResultIndex);

        var target = new PalSpecifier { Pal = pal };
        var restored = ResultJsonSerializer.FromDto(
            restoredDto,
            db,
            null,
            GameSettings.Defaults,
            target,
            null,
            null);
        Assert.AreSame(restored.Results[1], restored.SelectedResult);

        var saved = ResultJsonSerializer.ToDto(restored, db, GameSettings.Defaults, target);
        Assert.AreEqual(1, saved.SelectedResultIndex);
        CollectionAssert.AreEqual(new[] { 0 }, saved.Results[0].CheckedNodes);
        Assert.IsFalse(restored.Results.Any(result => result.IsGraphBuilt));

        var changes = 0;
        restored.CheckedStateChanged += (_, _) => changes++;
        var selectedNode = restored.SelectedResult.Graph.Nodes.Single();
        Assert.IsTrue(selectedNode.IsChecked);
        Assert.AreEqual(0, changes);
        Assert.IsFalse(restored.Results[0].IsGraphBuilt);
        selectedNode.IsChecked = false;
        Assert.AreEqual(1, changes);

        restored.UpdateCachedData(null, GameSettings.Defaults);
        Assert.AreSame(restored.Results[1], restored.SelectedResult);
        Assert.AreEqual(1, changes);
        Assert.IsFalse(restored.Results.Any(result => result.IsGraphBuilt));
        Assert.IsTrue(restored.Results[0].Graph.Nodes.Single().IsChecked);
        Assert.IsFalse(restored.Results[1].Graph.Nodes.Single().IsChecked);

        restored.SelectedResult = restored.Results[0];
        Assert.AreEqual(2, changes);
    }

    [TestMethod]
    public void DeferredGraphFailurePreservesSavedCheckmarksUntilRefresh()
    {
        var db = PalDB.LoadEmbedded();
        var settings = new GameSettings();
        var validWidth = settings.LocationTypeGridWidths[LocationType.Palbox];
        settings.LocationTypeGridWidths[LocationType.Palbox] = 0;
        var owned = new OwnedPalReference(MakeInstanceWithRank(db, 1), [], new IV_Set(), AttackProfile.Inactive);
        var row = new BreedingResultViewModel(null, settings, owned, []) { CheckedNodeIndices = [0] };
        var results = new BreedingResultListViewModel { Results = [row] };

        Assert.IsNull(row.Graph);
        settings.LocationTypeGridWidths[LocationType.Palbox] = validWidth;
        Assert.IsNull(row.Graph);
        Assert.IsFalse(row.CheckedNodes.Any());
        Assert.IsTrue(row.HasValue);
        Assert.AreSame(row, results.SelectedResult);

        var target = new PalSpecifier { Pal = owned.Pal };
        var saved = ResultJsonSerializer.ToDto(results, db, settings, target);
        CollectionAssert.AreEqual(new[] { 0 }, saved.Results.Single().CheckedNodes);

        results.UpdateCachedData(null, settings);
        Assert.IsTrue(results.SelectedResult.Graph.Nodes.Single().IsChecked);
    }

    [TestMethod]
    public void CustomContentsUseTheirOwningContainerLocation()
    {
        var db = PalDB.LoadEmbedded();
        var pal = "Beakon".ToPal(db);
        var dto = new SaveCustomizationsDto
        {
            CustomContainers =
            [
                new CustomContainerDto
                {
                    Label = "favorites",
                    Contents =
                    [
                        new PalInstanceSnapshotDto
                        {
                            InternalName = pal.InternalName,
                            Location = new PalLocationDto
                            {
                                ContainerId = "real-save-container",
                                Type = LocationType.Palbox,
                                Index = 2,
                            },
                            Gender = PalGender.MALE,
                            PassiveSkills = [],
                            ActiveSkills = [],
                            EquippedActiveSkills = [],
                        },
                    ],
                },
            ],
        };

        var restored = CustomizationsJsonSerializer.ToRuntime(dto, db).CustomContainers.Single().Contents.Single();

        Assert.AreEqual(LocationType.Custom, restored.Location.Type);
        Assert.AreEqual("favorites", restored.Location.ContainerId);
    }

    [TestMethod]
    public void VersionFiveMigratesLevelRequirementsOnEveryNestedReference()
    {
        WithTemporaryDirectory(path =>
        {
            File.WriteAllText(StorageFormat.ManifestPath(path), JsonConvert.SerializeObject(new StorageManifest { Version = 5 }));
            var settings = JObject.FromObject(AppSettingsJsonSerializer.ToDto(new AppSettings()));
            File.WriteAllText(Path.Combine(path, "settings.json"), settings.ToString());

            var db = PalDB.LoadEmbedded();
            var pal = "Beakon".ToPal(db);
            OwnedPalReference Owned(PalGender gender) => new(new PalInstance
            {
                Pal = pal, Gender = gender, PassiveSkills = [],
                ActiveSkills = [], EquippedActiveSkills = [],
                Location = new PalLocation { Type = LocationType.Palbox, ContainerId = "box", Index = 1 }
            }, [], new IV_Set(IV_Value.Random, IV_Value.Random, IV_Value.Random), AttackProfile.Inactive);
            var composite = new CompositeOwnedPalReference(Owned(PalGender.MALE), Owned(PalGender.FEMALE));
            var wild = new WildPalReference(pal, [], 0, db.BreedingMechanics, AttackProfile.Inactive, null);
            var surgery = new SurgeryTablePalReference(wild, []);
            var root = new BredPalReference(new GameSettings(), pal, PalGender.WILDCARD, composite, surgery,
                null, [], new(BreedingMethod.Ordinary, 1), new IV_Set(IV_Value.Random, IV_Value.Random, IV_Value.Random), 1, AttackProfile.Inactive, null, null);
            var reference = JObject.FromObject(ResultJsonSerializer.ToDto(root));
            var references = reference.DescendantsAndSelf().OfType<JObject>().Where(o => o["RefType"] != null).ToArray();
            foreach (var item in references) item.Remove("LevelRequirements");
            var results = JObject.FromObject(new BreedingResultListDto
            {
                GameSettings = ResultJsonSerializer.ToDto(new GameSettings()),
                SolverSettings = ResultJsonSerializer.ToDto(new SerializableSolverSettings()),
                Results = [new BreedingResultDto { PalReference = ResultJsonSerializer.ToDto(root) }],
                SelectedResultIndex = 0
            });
            results["Results"]![0]!["PalReference"] = reference;
            var targets = Directory.CreateDirectory(Path.Combine(path, "save", "targets"));
            var targetPath = Path.Combine(targets.FullName, "target.json");
            var targetDocument = JObject.FromObject(TargetJsonSerializer.ToDto(
                new PalSpecifierViewModel("target", new PalSpecifier { Pal = pal }), db, new GameSettings()));
            targetDocument["CurrentResults"] = results;
            File.WriteAllText(targetPath, targetDocument.ToString());
            var preservedPath = Path.Combine(targets.FullName, "preserved.json");
            var preserved = new JObject
            {
                ["CurrentResults"] = new JObject
                {
                    ["SolverSettings"] = new JObject(),
                    ["Results"] = new JArray(new JObject
                    {
                        ["PalReference"] = new JObject { ["LevelRequirements"] = new JObject { ["InitialLevel"] = 5, ["FinalLevel"] = 20 } }
                    })
                }
            };
            File.WriteAllText(preservedPath, preserved.ToString());

            StorageMigrationRunner.EnsureCurrent(path);
            Assert.IsNotNull(AppSettingsJsonSerializer.FromCurrentJson(File.ReadAllText(Path.Combine(path, "settings.json"))));
            var migratedSettings = JObject.Parse(File.ReadAllText(Path.Combine(path, "settings.json")));
            Assert.HasCount(0, migratedSettings.SelectTokens("$..TrainPals").ToArray());
            var migratedTarget = JObject.Parse(File.ReadAllText(targetPath));
            Assert.IsNotNull(TargetJsonSerializer.FromCurrentTargetJson(migratedTarget.ToString()));
            Assert.HasCount(0, migratedTarget.SelectTokens("$..TrainPals").ToArray());
            Assert.IsNull(migratedTarget["LevelRequirements"]);
            var migrated = migratedTarget["CurrentResults"]!;
            Assert.IsNull(migrated["LevelRequirements"]);
            var dto = migrated.ToObject<BreedingResultListDto>()!;
            var migratedReferences = ((JObject)migrated["Results"]![0]!["PalReference"]!).DescendantsAndSelf()
                .OfType<JObject>().Where(o => o["RefType"] != null).ToArray();
            Assert.HasCount(6, migratedReferences);
            Assert.HasCount(6, migratedTarget.SelectTokens("$..LevelRequirements").ToArray());
            Assert.IsTrue(migratedReferences.All(o => o["LevelRequirements"]?.Type == JTokenType.Null));
            Assert.IsNotNull(ResultJsonSerializer.FromDto(dto.Results[0].PalReference, db, new GameSettings(), new SerializableSolverSettings()));
            preserved["CurrentResults"]!["SolverSettings"]!["AllowSpecialCakesForPassives"] = false;
            Assert.IsTrue(JToken.DeepEquals(preserved, JObject.Parse(File.ReadAllText(preservedPath))));
            Assert.AreEqual(StorageFormat.CurrentVersion, JsonConvert.DeserializeObject<StorageManifest>(File.ReadAllText(StorageFormat.ManifestPath(path)))!.Version);
            var migratedText = File.ReadAllText(targetPath);
            StorageMigrationRunner.EnsureCurrent(path);
            Assert.AreEqual(migratedText, File.ReadAllText(targetPath));
        });
    }

    [TestMethod]
    [DataRow(6, null)]
    [DataRow(6, false)]
    [DataRow(6, true)]
    [DataRow(7, null)]
    [DataRow(7, false)]
    [DataRow(7, true)]
    public void PassiveCakePolicyMigrationPreservesExistingChoices(int version, bool? existingChoice)
    {
        WithTemporaryDirectory(path =>
        {
            File.WriteAllText(StorageFormat.ManifestPath(path),
                JsonConvert.SerializeObject(new StorageManifest { Version = version }));
            var settingsPath = Path.Combine(path, "settings.json");
            var settings = JObject.FromObject(AppSettingsJsonSerializer.ToDto(new AppSettings()));
            var results = JObject.FromObject(new BreedingResultListDto
            {
                GameSettings = ResultJsonSerializer.ToDto(new GameSettings()),
                SolverSettings = ResultJsonSerializer.ToDto(new SerializableSolverSettings()),
                Results = [],
                SelectedResultIndex = -1,
            });
            foreach (var solverSettings in new[] { (JObject)settings["SolverSettings"]!, (JObject)results["SolverSettings"]! })
                if (existingChoice is bool choice)
                    solverSettings["AllowSpecialCakesForPassives"] = choice;
                else
                    solverSettings.Remove("AllowSpecialCakesForPassives");
            var originalSettings = settings.ToString();
            File.WriteAllText(settingsPath, originalSettings);
            var targets = Directory.CreateDirectory(Path.Combine(path, "save", "targets"));
            var targetPath = Path.Combine(targets.FullName, "target.json");
            var originalTarget = new JObject { ["CurrentResults"] = results }.ToString();
            File.WriteAllText(targetPath, originalTarget);
            var emptyTargetPath = Path.Combine(targets.FullName, "empty.json");
            File.WriteAllText(emptyTargetPath, """{"CurrentResults":null}""");

            StorageMigrationRunner.EnsureCurrent(path);

            var migratedSettings = AppSettingsJsonSerializer.FromCurrentJson(File.ReadAllText(settingsPath));
            Assert.AreEqual(existingChoice ?? false, migratedSettings.SolverSettings.AllowSpecialCakesForPassives);
            var migrated = JObject.Parse(File.ReadAllText(targetPath));
            var migratedResults = ResultJsonSerializer.FromCurrentJson(migrated["CurrentResults"]!.ToString());
            Assert.AreEqual(existingChoice ?? false, migratedResults.SolverSettings.AllowSpecialCakesForPassives);
            Assert.AreEqual(JTokenType.Null, JObject.Parse(File.ReadAllText(emptyTargetPath))["CurrentResults"]!.Type);
            var snapshot = Directory.GetDirectories(path + "-backups").Single();
            Assert.AreEqual(originalSettings, File.ReadAllText(Path.Combine(snapshot, Path.GetRelativePath(path, settingsPath))));
            Assert.AreEqual(originalTarget, File.ReadAllText(Path.Combine(snapshot, Path.GetRelativePath(path, targetPath))));
            Assert.AreEqual(StorageFormat.CurrentVersion,
                JsonConvert.DeserializeObject<StorageManifest>(File.ReadAllText(StorageFormat.ManifestPath(path)))!.Version);
            var migratedText = File.ReadAllText(targetPath);
            StorageMigrationRunner.EnsureCurrent(path);
            Assert.AreEqual(migratedText, File.ReadAllText(targetPath));
        });
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void VersionNineAddsWildGoldChikipiBanOnce(bool alreadyBanned)
    {
        WithTemporaryDirectory(path =>
        {
            File.WriteAllText(StorageFormat.ManifestPath(path), """{"version":9}""");
            var settingsPath = Path.Combine(path, "settings.json");
            var settings = JObject.FromObject(AppSettingsJsonSerializer.ToDto(new AppSettings()));
            var solverSettings = (JObject)settings["SolverSettings"]!;
            var banned = new JArray("PlantSlime_Flower", "user-choice");
            if (alreadyBanned)
                banned.Add("ChickenPal_Gold");
            solverSettings["BannedWildPalInternalNames"] = banned;
            solverSettings["BannedBredPalInternalNames"] = new JArray("bred-choice");
            settings["UnknownSetting"] = "preserved";
            var originalSettings = settings.ToString();
            File.WriteAllText(settingsPath, originalSettings);
            var targets = Directory.CreateDirectory(Path.Combine(path, "save", "targets"));
            var targetPath = Path.Combine(targets.FullName, "target.json");
            var originalTarget = new JObject
            {
                ["CurrentResults"] = new JObject { ["SolverSettings"] = solverSettings.DeepClone() },
            }.ToString();
            File.WriteAllText(targetPath, originalTarget);

            StorageMigrationRunner.EnsureCurrent(path);

            var migratedText = File.ReadAllText(settingsPath);
            var migrated = JObject.Parse(migratedText);
            var expected = (JObject)settings.DeepClone();
            expected["SolverSettings"]!["BannedWildPalInternalNames"] = new JArray("PlantSlime_Flower", "user-choice", "ChickenPal_Gold");
            Assert.IsTrue(JToken.DeepEquals(expected, migrated));
            Assert.AreEqual(originalTarget, File.ReadAllText(targetPath));
            var snapshot = Directory.GetDirectories(path + "-backups").Single();
            Assert.AreEqual(originalSettings, File.ReadAllText(Path.Combine(snapshot, "settings.json")));
            Assert.AreEqual(StorageFormat.CurrentVersion,
                JsonConvert.DeserializeObject<StorageManifest>(File.ReadAllText(StorageFormat.ManifestPath(path)))!.Version);

            StorageMigrationRunner.EnsureCurrent(path);
            Assert.AreEqual(migratedText, File.ReadAllText(settingsPath));

            // a later opt-in survives startup once the migration has run
            migrated["SolverSettings"]!["BannedWildPalInternalNames"] = new JArray("PlantSlime_Flower", "user-choice");
            var optedIn = migrated.ToString();
            File.WriteAllText(settingsPath, optedIn);
            StorageMigrationRunner.EnsureCurrent(path);
            Assert.AreEqual(optedIn, File.ReadAllText(settingsPath));
        });
    }

    [TestMethod]
    public void VersionEightRemovesOnlyLegacyPalInstanceIds()
    {
        WithTemporaryDirectory(path =>
        {
            var manifestPath = StorageFormat.ManifestPath(path);
            File.WriteAllText(manifestPath, """{"version":8}""");
            var save = Directory.CreateDirectory(Path.Combine(path, "save"));
            var targets = Directory.CreateDirectory(Path.Combine(save.FullName, "targets"));
            var customizationsPath = Path.Combine(save.FullName, "custom-containers.json");
            var targetPath = Path.Combine(targets.FullName, "target.json");
            var unaffectedPath = Path.Combine(targets.FullName, "unaffected.json");
            const string customizations = """{"CustomContainers":[{"Contents":[{"InstanceId":null,"Level":5}]}]}""";
            const string target = """
                {
                  "InstanceId":"unrelated",
                  "CurrentResults":{"Results":[
                    {"PalReference":{"RefType":"OWNED_PAL","Instance":{
                      "InstanceId":"bare",
                      "PalInstanceId":{"PlayerUId":"00000000-0000-0000-0000-000000000000","InstanceId":"1a84f341-4c2b-4a82-9729-a0ed0d88ca1f"}
                    }}},
                    {"PalReference":{"RefType":"SURGERY_PAL","Input":{"RefType":"OWNED_PAL","Instance":{"InstanceId":"legacy","Level":7}}}}
                  ]}
                }
                """;
            const string unaffected = """{"CurrentResults":null}""";
            File.WriteAllText(customizationsPath, customizations);
            File.WriteAllText(targetPath, target);
            File.WriteAllText(targetPath + ".bak", "earlier backup");
            File.WriteAllText(unaffectedPath, unaffected);

            StorageMigrationRunner.EnsureCurrent(path);

            var custom = JObject.Parse(File.ReadAllText(customizationsPath));
            var customPal = custom["CustomContainers"]![0]!["Contents"]![0]!;
            Assert.IsNull(customPal["InstanceId"]);
            Assert.AreEqual(5, customPal["Level"]!.Value<int>());
            var migratedTarget = JObject.Parse(File.ReadAllText(targetPath));
            Assert.AreEqual("unrelated", migratedTarget["InstanceId"]!.Value<string>());
            var results = migratedTarget["CurrentResults"]!["Results"]!;
            var direct = results[0]!["PalReference"]!["Instance"]!;
            Assert.IsNull(direct["InstanceId"]);
            Assert.IsTrue(JToken.DeepEquals(JObject.Parse(target)["CurrentResults"]!["Results"]![0]!["PalReference"]!["Instance"]!["PalInstanceId"], direct["PalInstanceId"]));
            var nested = results[1]!["PalReference"]!["Input"]!["Instance"]!;
            Assert.IsNull(nested["InstanceId"]);
            Assert.IsNull(nested["PalInstanceId"]);
            Assert.AreEqual(7, nested["Level"]!.Value<int>());
            var snapshot = Directory.GetDirectories(path + "-backups").Single();
            Assert.AreEqual(customizations, File.ReadAllText(Path.Combine(snapshot, "save", "custom-containers.json")));
            Assert.AreEqual(target, File.ReadAllText(Path.Combine(snapshot, "save", "targets", "target.json")));
            Assert.AreEqual(unaffected, File.ReadAllText(unaffectedPath));
            CollectionAssert.AreEqual(new[] { targetPath + ".bak" }, Directory.GetFiles(path, "*.bak", SearchOption.AllDirectories));
            Assert.AreEqual("earlier backup", File.ReadAllText(targetPath + ".bak"));
            Assert.AreEqual(StorageFormat.CurrentVersion, JObject.Parse(File.ReadAllText(manifestPath))["version"]!.Value<int>());

            // Replaying after the documents were written must leave them alone.
            File.AppendAllText(targetPath, " ");
            var migratedText = File.ReadAllText(targetPath);
            File.WriteAllText(manifestPath, """{"version":8}""");
            StorageMigrationRunner.EnsureCurrent(path);
            Assert.AreEqual(migratedText, File.ReadAllText(targetPath));
        });
    }

    private static void WithTemporaryDirectory(Action<string> action)
    {
        var root = Path.Combine(Path.GetTempPath(), "palcalc-persistence-" + Guid.NewGuid().ToString("N"));
        var path = Path.Combine(root, "data");
        Directory.CreateDirectory(path);
        try
        {
            action(path);
        }
        finally
        {
            if (Directory.Exists(root))
                Directory.Delete(root, recursive: true);
        }
    }
}
}

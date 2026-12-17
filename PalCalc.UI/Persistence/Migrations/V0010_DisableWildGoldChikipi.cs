using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.IO;
using System.Linq;

namespace PalCalc.UI.Persistence.Migrations
{
    internal sealed class V0010_DisableWildGoldChikipi : StorageMigration
    {
        public V0010_DisableWildGoldChikipi() : base(9, 10) { }

        public override void Apply(StorageMigrationContext context)
        {
            var path = Path.Combine(context.DataPath, "settings.json");
            if (!File.Exists(path))
                return;

            var settings = JObject.Parse(File.ReadAllText(path));
            var solverSettings = settings["SolverSettings"] as JObject
                ?? throw new JsonSerializationException("Application settings have no SolverSettings object.");
            var banned = solverSettings["BannedWildPalInternalNames"] as JArray
                ?? throw new JsonSerializationException("Application settings have no BannedWildPalInternalNames array.");

            // this is the V10 default change; saved results keep the settings they were calculated with
            if (banned.Any(value => value.Type == JTokenType.String && value.Value<string>() == "ChickenPal_Gold"))
                return;

            banned.Add("ChickenPal_Gold");
            StorageFile.WriteAtomic(path, settings.ToString(Formatting.None));
        }
    }
}

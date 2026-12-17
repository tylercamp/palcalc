using PalCalc.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Windows.ApplicationModel.DataTransfer;

namespace PalCalc.UI.Model
{
    internal static class SkillElementIcon
    {
        private static Dictionary<string, ImageSource> images;
        public static Dictionary<string, ImageSource> Images
        {
            get
            {
                if (images == null)
                {
                    var result = new Dictionary<string, ImageSource>();

                    var elementNames = PalDB.LoadEmbedded().Elements.Select(el => el.InternalName).ToList();
                    // Palworld has a "None" element icon, but this isn't listed in the Palworld data files as an actual element
                    elementNames.Add("None");

                    foreach (var elem in elementNames)
                    {
                        var source = new BitmapImage();
                        source.BeginInit();
                        source.StreamSource = ResourceLookup.Get($"SkillElements/{elem}.png");
                        source.EndInit();

                        result.Add(elem, source);
                    }

                    images = result;
                }

                return images;
            }
        }

        private static ImageSource defaultImage;
        public static ImageSource DefaultImage => defaultImage ??= Images["None"];
    }
}

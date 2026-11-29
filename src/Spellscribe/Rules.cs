using System;
using System.Security.Cryptography;
using System.Text;

namespace Spellscribe
{
    internal static class Rules
    {
        internal const int MaxBaseSlotsPerTier = 2;
        // Native blueprints from the installed Bard and Wizard progressions.
        internal const string Bard = "772c83a25e2268e448e841dcd548235f";
        internal const string WizardBook = "5a38c9ac8607890409fcb8f6342da6f4";
        internal const string WizardCantrips = "44d19b62d00179e4bad7afae7684f2e2";
        internal const string BardCantrips = "4f422e8490ec7d94592a8069cce47f98";
        internal const string ScrollFeat = "a8a385bf53ee3454593ce9054375a2ec";
        internal const string GrimoireTraining = "852a5e27a83445769d9928371537e700"; // LivingGrimoireSpellbookFeature icon

        internal static readonly string[] RemovedFeatures = {
            BardCantrips,
            "b92bfc201c6a79e49afd0b5cfbfc269f", // Bardic Performance resource
            "acb4df34b25ca9043a6aba1a4c92bc69", // Inspire Courage
            "6d3fcfab6d935754c918eb0e004b5ef7", // Inspire Competence
            "ddaec3a5845bc7d4191792529b687d65", // Fascinate
            "36931765983e96d4bb07ce7844cd897e", // Move-action performance
            "1d48ab2bded57a74dad8af3da07d313a", // Dirge of Doom
            "9ae0f32c72f8df84dab023d1b34641dc", // Inspire Greatness
            "546698146e02d1e4ea00581a3ea7fe58", // Soothing Performance
            "fd4ec50bc895a614194df6b9232004b9", // Swift-action performance
            "cfd8940869a304f4aa9077415f93febe", // Frightening Tune
            "199d6fa0de149d044a8ab622a542cc79", // Inspire Heroics
            "a6e13797b0a20d2458a086a8a511fd8c"  // Deadly Performance
        };

        internal static string Id(string key)
        {
            using (var hash = SHA256.Create())
                return BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes("WotrClassMod.Spellscribe.v1/" + key)), 0, 16)
                    .Replace("-", "").ToLowerInvariant();
        }
    }
}

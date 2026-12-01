using System;
using System.Security.Cryptography;
using System.Text;

namespace ElementalAvatar
{
    internal static class Rules
    {
        internal const string Kineticist = "42a455d9ec1ad924d889272429eb8391";
        internal const string FocusSelection = "1f3a15a3ae8a5524ab8b97f469bf4e3d";
        internal const string OverflowProgression = "86beb0391653faf43aec60d5ec05b538";
        internal const string OverflowBonus = "2496916d8465dbb4b9ddeafdf28c67d8";
        internal static readonly int[] Levels = { 6, 12, 20 };
        internal static readonly string[] Elements = { "Fire", "Water", "Earth", "Air", "Wood", "Void", "Aether" };
        internal static readonly string[] Tiers = { "Medium", "Greater", "Elder" };
        // The class selection and native overflow progression have no icon.
        internal static readonly string[] TrainingIcons = {
            "6d437be73b459594ab103acdcae5b9e2", "459e6d5aab080a14499e13b407eb3b85", "376db0590f3ca4945a8b6dc16ed14975"
        };
        internal static readonly string[] ExpandedIcons = {
            "5b77d7cc65b8ab74688e74a37fc2f553", "237427308e48c3341b3d532b9d3a001f", "810992c76efdde84db707a0444cf9a1c"
        };
        internal const string DismissIcon = "bd09b025ee2a82f46afab922c4decca9";
        // The original level-one progression, not a secondary focus or one of its blast features.
        internal static readonly string[] FocusIds = {
            "3d8d3d6678b901444a07984294a1bc24", "7ab8947ce2e19c44a9edcf5fd1466686",
            "c6816ad80a3df9c4ea7d3b012b06bacd", "2bd0d44953a536f489082534c48f8e31",
            "738e456aa18543a88027e4e8459d3b87", "8993ff38adce4d758e9f48cc010b930f",
            "6aa8a023fc1d4dadb6c27cc01b7bf48d"
        };
        // Elemental Body II, III and IV supply physical stats and natural weapons.
        internal static readonly string[,] BodyBuffs = {
            { "103a680886ba18742a40b840c3b237f6", "56b844a14fcce03429e3e8a2a26cf595", "6be582eb1f6df4f41875c16d919e3b12" },
            { "7c547fe47c399fe429e574f86d2b7618", "e24ea1f5005649846b798318b5238e34", "f0abf98bb3bce4f4e877a8e8c2eccf41" },
            { "3ad9580c0043da6408712483f5d9bfa5", "5d2f3863ead92824ab47b11ef949c611", "3c7c12df25d21b344b7cbe12a60038d8" },
            { "3af4d4bc55fa0ae4e851708d7395f1dd", "db00581a03e6947419648dfba6aa03b2", "ba06b8cff52da9e4d8432144ed6a6d19" }
        };
        // Native medium, large and elder (Huge) unit views. Expanded forms use medium stand-ins.
        internal static readonly string[,] Bodies = {
            { "37b3eb7ca48264247b3247c732007aef", "25f8ba0f46a1df74b88746872aace0ee", "d6b7b92ea00785f45b8e5a4bf8e87fa2" },
            { "9922c4c5d1ec4cf409cf3b4742c90b51", "f647c00b160966849bc5c282c8244a6f", "af612f1254e352641996915bc45d81b9" },
            { "11d8e4b048acc0e4c8e42e76b8ab869d", "6345d091fc79e0840b14b908a4e65d4d", "672433d2f2e99764db2eadc6f595a2ba" },
            { "f739047597b7a2849b14def122e1ee0d", "f968ae3c61d18c64e940c7b3ce09cca7", "ddca501b2cc606741a513483d9c928dc" }
        };
        internal static readonly string[] Substitutes = {
            "b02f074f82b26df4ba67d5cb369afdd1", "13e32ff7f7a54b6b95cb36366bf5dc00", "1a49af555f68c0247bed7f3ecac830e7"
        };
        internal static int Donor(int element) => element < 4 ? element : element == 4 ? 2 : 3;
        internal static string Model(int element, int tier) => element < 4 ? Bodies[element,tier] : Substitutes[element-4];
        internal static int Tier(int level) => level >= Levels[2] ? 2 : level >= Levels[1] ? 1 : level >= Levels[0] ? 0 : -1;
        internal static string Id(string key)
        {
            using (var hash = SHA256.Create())
                return BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes("ElementalAvatar/v1/" + key)), 0, 16).Replace("-", "").ToLowerInvariant();
        }
    }
}

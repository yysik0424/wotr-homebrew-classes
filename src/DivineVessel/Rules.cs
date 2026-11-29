using System;
using System.Security.Cryptography;
using System.Text;

namespace DivineVessel
{
    internal static class Rules
    {
        // Cleric progression and the four cleric abilities sharing ChannelEnergyResource in the game archive.
        internal const string Cleric = "67819271767a9dd4fbfd4ae700befea0";
        internal const string ChannelPool = "5e2bba3e07c37be42909a12945c27de7";
        internal const string HealLiving = "f5fc9a1a2a3c1a946a31b320d1dd31b2";
        internal const string HealUndead = "9be3aa47a13d5654cbcb8dbd40c325f2";
        internal const string HarmLiving = "89df18039ef22174b81052e2e419c728";
        internal const string HarmUndead = "279447a6bf2d3544d93a0a39c3b8e91d";
        internal const string Orisons = "e62f392949c24eb4b8fb2bc9db4345e3";
        internal const string FullCaster = "9fc9813f569e2e5448ddc435abf774b3";
        internal const int ChannelRadiusFeet = 30;
        internal static int LevelToTier(int level) => Math.Min(9, (Math.Max(0, level) + 1) / 2);
        internal static string Id(string key)
        {
            using (var hash = SHA256.Create())
                return BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes("WotrClassMod.DivineVessel.v1/" + key)), 0, 16)
                    .Replace("-", "").ToLowerInvariant();
        }
    }
}

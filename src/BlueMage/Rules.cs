using System;
using System.Security.Cryptography;
using System.Text;

namespace BlueMage
{
    internal static class Rules
    {
        internal const string Druid = "610d836f3a3a9ed42a4349b62f002e96";
        internal const string DruidBook = "fc78193f68150454483a7eea8b605b71";
        internal const int Slots = 2;
        internal static int MaxTier(int level) => Math.Max(0, Math.Min(9, (level + 1) / 2));
        internal static string Id(string key)
        {
            using (var hash = SHA256.Create())
                return BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes("WotrClassMod.BlueMage.v1/" + key)), 0, 16).Replace("-", "").ToLowerInvariant();
        }
    }
}

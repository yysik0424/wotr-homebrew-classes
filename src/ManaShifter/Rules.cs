using System;
using System.Security.Cryptography;
using System.Text;

namespace ManaShifter
{
    internal static class Rules
    {
        internal const string Shifter = "a406d6ebea5c46bba3160246be03e96f";
        internal const string Aspect = "121829d239124685b430f5263031bf83";
        internal const string Major = "6e843ca5ae8e41aea17458fb4c16a15d";
        // Classes/Shifter/ShifterFuryFeature.jbp, granted by the native level 6 progression.
        internal const string Fury = "7af3fd83da684a7083d20a751c25b5f4";
        internal const string Two = "b42b4a58facf4d88b0d341f343bd2e42";
        internal const string Three = "29b6f12ebb17485fa783f6e284bab6b3";
        internal const string Final = "5a155f5c3f834a319feab52dc66ee185";
        internal const string Track = "1fd8085a71c94a2a94266cbeba71a562";
        internal const string Woodland = "0217aaa0c3f74dc39643c3e841636625";
        internal const string CriticalClaws = "76b8314a83ff4825a145ac8f7b59d6e4";
        internal const string PenetratingClaws = "28991899db1948d9bdd5f958b4add2d8";
        // The native level-13 wrapper withdraws this fact at level 17.
        internal const string RetainedClaws = "22e1ef0d336f42d0bc3132af882b8bd6";
        internal const int MajorFormLevel = 10;
        internal static readonly int[] FormLevels = { 1, 5, 10, 15, 20 };
        internal static readonly int[] MutationLevels = { 1, 6, 11, 16 };

        internal static string Id(string key)
        {
            using (var hash = SHA256.Create())
                return BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes("WotrClassMod.ManaShifter.v1/" + key)), 0, 16)
                    .Replace("-", "").ToLowerInvariant();
        }
    }
}

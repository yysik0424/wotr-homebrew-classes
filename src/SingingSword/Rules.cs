using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace SingingSword
{
    public enum Dance { Offensive, Defensive, Whirlwind, Flow, Counter, Breaker }
    public enum Movement { Prelude, Recitative, Aria, Finale }

    internal static class Rules
    {
        internal const string Skald = "6afa347d804838b48bda16acb0573dc0";
        internal const int Duration = 10;
        internal const int LinkLevel = 10, LinkDuration = 2;
        internal static readonly int[] TrainingLevels = { 3, 11, 19 };
        internal static readonly string[] Icons = {
            "fa9bfb9fd997faf49a108c4b17a00504", "45d94c6db453cfc4a9b99b72d6afe6f6",
            "6fd05c4ecfebd6f4d873325de442fc17", "1a3b471ecea51f7439a946b23577fd70",
            "5f22daa9460c5844992bf751e1e8eb78", "7ab6f70c996fe9b4597b8332f0a3af5f" };
        // References from SkaldProgression in the installed game. Keep personal DR and casting.
        internal static readonly string[] Removed = {
            "1a639eadc2c3ed546bc4bb236864cd0c", "334cb75aa673d1d4bb279761c2ef5cf1",
            "45cfdf2474fe89f49892a72540614ce0", "12a03dce517a43e45b7203c8f8d4e110",
            "9fc5d126524dbc84a90b1856707e2d87", "f24dc98de96671d4288cba09584e249b",
            "0c12540bf7e45f04faa84730136cb726", "2476514e31791394fa140f1a07941c96",
            "ae4d45a39a91dee4fb4200d7a677d9a7" };
        internal static string Id(string key)
        {
            using (var hash = SHA256.Create())
                return BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes("SingingSword/v1/" + key)), 0, 16).Replace("-", "").ToLowerInvariant();
        }
        internal static Movement Next(Movement previous, bool active) =>
            !active || previous == Movement.Finale ? Movement.Prelude : previous + 1;
    }
}

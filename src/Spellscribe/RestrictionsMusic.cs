using System.Collections.Generic;
using HarmonyLib;
using Kingmaker.Blueprints;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.ActivatableAbilities;
using WotrClassMod.Common;

namespace Spellscribe
{
    internal static class RestrictionsMusic
    {
        // One-shot songs and the two playable forms of the Cursed Bard's Lyre do not all belong to
        // a performance group or consume performance rounds. Identities are from the installed blueprints.
        static readonly string[] songIds = {
            "d53a0d9f9b8045eeb43e50908311bf99", // Francest's Charming Voice
            "cdfc9de700354e62a42208748472102f", // Francest's Mighty Call
            "1e9d632ff09f4b3387467ceb827a6c01", // Song of Courageous Defender, choose companion
            "6cc1c799e163429dbf22f8ee97c6e377", // Vindictive Soliloquy
            "c6c516e59ca34f34aefb82a850287b97", // Archon's Trumpet, performed by the caster
            "877297946a6b70744a188eb15dd2daab", // Lullaby
            "d38aaf487e29c3d43a3bffa4a4a55f8f", // Song of Discord
            "2daf19a1e59545fba89b3d2a822c20b4", // Greater Song of Discord
            "de8a737580c4cb94f9b21c290d4af17d", // Holy Hymn
            "cab32c685bfb3fc4ebe042867af825d6", // Profane Hymn
            "f1a0dd9c0b6f9654fb025875dc4b905d", // Ode to Miraculous Magic
            "f7b476555f96afe4b9ba6e7d56d3272a"  // Songs of Steel
        };
        static HashSet<BlueprintAbility> songs;
        static BlueprintAbilityResource bardRounds;
        static BlueprintAbilityResource skaldRounds;

        internal static void Build()
        {
            var index = new HashSet<BlueprintAbility>();
            foreach (var id in songIds) index.Add(BlueprintUtil.Get<BlueprintAbility>(id));
            bardRounds = BlueprintUtil.Get<BlueprintAbilityResource>("e190ba276831b5c4fa28737e5e49e6a6");
            skaldRounds = BlueprintUtil.Get<BlueprintAbilityResource>("4a2302c4ec2cfb042bba67d825babfec");
            songs = index;
        }

        static bool PerformanceRounds(BlueprintAbilityResource resource)
            => resource != null && (resource == bardRounds || resource == skaldRounds);

        internal static bool IsMusic(BlueprintAbility ability)
        {
            if (ability == null || songs == null) return false;
            if (songs.Contains(ability) || (ability.Parent != null && songs.Contains(ability.Parent))) return true;
            return PerformanceRounds(ability.GetComponent<AbilityResourceLogic>()?.RequiredResource)
                || (ability.Parent != null && PerformanceRounds(ability.Parent.GetComponent<AbilityResourceLogic>()?.RequiredResource));
        }

        internal static bool IsPerformance(BlueprintActivatableAbility toggle)
        {
            return toggle != null && (toggle.Group == ActivatableAbilityGroup.BardicPerformance
                || toggle.Group == ActivatableAbilityGroup.AzataMythicPerformance
                || PerformanceRounds(toggle.GetComponent<ActivatableAbilityResourceLogic>()?.RequiredResource));
        }
    }

    // The engine tests this for activation and for maintaining a performance on subsequent rounds.
    [HarmonyPatch(typeof(ActivatableAbility), "get_IsAvailableByRestrictions")]
    internal static class RestrictedPerformance
    {
        static void Postfix(ActivatableAbility __instance, ref bool __result)
        {
            if (__result && RestrictionsMusic.IsPerformance(__instance.Blueprint) && Restrictions.IsScribe(__instance.Owner))
                __result = false;
        }
    }
}

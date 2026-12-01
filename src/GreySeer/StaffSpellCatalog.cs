using System.Collections.Generic;
using Kingmaker.UnitLogic.Abilities.Blueprints;

namespace GreySeer
{
    internal static class StaffSpellCatalog
    {
        // Reviewed root spells from staff-spells.ko.md. Resolve optional mods only through
        // actual prepared entries, so the catalog never creates a dependency on those mods.
        internal static readonly HashSet<string> Roots = new HashSet<string> {
            "0c852a2405dd9f14a8bbcfaf245ff823", // AcidSplash
            "55f14bc84d7c85446b07a1b5dd6b2b4c", // Daze
            "652739779aa05504a9ad5db1db6d02ae", // DisruptUndead
            "f0f8e5b9808f44e4eadd22b138131d52", // Flare
            "16e23c7a8ae53cc42a93066d19766404", // Jolt
            "9af2ab69df6538f4793b2f9c3cc85603", // RayOfFrost
            "5bf3315ce1ed4d94e8805706820ef64d", // TouchOfFatigueCast
            "bd81a3931aa285a4f9844585b5d97e51", // CauseFear
            "95810d2829895724f950c8c4086056e7", // CorrosiveTouchCast
            "8e7cfa5f213a90549aadd18f8f6f4664", // EarPiercingScream
            "450af0402422b0b4980d9c2175869612", // RayOfEnfeeblement
            "fa3078b9976a5b24caf92e20ee9c0f54", // RayOfSickening
            "ab395d2335d3f384e99dddee8562978f", // ShockingGraspCast
            "9f10909f0be1f5141bf1c102041f93d9", // Snowball
            "ad10bfec6d7ae8b47870e3a545cc8900", // TouchOfGracelessnessCast
            "8bc127ed66044685957e54f19d8dbdb7", // MortalTerror
            "9a46dfd390f943647ab4395fc997936d", // AcidArrow
            "46fd02ad56c35224c9c91c88cd457791", // Blindness
            "b7731c2b4fa1c9844a092329177be4c3", // Boneshaker
            "0b101dd5618591e478f825f0eef155b4", // CommandUndead
            "b6010dda6333bcf4093ce20f0063cd41", // FrigidTouchCast
            "fd4d9fd7f87575d47aafe2a64a6e2d8d", // HideousLaughter
            "cdb106d53c65bbc4086183d54c3b97c7", // ScorchingRay
            "0a2f7c6aa81bc6548ac7780d8b70bcbc", // BatteringBlast
            "fc58ddcff6ab1394eb6c18e9126bb990", // ForcePunchCast
            "c7104f7526c4c524f91474614054547e", // HoldPerson
            "8eead52509987034ea9025d60cc05985", // RayOfExhaustion
            "8a28a811ca5d20d49a863e832c31cce1", // VampiricTouchCast
            "448aa456600749d18c14ad979cc88a67", // ExcruciatingDeformation
            "989ab5c44240907489aba0a8568d0603", // BestowCurse
            "48e2744846ed04b4580be1a3343a5d3d", // Contagion
            "dd2918e4a77c50044acba1ac93494c36", // OverwhelmingGrief
            "f2f1efac32ea2884e84ecaf14657298b", // Boneshatter
            "f34fb78eaaec141469079af124bcfa0f", // Enervation
            "6717dbaef00c0eb4897a1c908a75dfe5", // PhantasmalKiller
            "84ccca10da2a4484c89a837fbea2a829", // TouchOfSlimeCast
            "c0c2ef5955cb415ca482597f1bfc4eca", // CurseOfMagicNegation
            "3105d6e9febdc3f41a08d2b7dda1fe74", // BalefulPolymorph
            "3fce8e988a51a2a4ea366324d6153001", // ConstrictingCoils
            "95f7cdcec94e293489a85afdf5af1fd7", // Dismissal
            "d7cbd2004ce66a042aeab2e95a3c5c61", // DominatePerson
            "444eed6e26f773a40ab6e4d160c67faa", // Feeblemind
            "41e8a952da7a5c247b3ec1c2dbb73018", // HoldMonster
            "65e8d23aef5e7784dbeb27b1fca40931", // IcyPrison
            "1cde0691195feae45bab5b83ea3f221e", // WrackingRay
            "f8cea58227f59c64399044a82c9735c4", // ChainsOfLight
            "4aa7942c3e62a164387a73184bca3fc1", // Disintegrate
            "6303b404df12b0f4793fa0763b21dd2c", // ElementalAssessor
            "3167d30dd3c622c46b0c0cb242061642", // Eyebite
            "700cfcbd0cb2975419bcab7dbb8c6210", // HellfireRay
            "474ed0aa656cc38499cc9a073d113716", // UmbralStrike
            "6f1dcf6cfa92d1948a740195707c0dbe", // FingerOfDeath
            "2b044152b3620c841badb090e01ed9de", // Insanity
            "5c8cde7f0dcec4e49bfa2632dfe2ecc0", // KiShout
            "df7d13c967bce6a40bec3ba7c9f0e64c", // ResonatingWord
            "c3d2294a6740bc147870fff652f3ced5", // DeathClutch
            "740d943e42b60f64a8de74926ba6ddf7", // EuphoricTranquilityCast
            "17696c144a0194c478cbe402b496cb23", // PolarRay
            "0e67fa8f011662c43934d486acc50253", // PredictionOfFailure
            "6101d0f0720927e4ca413de7b3c4b7e5", // BestowCurseGreater
            "3c17035ec4717674cae2e841a190e757", // DominateMonster
            "37302f72b06ced1408bf5bb965766d46", // EnergyDrain
            // Optional mod spellbook registrations verified against the installed DLLs.
            "fcca4552884601a0162020fcb617d4b5", // DarkCodex.ChillTouch
            "3f184aa1610d498dbdaf41eec77b1319", // CharacterOptionsPlus.ChillTouch
            "6177af1ba0964f58a0a0c02778e95483", // TouchOfBlindness
            "4445e61d3dff49859eb537169a0e85bc", // BurningDisarm
            "7db77ae03a76426f970f2488149fa267", // WebBolt
            "a3a7e60e786646c499b8ad685e625c06", // ShadowTrap
            "8e4e94698fa142a98cfc44ad05ff8c91", // StrickenHeart
            "db341ece10c9495bae3d1ad5a7167f63", // DazeMonster
            "a33f2bff0db5471fb2ae3d78d35ecbc3", // CharacterOptionsPlus.MortalTerror
            "da49f07e431b47abaad41ef28df487f7", // SandsOfTime
            "e28f4633c0a2425d8895adf20cb22f8f", // GloomblindBolts
            "bad01be5ec684dc39019269c6eff4d6f", // HollowBlades
            "56557368ccbb415fa57b11612affabb9", // TrialOfFireAndAcid
            "e023af1af9c147549a8e7bd246967861", // ExpandedContent.InflictPain
            "8abcdb612ab449e49c4f5b244f92edde", // TabletopTweaks.InflictPain
            "724e11ad1e2d4ee8899feccde86b2d24", // AccursedGlare
            "2bba038472a64f67b235674c7e27d90c", // RigorMortis
            "7af385dea75849848ab914b484b509f3", // FleshwormInfestation
            "fd75c3049a1341e18d76ebee9de92831", // MydriaticSpontaneity
            "3bd430ba3d594fdda99751c34fda9c01", // Moonstruck
            "a8be30ddf37042d5b56ffaa8eae976d6", // SteamRayFusillade
        };

        internal static bool Contains(BlueprintAbility spell) =>
            spell != null && Roots.Contains(spell.AssetGuid.ToString());
    }
}

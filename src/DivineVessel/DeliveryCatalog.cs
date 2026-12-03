using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Mechanics.Actions;
using Kingmaker.Blueprints;
using Kingmaker.UnitLogic.Abilities.Blueprints;

namespace DivineVessel
{
    // Native cleric offerings and domain spell variants. Target flags alone also mark spells such
    // as Freedom of Movement and Break Enchantment as harmful to enemies.
    internal static class DeliveryCatalog
    {
        static readonly Dictionary<BlueprintGuid, DeliveryRoute> Routes = new Dictionary<BlueprintGuid, DeliveryRoute> {
            { BlueprintGuid.Parse("03a9630394d10164a9410882d31572f0"), DeliveryRoute.Allies }, // Aid
            { BlueprintGuid.Parse("56923211d2ac95e43b8ac5031bab74d8"), DeliveryRoute.Allies }, // AnimalGrowth
            { BlueprintGuid.Parse("cf689244b2c7e904eb85f26fd6e81552"), DeliveryRoute.Allies }, // AnimalShapes
            { BlueprintGuid.Parse("5b77d7cc65b8ab74688e74a37fc2f553"), DeliveryRoute.Allies }, // Barkskin
            { BlueprintGuid.Parse("f6bcea6db14f0814d99b54856e918b92"), DeliveryRoute.Allies }, // BearsEnduranceMass
            { BlueprintGuid.Parse("9b93040dad242eb43ac7de6bb6547030"), DeliveryRoute.Allies }, // BeastShapeIII
            { BlueprintGuid.Parse("b140c323981ba0a45a3bee5a1a57f493"), DeliveryRoute.Allies }, // BeastShapeIVShamblingMound
            { BlueprintGuid.Parse("199d585bff173c74b86387856919242c"), DeliveryRoute.Allies }, // BestowGraceOfTheChampionCast
            { BlueprintGuid.Parse("90e59f4a4ada87243b7b3535a06d0638"), DeliveryRoute.Allies }, // Bless
            { BlueprintGuid.Parse("de954d4cbf995864ba8662e67a473f93"), DeliveryRoute.Allies }, // BlessWeaponCast
            { BlueprintGuid.Parse("7792da00c85b9e042a0fdfc2b66ec9a8"), DeliveryRoute.Restoration }, // BreakEnchantment
            { BlueprintGuid.Parse("d5847cad0b0e54c4d82d6c59a3cda6b0"), DeliveryRoute.Restoration }, // BreathOfLifeCast
            { BlueprintGuid.Parse("a5c56f0f699daec44b7aedd8b273b08a"), DeliveryRoute.Allies }, // BrilliantInspiration
            { BlueprintGuid.Parse("4c3d08935262b6544ae97599b3a9556d"), DeliveryRoute.Allies }, // BullsStrength
            { BlueprintGuid.Parse("6a234c6dcde7ae94e94e9c36fd1163a7"), DeliveryRoute.Allies }, // BullsStrengthMass
            { BlueprintGuid.Parse("1bc83efec9f8c4b42a46162d72cbf494"), DeliveryRoute.Allies }, // BurstOfGlory
            { BlueprintGuid.Parse("1f6c94d56f178b84ead4c02f1b1e1c48"), DeliveryRoute.Allies }, // CatsGraceMass
            { BlueprintGuid.Parse("f333185ae986b2a45823cce86535a122"), DeliveryRoute.Allies }, // CircleOfClarity
            { BlueprintGuid.Parse("d47d7434afbc21c4086145718b13f875"), DeliveryRoute.NativePoint }, // CircleOfClarityPoint
            { BlueprintGuid.Parse("0e9d985bef4ee394f99b3c5fa0d4b6d2"), DeliveryRoute.Allies }, // CircleOfClarityTarget
            { BlueprintGuid.Parse("9155dbc8268da1c49a7fc4834fa1a4b1"), DeliveryRoute.Allies }, // CloakOfChaos
            { BlueprintGuid.Parse("7f71a70d822af94458dc1a235507e972"), DeliveryRoute.Allies }, // CloakofDreams
            { BlueprintGuid.Parse("3361c5df793b4c8448756146a88026ad"), DeliveryRoute.Restoration }, // CureSeriousWoundsCast
            { BlueprintGuid.Parse("0413915f355a38146bc6ad40cdf27b3f"), DeliveryRoute.Allies }, // DeathWard
            { BlueprintGuid.Parse("e9cc9378fd6841f48ad59384e79e9953"), DeliveryRoute.Allies }, // DeathWardCast
            { BlueprintGuid.Parse("04e820e1ce3a66f47a50ad5074d3ae40"), DeliveryRoute.Allies }, // DelayPoisonCommunal
            { BlueprintGuid.Parse("9d5d2d3ffdd73c648af3eb3e585b1113"), DeliveryRoute.Allies }, // DivineFavor
            { BlueprintGuid.Parse("ef16771cb05d1344989519e87f25b3c5"), DeliveryRoute.Allies }, // DivinePower
            { BlueprintGuid.Parse("2caa607eadda4ab44934c5c9875e01bc"), DeliveryRoute.Allies }, // EaglesSplendorMass
            { BlueprintGuid.Parse("e1291272c8f48c14ab212a599ad17aac"), DeliveryRoute.Allies }, // EffortlessArmor
            { BlueprintGuid.Parse("cd4b858611f11ec44861f02505f9261d"), DeliveryRoute.Allies }, // ElementalBodyIIIAir
            { BlueprintGuid.Parse("ee63301f83c76694692d4704d8a05bdc"), DeliveryRoute.Allies }, // ElementalBodyIVAir
            { BlueprintGuid.Parse("376db0590f3ca4945a8b6dc16ed14975"), DeliveryRoute.Allies }, // ElementalBodyIVBase
            { BlueprintGuid.Parse("facdc8851a0b3f44a8bed50f0199b83c"), DeliveryRoute.Allies }, // ElementalBodyIVEarth
            { BlueprintGuid.Parse("c281eeecc554b72449fef43924e522ce"), DeliveryRoute.Allies }, // ElementalBodyIVFire
            { BlueprintGuid.Parse("96d2ab91f2d2329459a8dab496c5bede"), DeliveryRoute.Allies }, // ElementalBodyIVWater
            { BlueprintGuid.Parse("c60969e7f264e6d4b84a1499fdcf9039"), DeliveryRoute.Allies }, // EnlargePerson
            { BlueprintGuid.Parse("66dc49bf154863148bd217287079245e"), DeliveryRoute.Allies }, // EnlargePersonMass
            { BlueprintGuid.Parse("d219494150ac1f24f9ce14a3d4f66d26"), DeliveryRoute.Allies }, // FeatherStepMass
            { BlueprintGuid.Parse("08ccad78cac525040919d51963f9ac39"), DeliveryRoute.Allies }, // FieryBody
            { BlueprintGuid.Parse("ae4d3ad6a8fda1542acf2e9bbc13d113"), DeliveryRoute.Allies }, // FoxsCunning
            { BlueprintGuid.Parse("2b24159ad9907a8499c2313ba9c0f615"), DeliveryRoute.Allies }, // FoxsCunningMass
            { BlueprintGuid.Parse("0087fc2d64b6095478bc7b8d7d512caf"), DeliveryRoute.Allies }, // FreedomOfMovementCast
            { BlueprintGuid.Parse("e788b02f8d21014488067bdd3ba7b325"), DeliveryRoute.Allies }, // FrightfulAspect
            { BlueprintGuid.Parse("464a7193519429f48b4d190acb753cf0"), DeliveryRoute.Allies }, // Grace
            { BlueprintGuid.Parse("5da172c4c89f9eb4cbb614f3a67357d3"), DeliveryRoute.Restoration }, // HealCast
            { BlueprintGuid.Parse("867524328b54f25488d371214eea0d90"), DeliveryRoute.Restoration }, // HealMass
            { BlueprintGuid.Parse("5ab0d42fb68c9e34abae4921822b9d63"), DeliveryRoute.Allies }, // Heroism
            { BlueprintGuid.Parse("e15e5e7045fda2244b98c8f010adfe31"), DeliveryRoute.Allies }, // HeroismGreater
            { BlueprintGuid.Parse("808ab74c12df8784ab4eeaf6a107dbea"), DeliveryRoute.Allies }, // HolyAura
            { BlueprintGuid.Parse("bea9deffd3ab6734c9534153ddc70bde"), DeliveryRoute.Allies }, // HolySword
            { BlueprintGuid.Parse("788d72e7713cf90418ee1f38449416dc"), DeliveryRoute.Restoration }, // InspiringRecovery
            { BlueprintGuid.Parse("89940cde01689fb46946b2f8cd7b66b7"), DeliveryRoute.Allies }, // Invisibility
            { BlueprintGuid.Parse("98310a099009bbd4dbdf66bcef58b4cd"), DeliveryRoute.Allies }, // InvisibilityMass
            { BlueprintGuid.Parse("198fcc43490993f49899ed086fe723c1"), DeliveryRoute.Allies }, // IronBody
            { BlueprintGuid.Parse("779179912e6c6fe458fa4cfb90d96e10"), DeliveryRoute.Allies }, // LeadBlades
            { BlueprintGuid.Parse("da1b292d91ba37948893cdbe9ea89e28"), DeliveryRoute.Allies }, // LegendaryProportions
            { BlueprintGuid.Parse("265582bc494c4b12b5860b508a2f89a2"), DeliveryRoute.Allies }, // LifeBubble
            { BlueprintGuid.Parse("14c90900b690cac429b229efdf416127"), DeliveryRoute.Allies }, // Longstrider
            { BlueprintGuid.Parse("403cf599412299a4f9d5d925c7b9fb33"), DeliveryRoute.Allies }, // MagicFang
            { BlueprintGuid.Parse("f1100650705a69c4384d3edd88ba0f52"), DeliveryRoute.Allies }, // MagicFangGreater
            { BlueprintGuid.Parse("d7fdd79f0f6b6a2418298e936bb68e40"), DeliveryRoute.Allies }, // MagicWeapon
            { BlueprintGuid.Parse("0f92caa35619f234298d95a4b6dda90d"), DeliveryRoute.Allies }, // MagicWeaponGreater
            { BlueprintGuid.Parse("a3fe23711486ee9489af1dadd6906149"), DeliveryRoute.Allies }, // MagicWeaponGreaterPrimary
            { BlueprintGuid.Parse("89c13df989e5e624692134d55195121a"), DeliveryRoute.Allies }, // MagicWeaponGreaterSecondary
            { BlueprintGuid.Parse("e805c0e867b583b4f8c24b2b045b5be3"), DeliveryRoute.Allies }, // MagicWeaponPrimary
            { BlueprintGuid.Parse("1db3c324e531992469a0d2a1f1063fa6"), DeliveryRoute.Allies }, // MagicWeaponSecondary
            { BlueprintGuid.Parse("2d4263d80f5136b4296d6eb43a221d7d"), DeliveryRoute.Allies }, // MagicalVestment
            { BlueprintGuid.Parse("956309af83352714aa7ee89fb4ecf201"), DeliveryRoute.Allies }, // MagicalVestmentArmor
            { BlueprintGuid.Parse("adcda176d1756eb45bd5ec9592073b09"), DeliveryRoute.Allies }, // MagicalVestmentShield
            { BlueprintGuid.Parse("df2a0ba6b6dcecf429cbb80a56fee5cf"), DeliveryRoute.Allies }, // MindBlank
            { BlueprintGuid.Parse("87a29febd010993419f2a4a9bee11cfc"), DeliveryRoute.Allies }, // MindBlankCommunal
            { BlueprintGuid.Parse("e7240516af4241b42b2cd819929ea9da"), DeliveryRoute.Restoration }, // NeutralizePoison
            { BlueprintGuid.Parse("3d77ee3fc4913c44b9df7c5bbcdc4906"), DeliveryRoute.Allies }, // ProtectionFromAcid
            { BlueprintGuid.Parse("de4e28c053d936d45b6c9e361f90acc2"), DeliveryRoute.Allies }, // ProtectionFromAcidCommunal
            { BlueprintGuid.Parse("433b1faf4d02cc34abb0ade5ceda47c4"), DeliveryRoute.Allies }, // ProtectionFromAlignment
            { BlueprintGuid.Parse("2cadf6c6350e4684baa109d067277a45"), DeliveryRoute.Allies }, // ProtectionFromAlignmentCommunal
            { BlueprintGuid.Parse("c28de1f98a3f432448e52e5d47c73208"), DeliveryRoute.Allies }, // ProtectionFromArrows
            { BlueprintGuid.Parse("96c9d98b6a9a7c249b6c4572e4977157"), DeliveryRoute.Allies }, // ProtectionFromArrowsCommunal
            { BlueprintGuid.Parse("1eaf1020e82028d4db55e6e464269e00"), DeliveryRoute.Allies }, // ProtectionFromChaos
            { BlueprintGuid.Parse("0ec75ec95d9e39d47a23610123ba1bad"), DeliveryRoute.Allies }, // ProtectionFromChaosCommunal
            { BlueprintGuid.Parse("021d39c8e0eec384ba69140f4875e166"), DeliveryRoute.Allies }, // ProtectionFromCold
            { BlueprintGuid.Parse("3bd50e8acc303d244a1cec9df04ad050"), DeliveryRoute.Allies }, // ProtectionFromColdCommunal
            { BlueprintGuid.Parse("e24ce0c3e8eaaaf498d3656b534093df"), DeliveryRoute.Allies }, // ProtectionFromElectricity
            { BlueprintGuid.Parse("f10cd112b876a6f449d52dee0a57e602"), DeliveryRoute.Allies }, // ProtectionFromElectricityCommunal
            { BlueprintGuid.Parse("d2f116cfe05fcdd4a94e80143b67046f"), DeliveryRoute.Allies }, // ProtectionFromEnergy
            { BlueprintGuid.Parse("76a629d019275b94184a1a8733cac45e"), DeliveryRoute.Allies }, // ProtectionFromEnergyCommunal
            { BlueprintGuid.Parse("eee384c813b6d74498d1b9cc720d61f4"), DeliveryRoute.Allies }, // ProtectionFromEvil
            { BlueprintGuid.Parse("93f391b0c5a99e04e83bbfbe3bb6db64"), DeliveryRoute.Allies }, // ProtectionFromEvilCommunal
            { BlueprintGuid.Parse("3f9605134d34e1243b096e1f6cb4c148"), DeliveryRoute.Allies }, // ProtectionFromFire
            { BlueprintGuid.Parse("2903d31d6c8356547aa4aae5a3e7a655"), DeliveryRoute.Allies }, // ProtectionFromFireCommunal
            { BlueprintGuid.Parse("2ac7637daeb2aa143a3bae860095b63e"), DeliveryRoute.Allies }, // ProtectionFromGood
            { BlueprintGuid.Parse("5bfd4cce1557d5744914f8f6d85959a4"), DeliveryRoute.Allies }, // ProtectionFromGoodCommunal
            { BlueprintGuid.Parse("c3aafbbb6e8fc754fb8c82ede3280051"), DeliveryRoute.Allies }, // ProtectionFromLaw
            { BlueprintGuid.Parse("8b8ccc9763e3cc74bbf5acc9c98557b9"), DeliveryRoute.Allies }, // ProtectionFromLawCommunal
            { BlueprintGuid.Parse("0cee375b4e5265a46a13fc269beb8763"), DeliveryRoute.Allies }, // ProtectionFromSonic
            { BlueprintGuid.Parse("b065b2f0589225f4897fc8b345acbfb6"), DeliveryRoute.Allies }, // ProtectionFromSonicCommunal
            { BlueprintGuid.Parse("42aa71adc7343714fa92e471baa98d42"), DeliveryRoute.Allies }, // ProtectionFromSpells
            { BlueprintGuid.Parse("97b991256e43bb140b263c326f690ce2"), DeliveryRoute.Allies }, // Rage
            { BlueprintGuid.Parse("b48674cef2bff5e478a007cf57d8345b"), DeliveryRoute.Restoration }, // RemoveCurse
            { BlueprintGuid.Parse("55a037e514c0ee14a8e3ed14b47061de"), DeliveryRoute.Allies }, // RemoveFear
            { BlueprintGuid.Parse("f8bce986adfc88544a42bf4ab7ae75b2"), DeliveryRoute.Restoration }, // RemoveParalysis
            { BlueprintGuid.Parse("f6f95242abdfac346befd6f4f6222140"), DeliveryRoute.Allies }, // RemoveSickness
            { BlueprintGuid.Parse("cb55ae9517a444548d3457f91f829679"), DeliveryRoute.Allies }, // Repulsion
            { BlueprintGuid.Parse("fedc77de9b7aad54ebcc43b4daf8decd"), DeliveryRoute.Allies }, // ResistAcid
            { BlueprintGuid.Parse("5368cecec375e1845ae07f48cdc09dd1"), DeliveryRoute.Allies }, // ResistCold
            { BlueprintGuid.Parse("90987584f54ab7a459c56c2d2f22cee2"), DeliveryRoute.Allies }, // ResistElectricity
            { BlueprintGuid.Parse("21ffef7791ce73f468b6fca4d9371e8b"), DeliveryRoute.Allies }, // ResistEnergy
            { BlueprintGuid.Parse("ddfb4ac970225f34dbff98a10a4a8844"), DeliveryRoute.Allies }, // ResistFire
            { BlueprintGuid.Parse("8d3b10f92387c84429ced317b06ad001"), DeliveryRoute.Allies }, // ResistSonic
            { BlueprintGuid.Parse("f2115ac1148256b4ba20788f7e966830"), DeliveryRoute.Restoration }, // Restoration
            { BlueprintGuid.Parse("fafd77c6bfa85c04ba31fdc1c962c914"), DeliveryRoute.Restoration }, // RestorationGreater
            { BlueprintGuid.Parse("e84fc922ccf952943b5240293669b171"), DeliveryRoute.Restoration }, // RestorationLesser
            { BlueprintGuid.Parse("90810e5cf53bf854293cbd5ea1066252"), DeliveryRoute.Allies }, // RighteousMight
            { BlueprintGuid.Parse("7ef49f184922063499b8f1346fb7f521"), DeliveryRoute.Allies }, // Seamantle
            { BlueprintGuid.Parse("30e5dc243f937fc4b95d2f8f4e1b7ff3"), DeliveryRoute.Allies }, // SeeInvisibility
            { BlueprintGuid.Parse("1a045f845778dc54db1c2be33a8c3c0a"), DeliveryRoute.Allies }, // SeeInvisibilityCommunal
            { BlueprintGuid.Parse("22b9044aa229815429d57d0a30e4b739"), DeliveryRoute.Allies }, // Shapechange
            { BlueprintGuid.Parse("1dc1ebc294be6c54ba304260853463d4"), DeliveryRoute.Allies }, // ShapechangeBodyAir
            { BlueprintGuid.Parse("ebeab3240d285cd41b8a323493dfb731"), DeliveryRoute.Allies }, // ShapechangeBodyEarth
            { BlueprintGuid.Parse("794bbc07c6c6e544a8d204e43960c52d"), DeliveryRoute.Allies }, // ShapechangeBodyFire
            { BlueprintGuid.Parse("396da8942575d7746b0df88b2e0e2b9f"), DeliveryRoute.Allies }, // ShapechangeBodyWater
            { BlueprintGuid.Parse("53acff6f9e2686e4daac50e41a6589fd"), DeliveryRoute.Allies }, // ShapechangeDragonBlack
            { BlueprintGuid.Parse("4307e98edbe91454da84d1cd8d473e59"), DeliveryRoute.Allies }, // ShapechangeDragonBlue
            { BlueprintGuid.Parse("d22193272a0397d4a80e74de06439500"), DeliveryRoute.Allies }, // ShapechangeDragonBrass
            { BlueprintGuid.Parse("5511dbc0a0c78e941b32fb3ec3c56199"), DeliveryRoute.Allies }, // ShapechangeDragonGreen
            { BlueprintGuid.Parse("6d6ceb81458fd12458e20c0adf29a993"), DeliveryRoute.Allies }, // ShapechangeDragonRed
            { BlueprintGuid.Parse("53b72d89089295c4280d566a5c56f82d"), DeliveryRoute.Allies }, // ShapechangeDragonSilver
            { BlueprintGuid.Parse("3659cf2dcff06844392babda79340b7d"), DeliveryRoute.Allies }, // ShapechangeDragonWhite
            { BlueprintGuid.Parse("a05f296f1f9b4204f9c0dcbf85e7e8a7"), DeliveryRoute.Allies }, // ShapechangeShapeShamblingMound
            { BlueprintGuid.Parse("560f972f81457e8449f9d2559851cf20"), DeliveryRoute.Allies }, // ShapechangeShapeSmilodon
            { BlueprintGuid.Parse("91d243b3a4fcd614e8a753125ab30acd"), DeliveryRoute.Allies }, // ShapechangeShapeWyvern
            { BlueprintGuid.Parse("62888999171921e4dafb46de83f4d67d"), DeliveryRoute.Allies }, // ShieldOfDawn
            { BlueprintGuid.Parse("183d5bb91dea3a1489a6db6c9cb64445"), DeliveryRoute.Allies }, // ShieldOfFaith
            { BlueprintGuid.Parse("73e7728808865094b8892613ddfaf7f5"), DeliveryRoute.Allies }, // ShieldOfLaw
            { BlueprintGuid.Parse("0a5ddfbcfb3989543ac7c936fc256889"), DeliveryRoute.Allies }, // SpellResistance
            { BlueprintGuid.Parse("85067a04a97416949b5d1dbf986d93f3"), DeliveryRoute.Allies }, // StoneFist
            { BlueprintGuid.Parse("c66e86905f7606c4eaa5c774f0357b2b"), DeliveryRoute.Allies }, // Stoneskin
            { BlueprintGuid.Parse("7c5d556b9a5883048bf030e20daebe31"), DeliveryRoute.Allies }, // StoneskinCommunal
            { BlueprintGuid.Parse("2daf9c5112f16d54ab3cd6904c705c59"), DeliveryRoute.Allies }, // ThornBody
            { BlueprintGuid.Parse("27203d62eb3d4184c9aced94f22e1806"), DeliveryRoute.Allies }, // Transformation
            { BlueprintGuid.Parse("4cf3d0fae3239ec478f51e86f49161cb"), DeliveryRoute.Allies }, // TrueSeeingCast
            { BlueprintGuid.Parse("fa08cb49ade3eee42b5fd42bd33cb407"), DeliveryRoute.Allies }, // TrueSeeingCommunal
            { BlueprintGuid.Parse("2c38da66e5a599347ac95b3294acbe00"), DeliveryRoute.Allies }, // TrueStrike
            { BlueprintGuid.Parse("47f9cb1c367a5e4489cfa32fce290f86"), DeliveryRoute.Allies }, // UnholyAura
            { BlueprintGuid.Parse("0e1272506f9f4480b7c3e7e1e53b6439"), DeliveryRoute.Allies }, // VengefulComets
            { BlueprintGuid.Parse("5d8f1da2fdc0b9242af9f326f9e507be"), DeliveryRoute.Allies }, // WindsOfVengeance
            { BlueprintGuid.Parse("9a46dfd390f943647ab4395fc997936d"), DeliveryRoute.Hostile }, // AcidArrow
            { BlueprintGuid.Parse("c543eef6d725b184ea8669dd09b3894c"), DeliveryRoute.Hostile }, // AcidicSpray
            { BlueprintGuid.Parse("d42c6d3f29e07b6409d670792d72bc82"), DeliveryRoute.Hostile }, // BansheeBlast
            { BlueprintGuid.Parse("989ab5c44240907489aba0a8568d0603"), DeliveryRoute.Hostile }, // BestowCurse
            { BlueprintGuid.Parse("77e660192cfac5846b98afb2cee27f3f"), DeliveryRoute.Hostile }, // BestowCurseDeteriorationCast
            { BlueprintGuid.Parse("e133212543d063b4982acac51d3a855b"), DeliveryRoute.Hostile }, // BestowCurseFeebleBodyCast
            { BlueprintGuid.Parse("1b1994faa27ab304996940cfbd9d4f03"), DeliveryRoute.Hostile }, // BestowCurseIdiocyCast
            { BlueprintGuid.Parse("3cc7b57b8e065b04bbec70c93a5c7d21"), DeliveryRoute.Hostile }, // BestowCurseWeaknessCast
            { BlueprintGuid.Parse("36c8971e91f1745418cc3ffdfac17b74"), DeliveryRoute.Hostile }, // BladeBarrier
            { BlueprintGuid.Parse("bd10c534a09f44f4ea632c8b8ae97145"), DeliveryRoute.Hostile }, // Blasphemy
            { BlueprintGuid.Parse("46fd02ad56c35224c9c91c88cd457791"), DeliveryRoute.Hostile }, // Blindness
            { BlueprintGuid.Parse("b7731c2b4fa1c9844a092329177be4c3"), DeliveryRoute.Hostile }, // Boneshaker
            { BlueprintGuid.Parse("f2f1efac32ea2884e84ecaf14657298b"), DeliveryRoute.Hostile }, // Boneshatter
            { BlueprintGuid.Parse("4783c3709a74a794dbe7c8e7e0b1b038"), DeliveryRoute.Hostile }, // BurningHands
            { BlueprintGuid.Parse("e6048d85fc3294f4c92b21c8d7526b1f"), DeliveryRoute.Hostile }, // CacophonousCall
            { BlueprintGuid.Parse("2a9ef0e0b5822a24d88b16673a267456"), DeliveryRoute.Hostile }, // CallLightning
            { BlueprintGuid.Parse("bd81a3931aa285a4f9844585b5d97e51"), DeliveryRoute.Hostile }, // CauseFear
            { BlueprintGuid.Parse("645558d63604747428d55f0dd3a4cb58"), DeliveryRoute.Hostile }, // ChainLightning
            { BlueprintGuid.Parse("f8cea58227f59c64399044a82c9735c4"), DeliveryRoute.Hostile }, // ChainsOfLight
            { BlueprintGuid.Parse("a89dcbbab8f40e44e920cc60636097cf"), DeliveryRoute.Hostile }, // CircleOfDeath
            { BlueprintGuid.Parse("01300baad090d634cb1a1b2defe068d6"), DeliveryRoute.Hostile }, // ClashingRocks
            { BlueprintGuid.Parse("548d339ba87ee56459c98e80167bdf10"), DeliveryRoute.Hostile }, // Cloudkill
            { BlueprintGuid.Parse("91da41b9793a4624797921f221db653c"), DeliveryRoute.Hostile }, // ColorSpray
            { BlueprintGuid.Parse("e7c530f8137630f4d9d7ee1aa7b1edc0"), DeliveryRoute.Hostile }, // ConeOfCold
            { BlueprintGuid.Parse("cf6c901fb7acc904e85c63b342e9c949"), DeliveryRoute.Hostile }, // ConfusionSpell
            { BlueprintGuid.Parse("48e2744846ed04b4580be1a3343a5d3d"), DeliveryRoute.Hostile }, // Contagion
            { BlueprintGuid.Parse("9d28662c320c40148ad9fcd329dacf2e"), DeliveryRoute.Hostile }, // ContagionBlindingSickness
            { BlueprintGuid.Parse("4ed82e8dca7148946b51ef5239628c82"), DeliveryRoute.Hostile }, // ContagionBubonicPlague
            { BlueprintGuid.Parse("bf7b5829354af2c458c5498ee0766b54"), DeliveryRoute.Hostile }, // ContagionCackleFever
            { BlueprintGuid.Parse("8556bfdb29a8cf644a8531dc9f95114a"), DeliveryRoute.Hostile }, // ContagionMindFire
            { BlueprintGuid.Parse("f2317252ba0f5b34fbd2dffd9be88997"), DeliveryRoute.Hostile }, // ContagionShakes
            { BlueprintGuid.Parse("f72f8f03bf0136c4180cd1d70eb773a5"), DeliveryRoute.Hostile }, // ControlledFireball
            { BlueprintGuid.Parse("7658b74f626c56a49939d9c20580885e"), DeliveryRoute.Hostile }, // DeepSlumber
            { BlueprintGuid.Parse("3b646e1db3403b940bf620e01d2ce0c7"), DeliveryRoute.Hostile }, // Destruction
            { BlueprintGuid.Parse("302ab5e241931a94881d323a7844ae8f"), DeliveryRoute.Hostile }, // Dictum
            { BlueprintGuid.Parse("4aa7942c3e62a164387a73184bca3fc1"), DeliveryRoute.Hostile }, // Disintegrate
            { BlueprintGuid.Parse("92681f181b507b34ea87018e8f7a528a"), DeliveryRoute.Hostile }, // DispelMagic
            { BlueprintGuid.Parse("f0f761b808dc4b149b08eaf44b99f633"), DeliveryRoute.Hostile }, // DispelMagicGreater
            { BlueprintGuid.Parse("b9be852b03568064b8d2275a6cf9e2de"), DeliveryRoute.Hostile }, // DispelMagicGreaterArea
            { BlueprintGuid.Parse("6d490c80598f1d34bb277735b52d52c1"), DeliveryRoute.Hostile }, // DispelMagicGreaterTarget
            { BlueprintGuid.Parse("9f6daa93291737c40b8a432c374226a7"), DeliveryRoute.Hostile }, // DispelMagicPoint
            { BlueprintGuid.Parse("143775c49ae6b7446b805d3b2e702298"), DeliveryRoute.Hostile }, // DispelMagicTarget
            { BlueprintGuid.Parse("754c478a2aa9bb54d809e648c3f7ac0e"), DeliveryRoute.Hostile }, // DominateAnimal
            { BlueprintGuid.Parse("3c17035ec4717674cae2e841a190e757"), DeliveryRoute.Hostile }, // DominateMonster
            { BlueprintGuid.Parse("d7cbd2004ce66a042aeab2e95a3c5c61"), DeliveryRoute.Hostile }, // DominatePerson
            { BlueprintGuid.Parse("fbdd8c455ac4cde4a9a3e18c84af9485"), DeliveryRoute.Hostile }, // Doom
            { BlueprintGuid.Parse("37302f72b06ced1408bf5bb965766d46"), DeliveryRoute.Hostile }, // EnergyDrain
            { BlueprintGuid.Parse("f34fb78eaaec141469079af124bcfa0f"), DeliveryRoute.Hostile }, // Enervation
            { BlueprintGuid.Parse("0fd00984a2c0e0a429cf1a911b4ec5ca"), DeliveryRoute.Hostile }, // Entangle
            { BlueprintGuid.Parse("740d943e42b60f64a8de74926ba6ddf7"), DeliveryRoute.Hostile }, // EuphoricTranquilityCast
            { BlueprintGuid.Parse("3167d30dd3c622c46b0c0cb242061642"), DeliveryRoute.Hostile }, // Eyebite
            { BlueprintGuid.Parse("4d9bf81b7939b304185d58a09960f589"), DeliveryRoute.Hostile }, // FaerieFire
            { BlueprintGuid.Parse("d2aeac47450c76347aebbc02e4f463e0"), DeliveryRoute.Hostile }, // Fear
            { BlueprintGuid.Parse("444eed6e26f773a40ab6e4d160c67faa"), DeliveryRoute.Hostile }, // Feeblemind
            { BlueprintGuid.Parse("e3d0dfe1c8527934294f241e0ae96a8d"), DeliveryRoute.Hostile }, // FireStorm
            { BlueprintGuid.Parse("2d81362af43aeac4387a3d4fced489c3"), DeliveryRoute.Hostile }, // Fireball
            { BlueprintGuid.Parse("f9910c76efc34af41b6e43d5d8752f0f"), DeliveryRoute.Hostile }, // FlameStrike
            { BlueprintGuid.Parse("cc0aeb74b35cb7147bff6c53538bbc76"), DeliveryRoute.Hostile }, // ForcedRepentance
            { BlueprintGuid.Parse("a2b05555c704458aaadc34be52a63633"), DeliveryRoute.Hostile }, // GhoulTouchCast
            { BlueprintGuid.Parse("cc09224ecc9af79449816c45bc5be218"), DeliveryRoute.Hostile }, // HarmCast
            { BlueprintGuid.Parse("fd4d9fd7f87575d47aafe2a64a6e2d8d"), DeliveryRoute.Hostile }, // HideousLaughter
            { BlueprintGuid.Parse("41bab342089c0254ca222eb918e98cd4"), DeliveryRoute.Hostile }, // HoldAnimal
            { BlueprintGuid.Parse("4737294a66c91b844842caee8cf505c8"), DeliveryRoute.Hostile }, // HolyWord
            { BlueprintGuid.Parse("08323922485f7e246acb3d2276515526"), DeliveryRoute.Hostile }, // HorridWilting
            { BlueprintGuid.Parse("88367310478c10b47903463c5d0152b0"), DeliveryRoute.Hostile }, // Hypnotism
            { BlueprintGuid.Parse("fcb028205a71ee64d98175ff39a0abf9"), DeliveryRoute.Hostile }, // IceStorm
            { BlueprintGuid.Parse("1852a9393a23d5741b650a1ea7078abc"), DeliveryRoute.Hostile }, // IcyPrisonMass
            { BlueprintGuid.Parse("2b044152b3620c841badb090e01ed9de"), DeliveryRoute.Hostile }, // Insanity
            { BlueprintGuid.Parse("d2cff9243a7ee804cb6d5be47af30c73"), DeliveryRoute.Hostile }, // LightningBolt
            { BlueprintGuid.Parse("eabf94e4edc6e714cabd96aa69f8b207"), DeliveryRoute.Hostile }, // MindFog
            { BlueprintGuid.Parse("41cf93453b027b94886901dbfc680cb9"), DeliveryRoute.Hostile }, // OverwhelmingPresence
            { BlueprintGuid.Parse("6717dbaef00c0eb4897a1c908a75dfe5"), DeliveryRoute.Hostile }, // PhantasmalKiller
            { BlueprintGuid.Parse("2a6eda8ef30379142a4b75448fb214a3"), DeliveryRoute.Hostile }, // PoisonCast
            { BlueprintGuid.Parse("ba48abb52b142164eba309fd09898856"), DeliveryRoute.Hostile }, // PolarMidnight
            { BlueprintGuid.Parse("17696c144a0194c478cbe402b496cb23"), DeliveryRoute.Hostile }, // PolarRay
            { BlueprintGuid.Parse("261e1788bfc5ac1419eec68b1d485dbc"), DeliveryRoute.Hostile }, // PowerWordBlind
            { BlueprintGuid.Parse("2f8a67c483dfa0f439b293e094ca9e3c"), DeliveryRoute.Hostile }, // PowerWordKill
            { BlueprintGuid.Parse("f958ef62eea5050418fb92dfa944c631"), DeliveryRoute.Hostile }, // PowerWordStun
            { BlueprintGuid.Parse("4b8265132f9c8174f87ce7fa6d0fe47b"), DeliveryRoute.Hostile }, // RainbowPattern
            { BlueprintGuid.Parse("fa3078b9976a5b24caf92e20ee9c0f54"), DeliveryRoute.Hostile }, // RayOfSickening
            { BlueprintGuid.Parse("08cb5f4c3b2695e44971bf5c45205df0"), DeliveryRoute.Hostile }, // Scare
            { BlueprintGuid.Parse("4dc60d08c6c4d3c47b413904e4de5ff0"), DeliveryRoute.Hostile }, // ScintillatingPattern
            { BlueprintGuid.Parse("cdb106d53c65bbc4086183d54c3b97c7"), DeliveryRoute.Hostile }, // ScorchingRay
            { BlueprintGuid.Parse("7ef096fdc8394e149a9e8dced7576fee"), DeliveryRoute.Hostile }, // ScorchingRayCold
            { BlueprintGuid.Parse("bf0accce250381a44b857d4af6c8e10d"), DeliveryRoute.Hostile }, // SearingLight
            { BlueprintGuid.Parse("caac251ca7601324bbe000372a0a1005"), DeliveryRoute.Hostile }, // ShadowConjuration
            { BlueprintGuid.Parse("3c4a2d4181482e84d9cd752ef8edc3b6"), DeliveryRoute.Hostile }, // ShadowEvocationGreater
            { BlueprintGuid.Parse("ab395d2335d3f384e99dddee8562978f"), DeliveryRoute.Hostile }, // ShockingGraspCast
            { BlueprintGuid.Parse("f09453607e683784c8fca646eec49162"), DeliveryRoute.Hostile }, // Shout
            { BlueprintGuid.Parse("fd0d3840c48cafb44bb29e8eb74df204"), DeliveryRoute.Hostile }, // ShoutGreater
            { BlueprintGuid.Parse("093ed1d67a539ad4c939d9d05cfe192c"), DeliveryRoute.Hostile }, // Sirocco
            { BlueprintGuid.Parse("4fbd47525382517419c66fb548fe9a67"), DeliveryRoute.Hostile }, // SlayLivingCast
            { BlueprintGuid.Parse("bb7ecad2d3d2c8247a38f44855c99061"), DeliveryRoute.Hostile }, // Sleep
            { BlueprintGuid.Parse("6b30813c3709fc44b92dc8fd8191f345"), DeliveryRoute.Hostile }, // SlowMud
            { BlueprintGuid.Parse("9f10909f0be1f5141bf1c102041f93d9"), DeliveryRoute.Hostile }, // Snowball
            { BlueprintGuid.Parse("d1afa8bc28c99104da7d784115552de5"), DeliveryRoute.Hostile }, // SpikeStones
            { BlueprintGuid.Parse("68a9e6d7256f1354289a39003a46d826"), DeliveryRoute.Hostile }, // StinkingCloud
            { BlueprintGuid.Parse("1fca0ba2fdfe2994a8c8bc1f0f2fc5b1"), DeliveryRoute.Hostile }, // Sunbeam
            { BlueprintGuid.Parse("e96424f70ff884947b06f41a765b7658"), DeliveryRoute.Hostile }, // Sunburst
            { BlueprintGuid.Parse("d8144161e352ca846a73cf90e85bf9ac"), DeliveryRoute.Hostile }, // Tsunami
            { BlueprintGuid.Parse("474ed0aa656cc38499cc9a073d113716"), DeliveryRoute.Hostile }, // UmbralStrike
            { BlueprintGuid.Parse("a9a52760290591844a96d0109e30e04d"), DeliveryRoute.Hostile }, // UndeathToDeath
            { BlueprintGuid.Parse("a02cf51787df937489ef5d4cf5970335"), DeliveryRoute.Hostile }, // UnholyBlight
            { BlueprintGuid.Parse("8a28a811ca5d20d49a863e832c31cce1"), DeliveryRoute.Hostile }, // VampiricTouchCast
            { BlueprintGuid.Parse("6d1d48a939ce475409f06e1b376bc386"), DeliveryRoute.Hostile }, // Vinetrap
            { BlueprintGuid.Parse("b24583190f36a8442b212e45226c54fc"), DeliveryRoute.Hostile }, // WailOfBanshee
            { BlueprintGuid.Parse("3e4d3b9a5bd03734d9b053b9067c2f38"), DeliveryRoute.Hostile }, // WavesOfExhaustion
            { BlueprintGuid.Parse("8878d0c46dfbd564e9d5756349d5e439"), DeliveryRoute.Hostile }, // WavesOfFatigue
            { BlueprintGuid.Parse("870af83be6572594d84d276d7fc583e0"), DeliveryRoute.Hostile }, // Weird
            { BlueprintGuid.Parse("69f2e7aff2d1cd148b8075ee476515b1"), DeliveryRoute.Hostile }, // WordOfChaos
            { BlueprintGuid.Parse("5bdc37e4acfa209408334326076a43bc"), DeliveryRoute.NativePoint }, // DimensionDoor
            { BlueprintGuid.Parse("1a36c8b9ed655c249a9f9e8d4731f001"), DeliveryRoute.NativePoint }, // SoothingMud
            { BlueprintGuid.Parse("faabd2cc67efa4646ac58c7bb3e40fcc"), DeliveryRoute.Prayer }, // Prayer
            { BlueprintGuid.Parse("26be70c4664d07446bdfe83504c1d757"), DeliveryRoute.Summon }, // Changestaff
            { BlueprintGuid.Parse("76a11b460be25e44ca85904d6806e5a3"), DeliveryRoute.Summon }, // CreateUndeadBase
            { BlueprintGuid.Parse("9b75cb3bd3108a24c81329a3734f2248"), DeliveryRoute.Summon }, // CreateUndeadGraveknight
            { BlueprintGuid.Parse("43a1ea314c59c4a4eb2c193a1e17b805"), DeliveryRoute.Summon }, // CreateUndeadLivingArmor
            { BlueprintGuid.Parse("b974af13e45639a41a04843ce1c9aa12"), DeliveryRoute.Summon }, // CreepingDoom
            { BlueprintGuid.Parse("07e8f6479cbcc3f46a12696784805305"), DeliveryRoute.Summon }, // ElementalSwarmAir
            { BlueprintGuid.Parse("a6c41f10be92dec488276ab079a296c8"), DeliveryRoute.Summon }, // ElementalSwarmEarth
            { BlueprintGuid.Parse("1c509c6f186528b49a291ab77f7f997d"), DeliveryRoute.Summon }, // ElementalSwarmFire
            { BlueprintGuid.Parse("e4926aa766a1cc048835237b3a97597d"), DeliveryRoute.Summon }, // SummonElementalElderFire
            { BlueprintGuid.Parse("a4849d6bd536ade48a3839a4ad960a8b"), DeliveryRoute.Summon }, // SummonElementalGreaterAir
            { BlueprintGuid.Parse("4814f8645d1d77447a70479c0be51c72"), DeliveryRoute.Summon }, // SummonElementalHugeFire
            { BlueprintGuid.Parse("9cc6b61eba880b944a8f489c44640b5c"), DeliveryRoute.Summon }, // SummonElementalSmallAir
            { BlueprintGuid.Parse("970c6db48ff0c6f43afc9dbb48780d03"), DeliveryRoute.Summon }, // SummonElementalSmallBase
            { BlueprintGuid.Parse("69b36426bb910e341a943f101daed594"), DeliveryRoute.Summon }, // SummonElementalSmallEarth
            { BlueprintGuid.Parse("d8f88028204bc2041be9d9d51f58e6a5"), DeliveryRoute.Summon }, // SummonElementalSmallFire
            { BlueprintGuid.Parse("107788f47c4481f4db6da06498b28270"), DeliveryRoute.Summon }, // SummonElementalSmallWater
            { BlueprintGuid.Parse("52b5df2a97df18242aec67610616ded0"), DeliveryRoute.Summon }, // SummonMonsterIXBase
            { BlueprintGuid.Parse("e96593e67d206ab49ad1b567327d1e75"), DeliveryRoute.Summon }, // SummonMonsterIXSingle
            { BlueprintGuid.Parse("4988b2e622c6f2d4b897894e3be13f09"), DeliveryRoute.Summon }, // SummonMonsterIXd3
            { BlueprintGuid.Parse("22b9580c961c5e64f95f10ca9a82c564"), DeliveryRoute.Summon }, // SummonMonsterIXd4plus1
            { BlueprintGuid.Parse("e740afbab0147944dab35d83faa0ae1c"), DeliveryRoute.Summon }, // SummonMonsterVIBase
            { BlueprintGuid.Parse("02de4dd8add69aa42a3d1330b573e2ab"), DeliveryRoute.Summon }, // SummonMonsterVISingle
            { BlueprintGuid.Parse("237d76aebbb28334e95d83475611cb47"), DeliveryRoute.Summon }, // SummonMonsterVId3
            { BlueprintGuid.Parse("59d28e07b948d4e45a7477ec0065ccb3"), DeliveryRoute.Summon }, // SummonMonsterVId4plus1
            { BlueprintGuid.Parse("c83db50513abdf74ca103651931fac4b"), DeliveryRoute.Summon }, // SummonNaturesAllyIV
            { BlueprintGuid.Parse("71dfb899a04db614e9db458ed4e43f56"), DeliveryRoute.Summon }, // SummonNaturesAllyIVSingle
            { BlueprintGuid.Parse("eb259941d7c2c5144844a31e72810642"), DeliveryRoute.Summon }, // SummonNaturesAllyIVd3
            { BlueprintGuid.Parse("3050599c1ca9a9b40940a9426d4f861b"), DeliveryRoute.Summon }, // SummonNaturesAllyIVd4plus1
            { BlueprintGuid.Parse("55bbce9b3e76d4a4a8c8e0698d29002c"), DeliveryRoute.Summon }, // SummonNaturesAllyVI
            { BlueprintGuid.Parse("ea78c04f0bd13d049a1cce5daf8d83e0"), DeliveryRoute.Summon }, // SummonNaturesAllyVIII
            { BlueprintGuid.Parse("8d3d5b62878d5b24391c1d7834d0d706"), DeliveryRoute.Summon }, // SummonNaturesAllyVIIISingle
            { BlueprintGuid.Parse("256739c1e61e3f64eaf71734d271f4be"), DeliveryRoute.Summon }, // SummonNaturesAllyVIIId3
            { BlueprintGuid.Parse("86f4287572bef49449b9d06c66adf456"), DeliveryRoute.Summon }, // SummonNaturesAllyVIIId4plus1
            { BlueprintGuid.Parse("060afb9e13d8a3547ad0dd20c407c0a5"), DeliveryRoute.Summon }, // SummonNaturesAllyVISingle
            { BlueprintGuid.Parse("2aab2a0c280ed3e408a09967ec6bb281"), DeliveryRoute.Summon }, // SummonNaturesAllyVId3
            { BlueprintGuid.Parse("7aefdbd7e0933b744b9c85566d16e504"), DeliveryRoute.Summon }, // SummonNaturesAllyVId4plus1
        };

        internal static bool SharesBuff(BlueprintAbility spell)
        {
            if (Routes.TryGetValue(spell.AssetGuid, out var route) ||
                spell.Parent != null && Routes.TryGetValue(spell.Parent.AssetGuid, out route))
                return route == DeliveryRoute.Allies || route == DeliveryRoute.Prayer;
            // For an additional domain, fan out only an identifiable friendly buff.
            var effect = spell.StickyTouch?.TouchDeliveryAbility ?? spell;
            return Route(spell) == DeliveryRoute.Allies && effect.GetComponent<AbilityEffectRunAction>() != null &&
                effect.ElementsArray.OfType<ContextActionApplyBuff>().Any();
        }

        internal static DeliveryRoute Route(BlueprintAbility spell)
        {
            if (Routes.TryGetValue(spell.AssetGuid, out var route)) return route;
            if (spell.Parent != null && Routes.TryGetValue(spell.Parent.AssetGuid, out route)) return route;
            // Additional mod-provided spell variants can still use their declared target contract.
            if (spell.CanTargetFriends && !spell.CanTargetEnemies && !spell.CanTargetPoint) return DeliveryRoute.Allies;
            if (spell.CanTargetEnemies) return DeliveryRoute.Hostile;
            if (spell.CanTargetPoint) return DeliveryRoute.NativePoint;
            if (spell.CanTargetSelf) return DeliveryRoute.Allies;
            throw new InvalidOperationException("No delivery target for " + spell.AssetGuid);
        }
    }
}

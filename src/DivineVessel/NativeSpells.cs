namespace DivineVessel
{
    // The shipped cleric list and both native domain selections, keyed by their stable blueprint IDs.
    internal static class NativeSpells
    {
        internal static readonly string[] Fixed = {
            "90e59f4a4ada87243b7b3535a06d0638", // Bless
            "21ffef7791ce73f468b6fca4d9371e8b", // ResistEnergy
            "d2f116cfe05fcdd4a94e80143b67046f", // ProtectionFromEnergy
            "e9cc9378fd6841f48ad59384e79e9953", // DeathWardCast
            "1bc83efec9f8c4b42a46162d72cbf494", // BurstOfGlory
            "fa08cb49ade3eee42b5fd42bd33cb407", // TrueSeeingCommunal
        };
        internal static readonly string[][] Choices = {
            new[] { "183d5bb91dea3a1489a6db6c9cb64445", "433b1faf4d02cc34abb0ade5ceda47c4" }, // ShieldOfFaith ProtectionFromAlignment
            new[] { "03a9630394d10164a9410882d31572f0", "2cadf6c6350e4684baa109d067277a45" }, // Aid ProtectionFromAlignmentCommunal
            new[] { "faabd2cc67efa4646ac58c7bb3e40fcc", "04e820e1ce3a66f47a50ad5074d3ae40" }, // Prayer DelayPoisonCommunal
            new[] { "0087fc2d64b6095478bc7b8d7d512caf", "0f92caa35619f234298d95a4b6dda90d" }, // FreedomOfMovementCast MagicWeaponGreater
            new[] { "0a5ddfbcfb3989543ac7c936fc256889", "265582bc494c4b12b5860b508a2f89a2" }, // SpellResistance LifeBubble
            new[] { "f6bcea6db14f0814d99b54856e918b92", "6a234c6dcde7ae94e94e9c36fd1163a7" }, // BearsEnduranceMass BullsStrengthMass
            new[] { "f333185ae986b2a45823cce86535a122", "cb55ae9517a444548d3457f91f829679", "199d585bff173c74b86387856919242c" }, // CircleOfClarity Repulsion BestowGraceOfTheChampionCast
            new[] { "808ab74c12df8784ab4eeaf6a107dbea", "47f9cb1c367a5e4489cfa32fce290f86", "73e7728808865094b8892613ddfaf7f5", "9155dbc8268da1c49a7fc4834fa1a4b1", "e788b02f8d21014488067bdd3ba7b325" }, // HolyAura UnholyAura ShieldOfLaw CloakOfChaos FrightfulAspect
            new[] { "5d8f1da2fdc0b9242af9f326f9e507be" }, // WindsOfVengeance
        };
        // Primary progression, secondary progression (when available), spell list.
        internal static readonly string[][] Domains = {
            new[] { "750bfcd133cd52f42acbd4f7bc9cc365", "d7169e8978d9e9d418398eab946c49e5", "9678d121f669f864d9da5dabf1ca1ce0" }, // AirDomainProgression
            new[] { "23d2f87aa54c89f418e68e790dba11e0", "f13eb6be93dd5234c8126e5384040009", "d0ccda70fddc0e346a227068502771c1" }, // AnimalDomainProgression
            new[] { "6454b37f50e10ae41bca83aaaa81ffc2", "988f3e10cc2fd8f48915acdc640a65b3", "5ef652f325d21414d8565fcfb19d8177" }, // ArtificeDomainProgression
            new[] { "5a5d19c246961484a97e1e5dded98ab2", "85e8db7e938d4f947a084a21d3535adf", "2ff9831eb262758449287f820108428d" }, // ChaosDomainProgression
            new[] { "b5c056787d1bf544588ec3a150ed0b3b", "242eba70a5e2317479de39de3c1e64ad", "31c742d02fc33204cad4e02dddf028dd" }, // CharmDomainProgression
            new[] { "b8bbe42616d61ac419971b7910d79fc8", "3a397e27682edfd409cb73ff12de7c51", "75576ed8cab010644a11f9ecd512a7f9" }, // CommunityDomainProgression
            new[] { "1e1b4128290b11a41ba55280ede90d7d", "bfdc224a1362f2b4688b57f70adcc26f", "fa79e8d1fe20b0e43bf3ebca4cef93b9" }, // DarknessDomainProgression
            new[] { "710d8c959e7036448b473ffa613cdeba", "023794a8386506c49aad142846700594", "436986e90d1e81b45a1accb6fa7261f0" }, // DeathDomainProgression
            new[] { "269ff0bf4596f5248864bc2653a2f0e0", "8edced7121849414f8b1dc77a119b4a2", "6f9fe425726026d4f9c28c32d5d03481" }, // DestructionDomainProgression
            new[] { "08bbcbfe5eb84604481f384c517ac800", "4132a011b835a36479d6bc19a1b962e6", "df3bc5bda7deb9d46b0f177db3bb7876" }, // EarthDomainProgression
            new[] { "a8936d29b6051a1418682da1878b644e", "82b654d68ea6ce143be5f7df646d6385", "81bff1165d9468a44b2f815f7c26a373" }, // EvilDomainProgression
            new[] { "881b2137a1779294c8956fe5b497cc35", "2bd6aa3c4979fd045bbbda8da586d3fb", "d8f30625d1b1f9d41a24446cbf7ac52e" }, // FireDomainProgression
            new[] { "f0a61a043bcdf0f4c8efc59962afafb8", "434531fa0827f4c4a97482ffc71e7234", "7b3506924ed8354419b7829736ab2c7e" }, // GloryDomainProgression
            new[] { "243ab3e7a86d30243bdfe79c83e6adb4", "efc4219c7894afc438180737adc0b7ac", "dc242eb60eed94a4eb0640d773780090" }, // GoodDomainProgression
            new[] { "b0a26ee984b6b6945b884467aa2f1baa", "599fb0d60358c354d8c5c4304a73e19a", "033b2b6a8899be844ae8aa91d4dab477" }, // HealingDomainProgression
            new[] { "2108d8e7019e4c1faa094d2d6725e936", "09431040db0c4b36af11cdc8834cabfb", "c341ec569c6140bf9ba48f3335fe59f6" }, // IceSubdomainProgression
            new[] { "28edbdbefca579b4ab4992e98af71981", "72c0d2f6379114947a6072278baedb90", "384627980c2a60a43800f14029fbb8a7" }, // KnowledgeDomainProgression
            new[] { "a723d11a5ae5df0488775e31fac9117d", "0d9749df9d68ded438ecdf8527085963", "57b0bbdc1114ee846945f1808b13cff7" }, // LawDomainProgression
            new[] { "df2f14ced8710664ba7db914880c4a02", "34b0e4bb90e3a4f4183b095f0d44ca5d", "73406d3b9f6290e499c5fa3951a24234" }, // LiberationDomainProgression
            new[] { "8bd8cfad69085654b9118534e4aa215e", "1ba7fc652568a524db218ccff2f9ed90", "9e756552e9b05ce459feac658dd2d8fb" }, // LuckDomainProgression
            new[] { "9ebe166b9b901c746b1858029f13a2c5", "ae9c936c86d248848b2fb90b32b3b41d", "1d1638d47e7f8404baeed23bc35ec2f2" }, // MadnessDomainProgression
            new[] { "8f90e7129b0f3b742921c2c9c9bd64fc", "9c5053b1ad83a9742839b3ab824abbd2", "f997258a28a9e5f4192d973433edec5f" }, // MagicDomainProgression
            new[] { "3b75b9afcb5a485aab990f12c1a22e64", "61955d5db8a74ca2a8089ae333d33190", "90a101834cff40f09069d5a8c34c96ad" }, // MurderSubdomainProgression
            new[] { "8480f2d1ca764774895ee6fd610a568e", "6bddbc86f5ee80146ac0fc51923ef4fd", "3de1e283971828f4896a4140acd3c84c" }, // NobilityDomainProgression
            new[] { "467d2a1d2107da64395b591393baad17", "22f3a592849c06e4c8869e2132e11597", "bd7b088a54b79434f90ed53551ca2189" }, // PlantDomainProgression
            new[] { "b750650400d9d554b880dbf4c8347b24", "6be37e1316160d949aa2e5a0be99404a", "93228f4df23d2d448a0db59141af8aed" }, // ProtectionDomainProgression
            new[] { "a2ab5a696d0dd134d94b2631151a15ee", "a12fa2f458841ca4bb4ef666e1fbceef", "5376474a39713514ca2135d6f9584563" }, // ReposeDomainProgression
            new[] { "6d4dac497c182754d8b1f49071cca3fd", "8d176f8fe5616a64ca37835be7c2ccfe", "30076fe3d5f4ef845a7bafb0be57fe44" }, // RuneDomainProgression
            new[] { "07854f99c8d029b4cbfdf6ae6c7bc452", "2ed973db1af2c8e428ce404fb1e9a20d", "03db76fd27428004482f9314c334d1ab" }, // StrengthDomainProgression
            new[] { "c85c8791ee13d4c4ea10d93c97a19afc", "0877f33e01ba9884daed94cc7633e09c", "600ffed45d0c3ec43a75dc76bb9377b6" }, // SunDomainProgression
            new[] { "d169dd2de3630b749a2363c028bb6e7b", "9dc676c4ab1d0c643bb2293696375fcf", "ab90308db82342f47bf0d636fe941434" }, // TravelDomainProgression
            new[] { "cc2d330bb0200e840aeb79140e770198", "720cb8ed96386d24d8dfe38cad153cbd", "2c09ae283ea3e41408665c46fcf0303f" }, // TrickeryDomainProgression
            new[] { "4f0332ac85174cdcb47e2d866a7948c3", "fb3811120baf4913a296e1991469fa88", "90a101834cff40f09069d5a8c34c96ad" }, // UndeadSubdomainProgression
            new[] { "8d454cbb7f25070419a1c8eaf89b5be5", "2d2b61d86f93ce84f8375f9e59489072", "e3c54da90a2b54b4a975a80b5d39c361" }, // WarDomainProgression
            new[] { "e63d9133cebf2cf4788e61432a939084", "f05fb4f417465f94fb1b4d6c48ea42cf", "35e15cd1b353e2d47b507c445d2f8c6f" }, // WaterDomainProgression
            new[] { "c18a821ee662db0439fb873165da25be", "d124d29c7c96fc345943dd17e24990e8", "eba577470b8ee8443bb4552433451990" }, // WeatherDomainProgression
            new[] { "67034c0985b240e5ad6e41e905461951", null, "2af2f5129c984dcfbe161934a5b3dc58" }, // ScalykindDomainProgression
        };
    }
}

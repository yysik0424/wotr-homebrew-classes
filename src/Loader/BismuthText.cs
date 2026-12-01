using System;
using Kingmaker.Localization;

namespace HomebrewClasses.Loader
{
    internal static class BismuthText
    {
        const string Prefix = "HomebrewClasses.Bismuth.";
        static readonly string[,] Lines = {
            { "복원 0/3 · 비스무트의 레벨은 주인 레벨 −4. 드레젠의 이야기꾼에게 보여줄 수 있습니다.", "Restoration 0/3 · Bismuth's level is her owner's level −4. Show the statuette to the Storyteller in Drezen." },
            { "복원 1/3 · 비스무트의 레벨은 주인 레벨 −2.", "Restoration 1/3 · Bismuth's level is her owner's level −2." },
            { "복원 2/3 · 주인 레벨 −1. 돌진 중 처음 적중한 들이받기에 피해 +2d6.", "Restoration 2/3 · Owner's level −1. The first gore that hits during each charge deals +2d6 damage." },
            { "복원 3/3 · 주인과 같은 레벨. 돌진 중 처음 적중한 들이받기에 피해 +2d6. 천상 생물, 악 처단 하루 1회.", "Restoration 3/3 · Owner's level. The first gore that hits during each charge deals +2d6 damage. Celestial creature, Smite Evil once per rest." },
            { "이 조각상을 만져 보시겠습니까? 비스무트는 저를 태워 줄 때마다 먼저 몸을 낮춥니다.", "Would you hold this statuette? Whenever Bismuth lets me ride, she lowers herself first." },
            { "지난번엔 등에 탄 사람을 기억했습니다. 이번엔 뿔에 손을 얹어 보시겠습니까?", "Last time you remembered her rider. Would you put your hand on her horns this time?" },
            { "마지막 기억도 돌려주십시오.", "Please give her back her last memory." },
            { "등에 오르던 이가 아주 작았군. 발이 땅에 닿지 않아 앞발을 접고 기다려 주었어. 그래, 비스무트. 어떻게 하는지 아직 기억하지?", "Her rider was very small. Their feet couldn't reach the ground, so she folded her forelegs and waited. There, Bismuth. You still remember how, don't you?" },
            { "왼쪽 뿔 끝이 깨졌군. 돌에 부딪힌 줄 알았는데…… 문이었어. 빗장이 부러지고, 문 안에서 아이들이 쏟아져 나오는구나.", "The tip of her left horn is chipped. I thought she'd struck a rock… it was a door. The bar snaps, and children pour out." },
            { "이제야 알겠군. 이 아이가 마지막으로 기억한 건 자기를 찌른 창이 아니야. 제 등 뒤에 서 있던 사람들이었어.\n\n{n}이야기꾼이 손을 떼자, 조각상의 닳은 세 뿔에 금빛이 돌아온다.{/n}", "Now I see. Her last memory wasn't the spear that pierced her. It was the people standing behind her.\n\n{n}As the Storyteller lifts his hand, gold returns to the statuette's three worn horns.{/n}" },
            { "되찾은 뿔", "The Remembered Horns" }
        };
        static readonly string[,] TigerLines = {
            { "복원 0/3 · 드레젠의 이야기꾼에게 호랑이를 소개할 수 있습니다.", "Restoration 0/3 · Introduce Tiger to the Storyteller in Drezen." },
            { "복원 1/3 · 쫑긋 선 귀. 호랑이가 함께하면 지각과 자연 전승의 사기 보너스가 각각 +4가 됩니다.", "Restoration 1/3 · Ears Pricked. While Tiger accompanies you, his morale bonuses to Perception and Lore (Nature) are +4 each." },
            { "복원 2/3 · 지각·자연 전승 +4. 수염의 경고는 휴식당 한 번, 함정이나 숨은 문을 찾는 지각 판정에 실패하면 다시 굴립니다.", "Restoration 2/3 · +4 to Perception and Lore (Nature). Once per rest, Whisker Warning rerolls a failed Perception check to discover a trap or hidden door." },
            { "복원 3/3 · 지각·자연 전승 +4, 수염의 경고. 아홉 목숨 중 하나는 휴식당 한 번, 무기 공격으로 쓰러질 때 생명력 1로 버티게 합니다.", "Restoration 3/3 · +4 to Perception and Lore (Nature), Whisker Warning. Once per rest, Nine Lives keeps you at 1 HP when a weapon attack would bring you down." },
            { "이 녀석 이름은 호랑이입니다. 손을 내밀면 먼저 냄새부터 맡을 겁니다.", "His name is Tiger. Let him sniff your hand first." },
            { "호랑이가 문 앞에서 수염을 떨곤 합니다. 뭘 듣는 걸까요?", "Tiger's whiskers twitch at doorways. What does he hear?" },
            { "오늘도 제가 깰 때까지 곁을 지켰습니다. 왜 그러는지 알 수 있을까요?", "He stayed beside me until I woke again. Do you know why?" },
            { "오른쪽 귀가 먼저 돌아가는구나. 저기, 돌 틈에서 딱정벌레가 나오는 게 보이지? 너는 벌써 듣고 있었어.", "His right ear turns first. See the beetle crawling out between the stones? He heard it long before we did." },
            { "문 아래로 한 줄기 바람이 새고 있어. 네 친구가 먼저 발을 내딛을까 봐 가로막는 게로구나.", "There's a thread of air slipping under the door. You stand in your friend's way so they won't step through too soon." },
            { "이 녀석이 네 숨소리를 세고 있었어. 오늘 밤에는 네가 먼저 등을 내어 주거라. 이 작은 파수꾼도 잠을 자야지.", "He has been counting your breaths. Offer him your back tonight. Even a little sentry needs his sleep." }
        };
        internal static bool Korean => ActionChecks.Korean(BismuthRelic.Celestial);
        internal static string Line(int index, bool tiger = false) => (tiger ? TigerLines : Lines)[index, Korean ? 0 : 1];
        internal static LocalizedString Key(string id) => new LocalizedString { Key = Prefix + id };
        internal static bool Resolve(string key, ref string result)
        {
            if (key == null || !key.StartsWith(Prefix, StringComparison.Ordinal)) return false;
            var id = key.Substring(Prefix.Length);
            bool tiger = id.StartsWith("tiger.", StringComparison.Ordinal);
            if (tiger) id = id.Substring(6);
            if (id == "charge") result = Line(10);
            else if (id == "charge.description") result = Korean ? "돌진 중 처음 적중한 들이받기에 관통 피해 +2d6을 줍니다." :
                "The first gore that hits during each charge deals +2d6 piercing damage.";
            else {
                if (id.Length == 0) return false;
                int stage = id[id.Length - 1] - '0';
                if (stage < 1 || stage > 3) return false;
                if (id == "ask" + stage) {
                    var price = BismuthRelic.Price(stage).ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
                    string relic = Korean ? (tiger ? "호랑이" : "비스무트") : (tiger ? "Tiger" : "Bismuth");
                    result = (Korean ? "[" + relic + " 복원 · " + price + "골드] " : "[Restore " + relic + " for " + price + " gold] ") + Line(3 + stage, tiger);
                } else if (id == "reply" + stage) result = Line(6 + stage, tiger) + "\n\n" + Line(stage, tiger);
                else return false;
            }
            return true;
        }
    }
}

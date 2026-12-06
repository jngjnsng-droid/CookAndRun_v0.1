using CookAndRun.Presentation;
using UnityEngine;

namespace CookAndRun.Opening
{
    // Resources의 초상화 배열과 연결되므로 기존 번호는 유지한다.
    internal enum StagePortrait
    {
        None = -1,
        RentWorry = 0,
        Relief = 1,
        Sleepy = 2,
        Groggy = 3,
        Embarrassed = 4,
        Hopeful = 5,
        ReadingReviews = 6,
        ReviewSurprise = 7,
        ReviewProud = 8,
        Cheer = 9,
        BossCurious = 10,
        BossScheming = 11,
        Foreboding = 12,
        Reassuring = 13,
        TiredRelief = 14,
        Recalling = 15,
        Suspicious = 16,
        Worried = 17,
        ThiefAnxious = 18,
        ThiefWary = 19,
        ThiefSly = 20,
        IngredientsShock = 21,
        IngredientsThinking = 22,
        IngredientsAngry = 23,
        DeliveryQuestioning = 24,
        DeliverySuspicious = 25,
        DeliveryDetermined = 26,
        SecretaryShout = 27,
        SecretaryDefiance = 28,
        SecretaryAverted = 29,
        SecretaryStartled = 30,
        SecretaryResentful = 31,
        BossReprimand = 32,
        BossSneer = 33,
        BossAcceptsChallenge = 34,
        HostIntroduction = 35,
        HostSuspense = 36,
        HostAnnouncement = 37,
        ContestFirm = 38,
        ContestConfident = 39,
        ContestResolved = 40,
        ContestBossSneer = 41,
        ContestBossAngry = 42,
        ContestBossSpeechless = 43,
        EpilogueRelieved = 44,
        EpilogueProud = 45,
        EpiloguePeaceful = 46,
        TutorialConfident = 47,
        TutorialSurprised = 48,
    }

    internal sealed class StageDialoguePortraits : ScriptableObject
    {
        [SerializeField] Texture2D[] portraits;

        internal Texture2D Get(StagePortrait portrait)
        {
            int index = (int)portrait;
            return portraits != null && index >= 0 && index < portraits.Length ? portraits[index] : null;
        }
    }

    // 컷신이 재생 중인 대사마다 화자와 표정을 전달한다. 씬이나 진행 상태는 조회하지 않는다.
    internal sealed class StageCutsceneDialogue
    {
        readonly TutorialPortraitDialogue view;
        readonly StageDialoguePortraits portraits;

        internal StageCutsceneDialogue(Transform parent, string panelName, string dialogueName)
        {
            view = TutorialPortraitDialogue.Create(parent, panelName,
                dialogueName: dialogueName, fitAutomaticDialogue: true);
            portraits = Resources.Load<StageDialoguePortraits>("StageDialoguePortraits");
        }

        internal void Show(string line, StagePortrait portrait = StagePortrait.None, string speaker = "버거 셰프")
        {
            if (string.IsNullOrEmpty(line))
            {
                view.gameObject.SetActive(false);
                return;
            }

            view.Show(line, portraits != null ? portraits.Get(portrait) : null, speakerName: speaker);
        }
    }
}

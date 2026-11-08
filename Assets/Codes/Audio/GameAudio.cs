using System.Collections;
using System.Collections.Generic;
using CookAndRun.Progression;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Flow = CookAndRun.Progression.GameFlowController;

namespace CookAndRun.Audio
{
    /// <summary>표현 담당이 사용하는 효과음 종류. 시간·주문·재화 판정에는 사용하지 않는다.</summary>
    public enum SoundCue { Click, Cancel, Rejected, OrderPaper, Ingredient, BurgerReady, Packed, DeliverySuccess, DeliveryFailure, StageSuccess, StageFailure, GrillStart, FryerStart, Knock, Bell, Handoff, DoorClose, DrinkPickup, FoodPickup, Discard, KnockTap, OrderArrived, CookingReady, TrayPlace, FoodDeposit, BagOpen, TimeWarning, TutorialStep, DoorOpen, FootstepKitchen, FootstepOutdoor, NpcStep, Departure, MenuOpen }
    /// <summary>프론트가 실제 NPC에 맞춰 지정하는 음성. None은 NPC가 없는 현관이며 음성을 재생하지 않는다.</summary>
    public enum NpcVoice { None, Female, Male }

    /// <summary>효과음과 NPC 옹알이를 재생하는 표현 전용 관리자. 화면/씬 에셋이나 게임 상태를 만들거나 변경하지 않는다.</summary>
    [DefaultExecutionOrder(-30000)]
    public sealed class GameAudio : MonoBehaviour
    {
        const string Root = "Audio/CookAndRun/";
        static readonly string[] Files = { "01-click", "02-cancel", "03-rejected", "04-order-paper", "05-ingredient", "06-burger-ready", "07-packed", "08-delivery-success", "09-delivery-failure", "10-stage-success", "11-stage-failure", "12-grill-start", "13-fryer-start", "14-knock", "15-bell", "16-handoff", "17-door-close", "18-drink-pickup", "19-food-pickup", "20-discard", "21-knock-tap", "22-order-arrived", "23-cooking-ready", "24-tray-place", "25-food-deposit", "26-bag-open", "27-time-warning", "28-tutorial-step", "29-door-open", "30-step-kitchen", "31-step-outdoor", "32-npc-step", "33-departure", "34-menu-open" };
        static GameAudio instance;
        readonly Dictionary<SoundCue, AudioClip> clips = new Dictionary<SoundCue, AudioClip>();
        readonly HashSet<object> deliveries = new HashSet<object>();
        readonly int[] playedFrames = new int[Files.Length];
        AudioSource effects, speech;
        Flow flow;
        Object voiceOwner;
        Coroutine voiceRoutine;
        bool speechPaused;
        Selectable[] selectables = new Selectable[128];
        int queuedClickFrame = -1, feedbackFrame = -1;
        ChapterResult lastChapter;
        readonly Dictionary<SoundCue, float> nextAllowed = new Dictionary<SoundCue, float>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatic() { instance = null; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Bootstrap() { Ensure(); }
        static GameAudio Ensure()
        {
            if (instance == null && Application.isPlaying)
                instance = new GameObject("CookAndRun Audio").AddComponent<GameAudio>();
            return instance;
        }
        void Awake()
        {
            if (instance != null && instance != this) { Destroy(gameObject); return; }
            instance = this; DontDestroyOnLoad(gameObject);
            effects = Source(.7f); speech = Source(.9f);
            for (int i = 0; i < playedFrames.Length; i++) playedFrames[i] = -1;
        }
        AudioSource Source(float volume)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false; source.loop = false; source.spatialBlend = 0;
            source.ignoreListenerPause = true; source.volume = volume;
            // 자동 검증은 실제 스피커로 출력하지 않는다. 플레이어 설정/다른 BGM에는 영향 없음.
            source.mute = Application.isBatchMode;
            return source;
        }
        void OnEnable()
        {
            // 재진입 시에도 구독은 한 번. 현재 결과는 읽기만 하고 과거 종료음을 다시 재생하지 않는다.
            flow = Flow.EnsureExists(); lastChapter = flow.Session.LastResult;
            flow.ChapterEnded += OnChapterEnded; flow.RunReset += OnRunReset;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }
        void OnDisable()
        {
            if (flow != null) { flow.ChapterEnded -= OnChapterEnded; flow.RunReset -= OnRunReset; }
            SceneManager.sceneLoaded -= OnSceneLoaded;
            StopSpeech();
        }
        void OnDestroy() { if (instance == this) instance = null; }
        void OnSceneLoaded(Scene scene, LoadSceneMode mode) { StopSpeech(); }
        void OnRunReset() { nextAllowed.Clear(); deliveries.Clear(); lastChapter = null; StopSpeech(); }
        void OnChapterEnded(ChapterResult result)
        {
            if (result == null || ReferenceEquals(lastChapter, result)) return;
            lastChapter = result; StopSpeech(); effects.Stop();
            Play(result.Passed ? SoundCue.StageSuccess : SoundCue.StageFailure);
        }
        void Update()
        {
            // 활성 Selectable 목록만 사용한다. 동적 생성 버튼도 다음 입력 처리 전에 연결하며 onClick은 건드리지 않는다.
            if (selectables.Length < Selectable.allSelectableCount)
                selectables = new Selectable[Selectable.allSelectableCount + 32];
            int count = Selectable.AllSelectablesNoAlloc(selectables);
            for (int i = 0; i < count; i++)
                if (selectables[i] is Button button && !button.TryGetComponent<ButtonSound>(out _))
                    button.gameObject.AddComponent<ButtonSound>();
            System.Array.Clear(selectables, 0, count);
            if (voiceOwner == null && voiceRoutine != null) StopSpeech();
            if (voiceRoutine != null && speechPaused != (Time.timeScale <= 0)) {
                speechPaused = Time.timeScale <= 0;
                if (speechPaused) speech.Pause(); else speech.UnPause();
            }
        }
        void LateUpdate()
        {
            if (queuedClickFrame == Time.frameCount && feedbackFrame != Time.frameCount) Play(SoundCue.Click);
        }
        /// <summary>버튼 표현 담당이 유효 클릭/키보드 Submit 때 호출. 같은 프레임의 완성/거절 등 전용음이 우선하며 상태 변경 없음.</summary>
        public static void QueueClick() { var a = Ensure(); if (a != null) a.queuedClickFrame = Time.frameCount; }
        /// <summary>프론트/B: 실제 동작의 효과음 cue와 최소 재생 간격 cooldownSeconds(초)를 전달한다.
        /// 여러 기구의 동시 완료/빠른 연속 착지 소리를 합친다. 재생된 길이(초), 억제/누락은 0. 상태 복원에는 호출하지 않는다.</summary>
        public static float PlayThrottled(SoundCue cue, float cooldownSeconds = .12f)
        {
            var a = Ensure(); if (a == null) return 0;
            if (a.nextAllowed.TryGetValue(cue, out float next) && Time.unscaledTime < next) return 0;
            float duration = Play(cue);
            if (duration > 0) a.nextAllowed[cue] = Time.unscaledTime + Mathf.Max(0, cooldownSeconds);
            return duration;
        }
        /// <summary>표현 담당: 실제 이벤트에서 한 번 호출한다. 같은 프레임의 같은 효과음은 합치며 반환값은 초 단위 길이다.</summary>
        public static float Play(SoundCue cue)
        {
            var a = Ensure(); if (a == null || (int)cue < 0 || (int)cue >= Files.Length) return 0;
            if (cue == SoundCue.Cancel && a.feedbackFrame == Time.frameCount) return 0;
            if (!a.clips.TryGetValue(cue, out var clip)) { clip = Resources.Load<AudioClip>(Root + Files[(int)cue]); a.clips[cue] = clip; }
            if (clip == null) return 0;
            if (a.playedFrames[(int)cue] == Time.frameCount) return 0;
            a.playedFrames[(int)cue] = Time.frameCount;
            if (cue != SoundCue.Click && cue != SoundCue.FootstepKitchen && cue != SoundCue.FootstepOutdoor && cue != SoundCue.NpcStep) a.feedbackFrame = Time.frameCount;
            // 지속되는 치익 소리는 짧은 재료/버튼음보다 크게 들리므로 해당 두 동작만 약 7 dB 낮춘다.
            float gain = cue == SoundCue.GrillStart || cue == SoundCue.FryerStart ? .45f : 1f;
            a.effects.PlayOneShot(clip, gain); return clip.length;
        }
        /// <summary>프론트 대사 표시용. 성공 true/실패 false에 대응하는 사용자 지정 문장을 반환하며 판정은 하지 않는다.</summary>
        public static string ReactionLine(bool success) => success ? "배달의 황족이군요!!" : "지금 장난해요?!";
        /// <summary>음성 연결/검증 담당이 읽는 Resources 클립. 실제 현관 NPC의 음성을 전달한다. None/누락이면 null.</summary>
        public static AudioClip ReactionClip(NpcVoice voice, bool success)
        {
            if (voice != NpcVoice.Female && voice != NpcVoice.Male) return null;
            return Resources.Load<AudioClip>(Root + (voice == NpcVoice.Male ? "male-" : "female-") + (success ? "success" : "failure"));
        }
        /// <summary>B 표현 담당: 확정된 결과 객체별 최초 반응 시작 때 호출. 실제 NPC 성별과 연출 소유자를 전달한다.
        /// 같은 결과의 창 재열기/재활성화는 재생하지 않으며 0을 반환한다. 최초 재생은 효과음+대사 대기 길이(초)를 반환한다.
        /// OnDisable에서 StopVoice(owner)를 호출한다. 결과/시간/재화를 변경하지 않으며 재시도 결과는 새 객체로 전달한다.</summary>
        public static float PlayDelivery(object result, bool success, NpcVoice voice, Object owner)
        {
            var a = Ensure();
            if (a == null || result == null || owner == null || !a.deliveries.Add(result)) return 0;
            a.StopSpeech();
            float effectLength = Play(success ? SoundCue.DeliverySuccess : SoundCue.DeliveryFailure);
            var clip = ReactionClip(voice, success);
            if (clip == null) return effectLength;
            a.voiceOwner = owner; a.voiceRoutine = a.StartCoroutine(a.Speak(clip));
            return Mathf.Max(effectLength, .3f + clip.length);
        }
        IEnumerator Speak(AudioClip clip)
        {
            yield return new WaitForSeconds(.3f);
            if (voiceOwner == null) { voiceRoutine = null; yield break; }
            speech.clip = clip; speech.Play();
            yield return new WaitForSeconds(clip.length);
            speech.Stop(); speech.clip = null;
            voiceRoutine = null; voiceOwner = null; speechPaused = false;
        }
        /// <summary>프론트/B의 OnDisable/연출 중단에서 호출. 해당 소유자의 음성만 중단하며 다른 NPC/정산음에는 영향 없음.</summary>
        public static void StopVoice(Object owner) { if (instance != null && instance.voiceOwner == owner) instance.StopSpeech(); }
        void StopSpeech()
        {
            if (voiceRoutine != null) StopCoroutine(voiceRoutine);
            voiceRoutine = null; voiceOwner = null; speechPaused = false;
            if (speech != null) { speech.Stop(); speech.clip = null; }
        }
    }
}

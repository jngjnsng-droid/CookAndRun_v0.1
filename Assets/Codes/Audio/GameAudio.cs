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
    public enum SoundCue { Click, Cancel, Rejected, OrderPaper, Ingredient, BurgerReady, Packed, DeliverySuccess, DeliveryFailure, StageSuccess, StageFailure, GrillStart, FryerStart, Knock, Bell, Handoff, DoorClose, DrinkPickup, FoodPickup, Discard, KnockTap, OrderArrived, CookingReady, TrayPlace, FoodDeposit, BagOpen, TimeWarning, TutorialStep, DoorOpen, FootstepKitchen, FootstepOutdoor, NpcStep, Departure, MenuOpen, MainMenuHover, EffectsVolumePreview, PurchaseSuccess, TeacherApproach7, TeacherApproach5, TimeWarning30 }
    /// <summary>프론트가 실제 NPC에 맞춰 지정하는 음성. None은 NPC가 없는 현관이며 음성을 재생하지 않는다.</summary>
    public enum NpcVoice { None, Female, Male }

    /// <summary>효과음과 NPC 옹알이를 재생하는 표현 전용 관리자. 화면/씬 에셋이나 게임 상태를 만들거나 변경하지 않는다.</summary>
    [DefaultExecutionOrder(-30000)]
    public sealed class GameAudio : MonoBehaviour
    {
        const string Root = "Audio/CookAndRun/";
        static readonly string[] Files = { "01-click", "02-cancel", "03-rejected", "04-order-paper", "05-ingredient", "06-burger-ready", "07-packed", "08-delivery-success", "09-delivery-failure", "10-stage-success", "11-stage-failure", "12-grill-start", "13-fryer-start", "14-knock", "15-bell", "16-handoff", "17-door-close", "18-drink-pickup", "19-food-pickup", "20-discard", "21-knock-tap", "22-order-arrived", "23-cooking-ready", "24-tray-place", "25-food-deposit", "26-bag-open", "27-time-warning", "28-tutorial-step", "29-door-open", "30-step-kitchen", "31-step-outdoor", "32-npc-step", "33-departure", "34-menu-open", "35-main-menu-hover", "36-effects-volume-preview", "37-store-purchase-drop-coin", "38-teacher-approach", "39-teacher-approach-5s", "40-time-warning-30s" };
        static GameAudio instance;
        static bool shuttingDown;
        readonly Dictionary<SoundCue, AudioClip> clips = new Dictionary<SoundCue, AudioClip>();
        readonly HashSet<object> deliveries = new HashSet<object>();
        readonly int[] playedFrames = new int[Files.Length];
        AudioSource effects, speech, ui, footsteps, teacherWarning;
        AudioListener fallbackListener, sceneListener;
        Flow flow;
        Object voiceOwner;
        Coroutine voiceRoutine;
        bool speechPaused;
        Selectable[] selectables = new Selectable[128];
        int queuedClickFrame = -1, feedbackFrame = -1, flushedClickFrame = -1, stepSequence;
        ChapterResult lastChapter;
        readonly Dictionary<SoundCue, float> nextAllowed = new Dictionary<SoundCue, float>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatic() { instance = null; shuttingDown = false; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Bootstrap() { Ensure(); }
        static GameAudio Ensure()
        {
            if (instance == null && Application.isPlaying && !shuttingDown)
                instance = new GameObject("CookAndRun Audio").AddComponent<GameAudio>();
            return instance;
        }
        void Awake()
        {
            if (instance != null && instance != this) { Destroy(gameObject); return; }
            instance = this; DontDestroyOnLoad(gameObject);
            effects = Source(.7f); speech = Source(.9f); ui = Source(.85f); footsteps = Source(.7f);
            teacherWarning = Source(.8f);
            fallbackListener = gameObject.AddComponent<AudioListener>(); fallbackListener.enabled = false;
            // 첫 메뉴 입력부터 준비한다. BGM 소스와 분리하여 씬 전환에도 클릭을 끝까지 재생한다.
            foreach (var cue in new[] { SoundCue.Click, SoundCue.Cancel, SoundCue.Departure, SoundCue.MainMenuHover }) {
                var clip = Resources.Load<AudioClip>(Root + Files[(int)cue]);
                clips[cue] = clip; if (clip != null) clip.LoadAudioData();
            }
            for (int i = 0; i < playedFrames.Length; i++) playedFrames[i] = -1;
        }
        AudioSource Source(float volume)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false; source.loop = false; source.spatialBlend = 0;
            source.ignoreListenerPause = true; source.volume = volume;
            // 자동 검증은 실제 스피커로 출력하지 않는다. 플레이어 설정/다른 BGM에는 영향 없음.
            source.mute = Application.isBatchMode;
            SettingsAudioRouting.Register(source);
            return source;
        }
        void OnEnable()
        {
            // 재진입 시에도 구독은 한 번. 현재 결과는 읽기만 하고 과거 종료음을 다시 재생하지 않는다.
            flow = Flow.EnsureExists(); lastChapter = flow.Session.LastResult;
            flow.ChapterEnded += OnChapterEnded; flow.RunReset += OnRunReset;
            SceneManager.sceneLoaded += OnSceneLoaded;
            SceneManager.sceneUnloaded += OnSceneUnloaded;
            RefreshListener();
        }
        void OnDisable()
        {
            if (flow != null) { flow.ChapterEnded -= OnChapterEnded; flow.RunReset -= OnRunReset; }
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneUnloaded -= OnSceneUnloaded;
            if (fallbackListener != null) fallbackListener.enabled = false;
            StopSpeech(); StopTeacherWarning();
        }
        void OnDestroy() { if (instance == this) instance = null; }
        void OnApplicationQuit() { shuttingDown = true; }
        void OnSceneLoaded(Scene scene, LoadSceneMode mode) { StopSpeech(); StopTeacherWarning(); RefreshListener(); }
        void OnSceneUnloaded(Scene scene) { RefreshListener(); }
        void RefreshListener()
        {
            if (fallbackListener == null) return;
            sceneListener = null;
            foreach (var listener in FindObjectsByType<AudioListener>(FindObjectsSortMode.None))
                if (listener != fallbackListener && listener.isActiveAndEnabled) { sceneListener = listener; break; }
            // 시작 중간 씬처럼 리스너가 없는 구간만 담당한다. 팀 씬의 기존 리스너는 변경하지 않는다.
            fallbackListener.enabled = sceneListener == null;
        }
        void OnRunReset() { nextAllowed.Clear(); deliveries.Clear(); lastChapter = null; StopSpeech(); StopTeacherWarning(); }
        void OnChapterEnded(ChapterResult result)
        {
            if (result == null || ReferenceEquals(lastChapter, result)) return;
            lastChapter = result; StopSpeech(); StopTeacherWarning(); effects.Stop();
            Play(result.Passed ? SoundCue.StageSuccess : SoundCue.StageFailure);
        }
        void Update()
        {
            if (sceneListener == null || !sceneListener.isActiveAndEnabled) RefreshListener();
            // 활성 Selectable 목록만 사용한다. 기존 콜백을 보존하고 음향 콜백 하나만 입력 전에 복구한다.
            if (selectables.Length < Selectable.allSelectableCount)
                selectables = new Selectable[Selectable.allSelectableCount + 32];
            int count = Selectable.AllSelectablesNoAlloc(selectables);
            for (int i = 0; i < count; i++)
                if (selectables[i] is Button button) {
                    if (!button.TryGetComponent<ButtonSound>(out var sound)) sound = button.gameObject.AddComponent<ButtonSound>();
                    sound.RefreshBinding();
                }
            System.Array.Clear(selectables, 0, count);
            if (voiceOwner == null && voiceRoutine != null) StopSpeech();
            if (voiceRoutine != null && speechPaused != (Time.timeScale <= 0)) {
                speechPaused = Time.timeScale <= 0;
                if (speechPaused) speech.Pause(); else speech.UnPause();
            }
        }
        void LateUpdate()
        {
            // LateUpdate 이후 입력도 다음 프레임에 처리한다. 초기 씬 전환/비활성화로 예약을 잃지 않는다.
            if (queuedClickFrame <= flushedClickFrame) return;
            flushedClickFrame = queuedClickFrame;
            if (feedbackFrame != queuedClickFrame) Play(SoundCue.Click);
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
            bool isTeacherWarning = cue is SoundCue.TeacherApproach7 or SoundCue.TeacherApproach5;
            if ((isTeacherWarning || cue is SoundCue.EffectsVolumePreview or SoundCue.TimeWarning30 or SoundCue.TimeWarning) &&
                (GamePreferences.Volume("Effects") <= 0 || GamePreferences.Muted("Effects") ||
                 GamePreferences.Volume("Master") <= 0 || GamePreferences.Muted("Master"))) return 0;
            if (!a.clips.TryGetValue(cue, out var clip)) { clip = Resources.Load<AudioClip>(Root + Files[(int)cue]); a.clips[cue] = clip; }
            if (clip == null) return 0;
            if (cue != SoundCue.MainMenuHover && a.playedFrames[(int)cue] == Time.frameCount) return 0;
            a.playedFrames[(int)cue] = Time.frameCount;
            if (ReplacesClick(cue)) a.feedbackFrame = Time.frameCount;
            float gain = CueGain(cue);
            if (cue == SoundCue.Click || cue == SoundCue.Cancel || cue == SoundCue.MainMenuHover ||
                cue == SoundCue.EffectsVolumePreview) a.ui.PlayOneShot(clip, gain);
            else if (isTeacherWarning) {
                // 가까이 뛰어가 두 기준을 빠르게 지나면 뒤 경고가 앞 음성을 교체한다.
                a.teacherWarning.Stop();
                a.teacherWarning.clip = clip;
                a.teacherWarning.Play();
            }
            else if (cue == SoundCue.FootstepKitchen || cue == SoundCue.FootstepOutdoor || cue == SoundCue.NpcStep) {
                // 작은 좌우 보행 차이만 적용한다. 효과음 전체의 피치를 바꾸지 않는다.
                a.footsteps.pitch = (++a.stepSequence % 2 == 0) ? .97f : 1.03f;
                a.footsteps.PlayOneShot(clip, a.stepSequence % 2 == 0 ? .94f : 1f);
            }
            else a.effects.PlayOneShot(clip, gain);
            return clip.length;
        }
        /// <summary>학교 1인칭 화면 담당이 화면을 닫는 순간 호출한다. 인자·반환값 없음. 관리자 초기화 전에는 무시하고 선생님 전용 소스만 정지한다.</summary>
        public static void StopSchoolApproachWarning()
        {
            if (instance != null) instance.StopTeacherWarning();
        }
        void StopTeacherWarning()
        {
            if (teacherWarning == null) return;
            teacherWarning.Stop();
            teacherWarning.clip = null;
        }
        static float CueGain(SoundCue cue) => cue switch
        {
            // BGM과 겹치기 쉬운 입력·상태 확인음만 개별 보정한다. 믹서의 사용자 음량은 그대로 적용된다.
            SoundCue.Click or SoundCue.Cancel => 1.7f,
            SoundCue.MainMenuHover => 1.6f,
            SoundCue.MenuOpen or SoundCue.OrderPaper => 1.35f,
            SoundCue.CookingReady => 1.45f,
            SoundCue.Packed => 1.4f,
            SoundCue.Handoff => 1.2f,
            // 지속되는 치익 소리는 짧은 완료음을 덮기 쉬워 약 7 dB 낮게 재생한다.
            SoundCue.GrillStart or SoundCue.FryerStart => .45f,
            _ => 1f
        };
        static bool ReplacesClick(SoundCue cue)
        {
            // 조리 완료·주문 도착·시계·이동·재료 착지는 독립 이벤트이며 같은 순간의 버튼음을 가로채지 않는다.
            switch (cue) {
                case SoundCue.Cancel: case SoundCue.Rejected: case SoundCue.OrderPaper:
                case SoundCue.BurgerReady: case SoundCue.Packed: case SoundCue.GrillStart: case SoundCue.FryerStart:
                case SoundCue.Knock: case SoundCue.Bell: case SoundCue.DrinkPickup: case SoundCue.FoodPickup:
                case SoundCue.Discard: case SoundCue.KnockTap: case SoundCue.TrayPlace: case SoundCue.FoodDeposit:
                case SoundCue.BagOpen: case SoundCue.MenuOpen: case SoundCue.PurchaseSuccess: return true;
                default: return false;
            }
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
        /// <summary>프론트 대사 연출 담당이 문장 시작마다 한 번 호출한다. clip은 음성 클립, owner는 연출 컴포넌트다.
        /// 반환값은 재생 길이(초)이며 누락 시 0이다. OnDisable/중단 때 StopVoice(owner)로 해제한다.
        /// 공통 일시정지·시스템 메뉴에 맞춰 재생을 정지/재개하며 게임 상태는 변경하지 않는다.</summary>
        public static float PlayVoice(AudioClip clip,Object owner)
        {
            var audio=Ensure();
            if(audio==null || clip==null || owner==null)return 0;
            audio.StopSpeech();audio.voiceOwner=owner;
            audio.voiceRoutine=audio.StartCoroutine(audio.Speak(clip,0));
            return clip.length;
        }
        IEnumerator Speak(AudioClip clip,float delay=.3f)
        {
            if(delay>0)yield return new WaitForSeconds(delay);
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

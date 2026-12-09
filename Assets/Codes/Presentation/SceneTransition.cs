using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using CookAndRun.Audio;
using CookAndRun.Progression;

namespace CookAndRun.Presentation
{
    /// <summary>프론트 전용 공통 전환. 로딩 표시와 화면 전환의 음악을 담당한다.</summary>
    public sealed class SceneTransition : MonoBehaviour
    {
        private const float PreparationEntryGain = .18f;
        private const float PreparationTailSeconds = .18f;
        private static SceneTransition instance;
        private LoadingAnimation config;
        private CanvasGroup group;
        private Image character;
        private Text loadingLabel;
        private Sprite[] frames;
        private Material characterMaterial;
        private bool busy;
        private float animationStart;
        private int token;
        private bool holding;
        private bool holdSceneMusic;
        private readonly List<AudioSource> heldMusic = new List<AudioSource>();
        private float musicGain = 1f;
        private Coroutine musicFadeIn;
        /// <summary>주방 오프닝 프론트가 읽는 밝아지는 연출 시작 여부. false면 검정 로딩 화면이 아직 가려진 상태다.</summary>
        public static bool IsKitchenRevealActive { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            GameplayLoadingBridge.SceneLoader = Load;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            bool holdingMusic = instance != null && instance.holdSceneMusic;
            bool kitchen = GameplayLoadingBridge.IsKitchenScene(scene.name);
            if (!holdingMusic && !kitchen) return;
            // 준비용 중간 씬에 곡이 있어도 최종 씬의 곡만 로딩 종료 때 시작한다.
            if (holdingMusic) instance.heldMusic.Clear();
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var source in root.GetComponentsInChildren<AudioSource>())
                {
                    if (!source.isActiveAndEnabled || source.clip == null || !SettingsAudioRouting.IsMusic(source)) continue;
                    bool kitchenPlayer = kitchen && source.name == "BGMPlayer" && source.clip.name == "KitchenBGM";
                    if (holdingMusic && (kitchenPlayer || source.playOnAwake || source.isPlaying))
                    {
                        SettingsAudioRouting.Register(source, music: true);
                        source.Stop();
                        instance.heldMusic.Add(source);
                    }
                    else if (kitchenPlayer && !source.isPlaying)
                    {
                        SettingsAudioRouting.Register(source, music: true);
                        source.Play();
                    }
                }
            }
        }

        private static bool ShowsKitchenPreparation(string sceneName) =>
            sceneName == "Kitchen" || sceneName.EndsWith("_Start", StringComparison.Ordinal);

        private void SetMusicGain(float gain)
        {
            musicGain = gain;
            SettingsAudioRouting.SetMusicTransitionGain(gain);
        }

        private void StartHeldMusic()
        {
            holdSceneMusic = false;
            foreach (var source in heldMusic)
            {
                if (source == null || !source.isActiveAndEnabled) continue;
                source.Play();
            }
            heldMusic.Clear();
        }

        private void StopMusicFade()
        {
            if (musicFadeIn == null) return;
            StopCoroutine(musicFadeIn);
            musicFadeIn = null;
        }

        // 전환 캔버스를 직접 사용하는 오프닝·엔딩도 같은 Music 채널을 사용한다.
        internal static void CoverMusic(float progress)
        {
            Install();
            instance.StopMusicFade();
            instance.holdSceneMusic = true;
            instance.SetMusicGain(Mathf.Min(instance.musicGain, 1f - Mathf.Clamp01(progress)));
        }

        internal static void RevealCoveredMusic()
        {
            if (instance != null && !instance.busy && instance.holdSceneMusic)
                instance.FinishMusicTransition(.6f);
        }

        private void FinishMusicTransition(float seconds)
        {
            StartHeldMusic();
            musicFadeIn = StartCoroutine(FadeInMusic(seconds));
        }

        private IEnumerator FadeInMusic(float seconds)
        {
            float started = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - started < seconds)
            {
                SetMusicGain(Mathf.SmoothStep(0f, 1f, (Time.realtimeSinceStartup - started) / seconds));
                yield return null;
            }
            SetMusicGain(1f);
            musicFadeIn = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if(instance!=null)return;
            var root=new GameObject("SceneTransition");DontDestroyOnLoad(root);
            instance=root.AddComponent<SceneTransition>();
        }

        /// <summary>엔딩 프론트가 마지막 암전 뒤 호출한다. 결과 확정 콜백을 검정 화면 아래 실행하고
        /// 엔딩 복귀 중에는 검정을 유지하고 선택 화면만 밝힌다. 그 외에는 0.7초 동안 밝힌다. 시간/재화는 콜백의 A 요청으로만 변경한다. 중복 전환은 완료까지 기다린다.</summary>
        public static IEnumerator RevealResult(Action complete)
        {
            Install();
            while(instance.busy)yield return null;
            yield return instance.StartCoroutine(instance.ResultTransition(complete,false));
        }
        IEnumerator ResultTransition(Action complete,bool fadeOut)
        {
            busy=true;GameplayLoadingBridge.IsTransitionActive=true;
            try
            {
                EnsureView();character.color=Color.clear;loadingLabel.gameObject.SetActive(false);group.blocksRaycasts=true;
                StopMusicFade();
                holdSceneMusic = true;
                if(fadeOut)yield return Fade(0,1,.7f,true,musicTarget:0f);
                SetMusicGain(0f);
                group.alpha=1;
                complete?.Invoke();
                // 기존 엔딩 오브젝트 파괴와 결과 UI 갱신을 검정 아래에서 마친다.
                yield return null;
                if(!GameplayLoadingBridge.IsReturningFromEnding)yield return Fade(1,0,.7f,true);
            }
            finally
            {
                bool staysCovered = GameplayLoadingBridge.IsReturningFromEnding;
                group.alpha=staysCovered?1:0;group.blocksRaycasts=staysCovered;
                if (!staysCovered) FinishMusicTransition(.7f);
                GameplayLoadingBridge.IsTransitionActive=false;busy=false;
            }
        }

        private static IEnumerator Load(string sceneName)
        {
            if (instance == null)
            {
                var root = new GameObject("SceneTransition");
                DontDestroyOnLoad(root);
                instance = root.AddComponent<SceneTransition>();
            }
            // 씬에 속한 호출자가 파괴되어도 전환은 영속 오브젝트에서 끝까지 실행한다.
            if (instance.busy) yield break;
            yield return instance.StartCoroutine(instance.Run(sceneName));
        }

        private IEnumerator Run(string sceneName)
        {
            busy = true;
            bool studioOpening = sceneName == "Stage5_Kitchen" && SceneManager.GetActiveScene().name == "Stage5_Start";
            // 엔딩은 자체 암전 아래 주방을 준비하므로 오토바이 로딩 연출을 겹치지 않는다.
            bool endingKitchen = GameplayLoadingBridge.IsEndingPending && sceneName == "Kitchen";
            bool skip = endingKitchen || sceneName == "Making_Burger" || SceneManager.GetActiveScene().name == "Making_Burger" ||
                (sceneName == "Stage4_Delivery" && SceneManager.GetActiveScene().name == "Practice") || studioOpening;
            bool endingReturn=GameplayLoadingBridge.IsReturningFromEnding && sceneName=="Stage_Select";
            bool startingTutorial = sceneName == "Stage1_Start";
            bool showsLoading = !skip && !endingReturn;
            bool preparesKitchen = showsLoading && ShowsKitchenPreparation(sceneName);
            bool usesMusicTransition = showsLoading || studioOpening || endingKitchen || endingReturn;
            AudioSource[] outgoingMusic = usesMusicTransition ? Array.FindAll(
                FindObjectsByType<AudioSource>(FindObjectsSortMode.None),
                source => source.isPlaying && SettingsAudioRouting.IsMusic(source)) : Array.Empty<AudioSource>();
            if (usesMusicTransition)
            {
                StopMusicFade();
                holdSceneMusic = true;
            }
            bool revealed = false;
            float fade = .6f;
            GameplayLoadingBridge.RunReset += RenewLoading;
            RenewLoading();
            GameplayLoadingBridge.IsTransitionActive = true;
            try
            {
                if (!skip) EnsureView();
                // 대결 대화 뒤 걷기의 암전을 이어받는다. 오토바이/문구/출발음과 최소 로딩 대기는 생략한다.
                if (studioOpening)
                {
                    EnsureView();group.alpha=1;group.blocksRaycasts=true;
                    character.color=Color.clear;loadingLabel.gameObject.SetActive(false);
                }
                float started = Time.realtimeSinceStartup;
                animationStart = started;
                if (config != null) fade = Mathf.Max(.01f, config.fadeSeconds);
                bool fadesPreparationMusic = preparesKitchen && outgoingMusic.Length > 0;
                float preparationTail = Mathf.Min(PreparationTailSeconds, fade * .3f);
                float preparationEntryGain = musicGain * PreparationEntryGain;
                float revealFade = startingTutorial ? 3f : CookAndRun.Progression.GameplayLoadingBridge.IsKitchenScene(sceneName) ? 2f : fade;
                if(endingReturn) {group.alpha=1;group.blocksRaycasts=true;character.color=Color.clear;loadingLabel.gameObject.SetActive(false);}
                if (showsLoading)
                {
                    loadingLabel.text = preparesKitchen ? "주방 준비 중…" :
                        sceneName == "Stage2_Delivery" ? "학교로 이동 중…" : "불러오는 중…";
                    loadingLabel.gameObject.SetActive(false);
                    group.blocksRaycasts = true;
                    if (startingTutorial)
                    {
                        // 시작 메뉴를 2초 동안 검게 덮고 새 씬 준비가 끝나면 오토바이를 표시한다.
                        character.color = Color.clear;
                        yield return Fade(0, 1, 2f, true, musicTarget: fadesPreparationMusic ? preparationEntryGain : (float?)null);
                        character.color = Color.white;
                    }
                    else
                    {
                        if (fadesPreparationMusic)
                            yield return Fade(group.alpha, group.alpha, fade - preparationTail, true, musicTarget: preparationEntryGain);
                        if (!preparesKitchen && outgoingMusic.Length > 0 && musicGain > 0f)
                        {
                            character.color = Color.clear;
                            yield return Fade(group.alpha, 1, fade, true, musicTarget: 0f);
                        }
                        group.alpha = 1;
                        character.color = Color.white;
                    }
                    if (preparesKitchen)
                    {
                        loadingLabel.gameObject.SetActive(true);
                        // 문구가 보이면 이전 곡의 짧은 페이드를 끝내고 무음에서 씬을 교체한다.
                        if (fadesPreparationMusic) yield return Fade(1, 1, preparationTail, true, musicTarget: 0f);
                    }
                    SetMusicGain(0f);
                    if (!preparesKitchen) loadingLabel.gameObject.SetActive(true);
                    // 비동기 로드를 시작하기 전에 실제 로딩 화면을 한 프레임 그린다.
                    yield return null;
                }
                if (usesMusicTransition && !showsLoading) SetMusicGain(0f);
                var operation = SceneManager.LoadSceneAsync(sceneName);
                if (operation == null) throw new InvalidOperationException("씬 로드 요청 실패: " + sceneName);
                while (!operation.isDone) yield return null;
                // 시작 씬을 거쳐 주방까지 같은 로딩 화면을 유지한다.
                if (sceneName == "Stage1_Start" || sceneName == "Stage2_Start" || sceneName == "Stage4_Start")
                {
                    sceneName = "Kitchen";
                    operation = SceneManager.LoadSceneAsync(sceneName);
                    if (operation == null) throw new InvalidOperationException("씬 로드 요청 실패: " + sceneName);
                    while (!operation.isDone) yield return null;
                }
                foreach (var source in outgoingMusic)
                    if (source != null) source.Stop();
                // 주방 오프닝의 카메라/화면 초기화가 검정 배경 아래에서 끝나도록 기다린다.
                yield return null;
                if(studioOpening)yield return Fade(1,0,.35f,true);
                if(endingReturn)yield return Fade(1,0,.7f,true);
                if (showsLoading)
                {
                    // 씬 로드 직전의 짧은 출발음은 로딩 정체/리스너 교체 중 끝날 수 있다.
                    // 새 씬이 준비된 프레임부터 오토바이 동작과 소리를 함께 시작하고 끝까지 보여 준다.
                    character.color = Color.white;
                    animationStart = Time.realtimeSinceStartup;
                    float departureSeconds = CookAndRun.Audio.GameAudio.Play(CookAndRun.Audio.SoundCue.Departure);
                    float total = config == null ? 3f : Mathf.Max(fade * 2, config.totalSeconds);
                    while (Time.realtimeSinceStartup - started < total - revealFade) yield return null;
                    // 로딩이 빨라도 오토바이가 적어도 한 번은 움직이게 한다.
                    float visibleSeconds = startingTutorial ? Mathf.Max(1f, departureSeconds) : departureSeconds;
                    while (Time.realtimeSinceStartup - animationStart < visibleSeconds) yield return null;
                    if (CookAndRun.Progression.GameplayLoadingBridge.IsKitchenScene(sceneName))
                    {
                        // 오토바이만 먼저 지운다. 검정 배경은 완전히 불투명하게 유지한다.
                        float fadeStarted = Time.realtimeSinceStartup;
                        float actorFade = startingTutorial ? .25f : fade;
                        while (Time.realtimeSinceStartup - fadeStarted < actorFade)
                        {
                            character.color = new Color(1, 1, 1,
                                1 - Mathf.Clamp01((Time.realtimeSinceStartup - fadeStarted) / actorFade));
                            yield return null;
                        }
                        character.color = new Color(1, 1, 1, 0);
                        loadingLabel.gameObject.SetActive(false);
                        // 완전한 검정 프레임을 표시한 뒤 주방을 서서히 밝힌다.
                        yield return null;
                        IsKitchenRevealActive = true;
                        // 1번 고지서는 완전히 보이는 첫 컷부터 도장까지 약 1초로 맞춘다.
                        if (sceneName == "Kitchen" && GameplayLoadingBridge.IsStage1OpeningPending)
                            group.alpha = 0;
                        else
                            yield return Fade(1, 0, revealFade, startingTutorial);
                    }
                    else yield return Fade(1, 0, fade);
                }
                revealed = true;
            }
            finally
            {
                IsKitchenRevealActive = false;
                if (group != null)
                {
                    group.alpha = 0;
                    group.blocksRaycasts = false;
                    if (preparesKitchen) loadingLabel.gameObject.SetActive(false);
                }
                // 1~3번 엔딩 주방은 자체 암전이 끝날 때 재생을 시작한다.
                if (usesMusicTransition && (!endingKitchen || !revealed))
                    FinishMusicTransition(fade);
                GameplayLoadingBridge.IsTransitionActive = false;
                GameplayLoadingBridge.RunReset -= RenewLoading;
                if (holding) GameplayLoadingBridge.End(token);
                holding = false;
                busy = false;
            }
        }

        private void RenewLoading()
        {
            // 새 회차로 바뀌면 이전 토큰은 무효다. 현재 회차에 잠금을 다시 잡는다.
            token = GameplayLoadingBridge.Begin();
            holding = true;
        }

        private void EnsureView()
        {
            if (group != null) return;
            config = Resources.Load<LoadingAnimation>("LoadingAnimation");
            var canvasObject = new GameObject("LoadingCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup));
            canvasObject.transform.SetParent(transform, false);
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32767;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            group = canvasObject.GetComponent<CanvasGroup>();
            group.alpha = 0;
            var background = new GameObject("Black", typeof(RectTransform), typeof(Image));
            background.transform.SetParent(canvasObject.transform, false);
            var rect = (RectTransform)background.transform;
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            background.GetComponent<Image>().color = Color.black;
            var actor = new GameObject("LoadingCharacter", typeof(RectTransform), typeof(Image));
            actor.transform.SetParent(canvasObject.transform, false);
            ((RectTransform)actor.transform).sizeDelta = config == null ? new Vector2(340, 340) : config.displaySize;
            character = actor.GetComponent<Image>();
            character.preserveAspect = true;
            character.raycastTarget = false;
            var labelObject=new GameObject("LoadingStatus",typeof(RectTransform),typeof(Text));
            labelObject.transform.SetParent(canvasObject.transform,false);
            var labelRect=(RectTransform)labelObject.transform;labelRect.sizeDelta=new Vector2(900,70);labelRect.anchoredPosition=new Vector2(0,-230);
            loadingLabel=labelObject.GetComponent<Text>();loadingLabel.font=CookAndRun.Delivery.DeliveryReadableStyle.GameFont;
            loadingLabel.fontSize=32;loadingLabel.alignment=TextAnchor.MiddleCenter;loadingLabel.color=Color.white;loadingLabel.raycastTarget=false;
            var silhouetteShader = Resources.Load<Shader>("LoadingSilhouette");
            if (silhouetteShader != null)
            {
                characterMaterial = new Material(silhouetteShader);
                character.material = characterMaterial;
            }
            if (config == null || config.sheet == null)
            {
                Debug.LogWarning("LoadingAnimation 시트가 없어 검은 페이드만 재생합니다.");
                character.enabled = false;
                return;
            }
            int columns = Mathf.Max(1, config.columns), rows = Mathf.Max(1, config.rows);
            frames = new Sprite[columns * rows];
            float width = config.sheet.width / (float)columns, height = config.sheet.height / (float)rows;
            // 자동 Slice의 작은 파편 대신 원본의 4열×2행을 좌상단부터 사용한다.
            for (int i = 0; i < frames.Length; i++)
                frames[i] = Sprite.Create(config.sheet, new Rect((i % columns) * width,
                    (rows - 1 - i / columns) * height, width, height), new Vector2(0.5f, 0.5f), 100);
            character.sprite = frames[0];
        }

        private void Update()
        {
            if(!busy && GameplayLoadingBridge.IsGenericEndingPending && !GameplayLoadingBridge.IsStage5EndingPending && !GameplayLoadingBridge.IsStage4EndingPending && !GameplayLoadingBridge.IsSceneLoading)
            {
                int runId=GameplayLoadingBridge.GenericEndingToken;
                StartCoroutine(ResultTransition(()=>GameplayLoadingBridge.CompleteGenericEnding(runId),true));
            }
            if (!busy || character == null || frames == null) return;
            int index = (int)((Time.realtimeSinceStartup - animationStart) * Mathf.Max(1, config.framesPerSecond)) % frames.Length;
            character.sprite = frames[index];
        }

        private IEnumerator Fade(float from, float to, float seconds, bool ease = false, float? musicTarget = null)
        {
            group.blocksRaycasts = true;
            float started = Time.realtimeSinceStartup;
            float initialMusicGain = musicGain;
            while (Time.realtimeSinceStartup - started < seconds)
            {
                float progress = Mathf.Clamp01((Time.realtimeSinceStartup - started) / seconds);
                if (ease) progress = Mathf.SmoothStep(0f, 1f, progress);
                group.alpha = Mathf.Lerp(from, to, progress);
                if (musicTarget.HasValue) SetMusicGain(Mathf.Lerp(initialMusicGain, musicTarget.Value, progress));
                yield return null;
            }
            group.alpha = to;
            if (musicTarget.HasValue) SetMusicGain(musicTarget.Value);
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
            if (musicGain < 1f) SetMusicGain(1f);
            if (characterMaterial != null) Destroy(characterMaterial);
            if (frames != null) foreach (var frame in frames) if (frame != null) Destroy(frame);
        }
    }
}

using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using CookAndRun.Progression;

namespace CookAndRun.Presentation
{
    /// <summary>프론트 전용 공통 전환. 기존 씬/Canvas/스프라이트 임포트 설정은 변경하지 않는다.</summary>
    public sealed class SceneTransition : MonoBehaviour
    {
        private static SceneTransition instance;
        private LoadingAnimation config;
        private CanvasGroup group;
        private Image character;
        private Sprite[] frames;
        private bool busy;
        private float animationStart;
        private int token;
        private bool holding;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            GameplayLoadingBridge.SceneLoader = Load;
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
            // 시작 준비 씬은 연출 없이 연결하고, Kitchen 진입 때 로딩 화면을 한 번만 재생한다.
            bool skip = sceneName == "Stage1_Start" || sceneName == "Making_Burger" ||
                SceneManager.GetActiveScene().name == "Making_Burger";
            GameplayLoadingBridge.RunReset += RenewLoading;
            RenewLoading();
            GameplayLoadingBridge.IsTransitionActive = true;
            try
            {
                if (!skip) EnsureView();
                if (!skip) character.color = Color.white;
                float started = Time.realtimeSinceStartup;
                animationStart = started;
                float fade = config == null ? 0.6f : Mathf.Max(0.01f, config.fadeSeconds);
                if (!skip) yield return Fade(0, 1, fade);
                var operation = SceneManager.LoadSceneAsync(sceneName);
                if (operation == null) throw new InvalidOperationException("씬 로드 요청 실패: " + sceneName);
                while (!operation.isDone) yield return null;
                // 새 씬 Start에서 초기화되는 회차와 로딩 잠금을 반영한다.
                yield return null;
                if (!skip)
                {
                    float total = config == null ? 3f : Mathf.Max(fade * 2, config.totalSeconds);
                    while (Time.realtimeSinceStartup - started < total - fade) yield return null;
                    if (sceneName == "Kitchen")
                    {
                        // 오토바이만 먼저 지운다. 검정 배경은 완전히 불투명하게 유지한다.
                        float fadeStarted = Time.realtimeSinceStartup;
                        while (Time.realtimeSinceStartup - fadeStarted < fade)
                        {
                            character.color = new Color(1, 1, 1,
                                1 - Mathf.Clamp01((Time.realtimeSinceStartup - fadeStarted) / fade));
                            yield return null;
                        }
                        character.color = new Color(1, 1, 1, 0);
                        // 완전한 검정 프레임을 표시한 뒤 주방을 2초 동안 밝힌다.
                        yield return null;
                        yield return Fade(1, 0, 2f);
                    }
                    else yield return Fade(1, 0, fade);
                }
            }
            finally
            {
                if (group != null) { group.alpha = 0; group.blocksRaycasts = false; }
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
            if (!busy || character == null || frames == null) return;
            int index = (int)((Time.realtimeSinceStartup - animationStart) * Mathf.Max(1, config.framesPerSecond)) % frames.Length;
            character.sprite = frames[index];
        }

        private IEnumerator Fade(float from, float to, float seconds)
        {
            group.blocksRaycasts = true;
            float started = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - started < seconds)
            {
                group.alpha = Mathf.Lerp(from, to, (Time.realtimeSinceStartup - started) / seconds);
                yield return null;
            }
            group.alpha = to;
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
            if (frames != null) foreach (var frame in frames) if (frame != null) Destroy(frame);
        }
    }
}

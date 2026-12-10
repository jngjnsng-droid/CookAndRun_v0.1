using System.Collections;
using System.Collections.Generic;
using CookAndRun.Progression;
using CookAndRun.Cooking;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CookAndRun.Presentation
{
    /// <summary>전역 ESC 메뉴 프론트. 시간/진행 요청은 A 브리지를 통하고 저장된 프리팹만 표시한다.</summary>
    [DefaultExecutionOrder(-1000)]
    public sealed class GlobalPauseMenu : MonoBehaviour
    {
        public GameObject panel, choices, settingsPanel;
        public RawImage background;
        public Material blurMaterial;
        public Slider volume;
        public Toggle fullscreen;
        static GlobalPauseMenu instance;
        RenderTexture blurred, intermediate;
        Material ownedBlur;
        bool opening;
        bool settingsOpenedDirectly;
        EnvironmentSettingsView settingsView;
        int controlsViewedRun = -1;
        internal static bool TutorialControlsViewed =>
            instance != null && GameplayLoadingBridge.IsTutorialMode &&
            instance.controlsViewedRun == GameplayLoadingBridge.BusinessFlow.Session.RunId;
        internal static void RecordTutorialControlsViewed()
        {
            if (instance != null && GameplayLoadingBridge.IsTutorialMode)
                instance.controlsViewedRun = GameplayLoadingBridge.BusinessFlow.Session.RunId;
        }
        const string FullscreenKey = "CookAndRun.Fullscreen";
        int operation;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatic() { instance = null; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Bootstrap()
        {
            var prefab = Resources.Load<GlobalPauseMenu>("GlobalPauseMenu");
            if (prefab != null) Instantiate(prefab);
        }
        void Awake()
        {
            if (instance != null) { Destroy(gameObject); return; }
            instance = this; DontDestroyOnLoad(gameObject);
            panel.SetActive(false); SceneManager.sceneLoaded += Loaded;
            if (blurMaterial != null) ownedBlur = new Material(blurMaterial);
            bool useFullscreen = PlayerPrefs.GetInt(FullscreenKey, Screen.fullScreen ? 1 : 0) != 0;
            fullscreen.SetIsOnWithoutNotify(useFullscreen);
            if (!Application.isEditor && Screen.fullScreen != useFullscreen) Screen.fullScreen = useFullscreen;
            settingsView = settingsPanel.AddComponent<EnvironmentSettingsView>();
            settingsView.Initialize(this);
            fullscreen.onValueChanged.AddListener(value => {
                PlayerPrefs.SetInt(FullscreenKey, value ? 1 : 0);
                if (!Application.isEditor) Screen.fullScreen = value;
            });
            EnsureMenuChoices();
        }
        void EnsureMenuChoices()
        {
            if (choices == null) return;
            var directButtons = new List<Button>();
            foreach (var button in choices.GetComponentsInChildren<Button>(true))
            {
                if (button.transform.parent == choices.transform) directButtons.Add(button);
            }
            string[] labels = { "게임 재개", "스테이지 재도전", "스테이지 선택", "환경설정", "메인메뉴", "게임 종료" };
            System.Action[] actions = { ResumeGame, RetryCurrentStage, SelectStage, OpenSettings, MainMenu, QuitGame };
            for (int i = 0; i < labels.Length; i++)
            {
                Button button = null;
                foreach (var candidate in directButtons)
                {
                    if (candidate.name == "PauseChoice" + i)
                    {
                        button = candidate;
                        break;
                    }
                }
                if (button == null)
                {
                    var template = directButtons.Count > 0 ? directButtons[0] : null;
                    if (template == null) return;
                    button = Instantiate(template, choices.transform);
                    button.name = "PauseChoice" + i;
                    button.transform.SetSiblingIndex(i);
                    var label = button.GetComponentInChildren<Text>();
                    if (label != null)
                    {
                        label.text = labels[i];
                    }
                }
                var rect = button.GetComponent<RectTransform>();
                if (rect != null)
                {
                    rect.anchorMin = new Vector2(0.5f, 0.5f);
                    rect.anchorMax = new Vector2(0.5f, 0.5f);
                    rect.anchoredPosition = new Vector2(0f, 145f - i * 78f);
                    rect.sizeDelta = new Vector2(444f, 68f);
                }
                // 프리팹에 저장된 예전 메뉴 순서의 콜백까지 교체한다.
                button.onClick = new Button.ButtonClickedEvent();
                var action = actions[i];
                button.onClick.AddListener(() => action.Invoke());
                var buttonText = button.GetComponentInChildren<Text>();
                if (buttonText != null) buttonText.text = labels[i];
            }
            var keep = new List<Transform>();
            for (int i = 0; i < labels.Length; i++)
            {
                var target = choices.transform.Find("PauseChoice" + i);
                if (target != null) keep.Add(target);
            }
            foreach (Transform child in choices.transform)
            {
                if (child.name.StartsWith("PauseChoice") && !keep.Contains(child)) DestroyImmediate(child.gameObject);
            }
        }
        void LateUpdate()
        {
            if (!choices.activeInHierarchy) return;
            var menu = (RectTransform)choices.transform;
            var available = ((RectTransform)panel.transform).rect.size - Vector2.one * 32;
            float scale = Mathf.Clamp(Mathf.Min(available.x / menu.rect.width, available.y / menu.rect.height), .1f, 1);
            menu.localScale = Vector3.one * scale;
        }
        void Loaded(Scene scene, LoadSceneMode mode) { if (mode == LoadSceneMode.Single && (settingsOpenedDirectly || GameplayLoadingBridge.IsSystemMenuOpen || opening)) ResumeGame(); }
        void Update()
        {
            if (settingsView != null && settingsView.HandleBindingInput())
            {
                if (Keyboard.current?.escapeKey.wasPressedThisFrame == true) GameplayLoadingBridge.ConsumePauseShortcut();
                return;
            }
            if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame || GameplayLoadingBridge.PauseShortcutConsumedThisFrame) return;
            if (settingsOpenedDirectly) { GameplayLoadingBridge.ConsumePauseShortcut(); CloseSettings(); return; }
            if (!GameplayLoadingBridge.IsSystemMenuOpen && !opening && !CanOpenInGameplay())
                return; // 조립/배달 모달이 입력을 소유하면 자체 ESC 닫기 처리를 보존한다.
            GameplayLoadingBridge.ConsumePauseShortcut();
            if (GameplayLoadingBridge.IsSystemMenuOpen && settingsPanel.activeSelf && panel.activeSelf) CloseSettings();
            else if (GameplayLoadingBridge.IsSystemMenuOpen || opening) ResumeGame();
            else OpenMenu();
        }
        private static bool CanOpenInGameplay()
        {
            string scene = SceneManager.GetActiveScene().name;
            return (GameplayLoadingBridge.IsKitchenScene(scene) || GameplayLoadingBridge.IsDeliveryScene(scene)) && !BurgerAssemblyOverlay.BlocksKitchenInput &&
                GameplayLoadingBridge.CanOpenSystemMenu;
        }
        /// <summary>프론트 ESC/일시정지 버튼 요청. 주방과 튜토리얼·모든 배달/연습 맵에서 열며 조립/로딩 중에는 무시한다.
        /// 인자·반환값 없음. 실제 정지는 A가 처리하며 화면은 시간을 직접 변경하지 않는다.</summary>
        public void OpenMenu()
        {
            if (!CanOpenInGameplay() || opening || GameplayLoadingBridge.IsSystemMenuOpen || !GameplayLoadingBridge.SetSystemMenuOpen(true)) return;
            CookAndRun.Audio.GameAudio.Play(CookAndRun.Audio.SoundCue.MenuOpen);
            background.color = Color.white;
            background.raycastTarget = true;
            background.enabled = true;
            opening = true; int request = ++operation;
            StartCoroutine(CaptureAndShow(request));
        }
        IEnumerator CaptureAndShow(int request)
        {
            // 메뉴를 제외한 마지막 게임 프레임(Overlay UI 포함)을 캡처한다.
            if (Application.isBatchMode) yield return null;
            else yield return new WaitForEndOfFrame();
            if (request != operation || !GameplayLoadingBridge.IsSystemMenuOpen) yield break;
            Texture2D capture = null;
            try { capture = PauseBackgroundCapture.Capture(); }
            catch (System.Exception error) { Debug.LogWarning("일시정지 배경 캡처 실패: " + error.Message); }
            if (capture != null)
            {
                ReleaseTextures();
                int w = Mathf.Max(16, capture.width / 2), h = Mathf.Max(16, capture.height / 2);
                blurred = new RenderTexture(w, h, 0) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
                intermediate = new RenderTexture(w, h, 0) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
                Graphics.Blit(capture, blurred);
                if (ownedBlur != null) for (int i = 0; i < 6; i++)
                {
                    ownedBlur.SetVector("_Direction", new Vector4(1,0,0,0)); Graphics.Blit(blurred, intermediate, ownedBlur);
                    ownedBlur.SetVector("_Direction", new Vector4(0,1,0,0)); Graphics.Blit(intermediate, blurred, ownedBlur);
                }
                background.texture = blurred; Destroy(capture);
            }
            choices.SetActive(true); settingsPanel.SetActive(false); panel.SetActive(true); opening = false;
        }
        /// <summary>프론트 게임 재개 버튼/ESC. 캡처 대기 중 취소도 가능하며 원래 정지 상태를 A가 복원한다.</summary>
        public void ResumeGame()
        {
            if (GameplayLoadingBridge.IsSystemMenuOpen) CookAndRun.Audio.GameAudio.Play(CookAndRun.Audio.SoundCue.Cancel);
            operation++; opening = false; settingsOpenedDirectly = false; panel.SetActive(false);
            if (GameplayLoadingBridge.IsSystemMenuOpen) GameplayLoadingBridge.SetSystemMenuOpen(false);
            PlayerPrefs.Save();
        }
        /// <summary>프론트 현재 스테이지 재도전 버튼. 실패/진행 중인 스테이지를 다시 시작하고 메뉴와 시간 잠금을 모두 닫는다.</summary>
        public void RetryCurrentStage()
        {
            if (opening || !GameplayLoadingBridge.IsSystemMenuOpen) return;
            ResumeGame();
            GameplayLoadingBridge.RetryCurrentStage();
        }
        /// <summary>프론트 스테이지 선택 버튼. 메뉴를 닫고 A의 선택 화면 이동을 요청한다.</summary>
        public void SelectStage() { ResumeGame(); GameplayLoadingBridge.ReturnToStageSelection(); }
        /// <summary>메인플레이 환경설정 버튼 담당. 씬 이동 없이 같은 설정 창을 연다. 인자/반환 없음.
        /// 로딩/중복 요청은 무시하고 닫을 때 원래 메인 화면으로 돌아온다. 게임 세션/시간을 변경하지 않는다.</summary>
        public static void OpenMainMenuSettings()
        {
            if (instance == null || instance.panel.activeSelf || GameplayLoadingBridge.IsSceneSwitching) return;
            instance.ShowDirectSettings();
        }
        void ShowDirectSettings()
        {
            settingsOpenedDirectly = true;
            background.texture = null;
            background.enabled = true;
            background.color = Color.clear;
            background.raycastTarget = true;
            choices.SetActive(false);
            settingsPanel.SetActive(true);
            panel.SetActive(true);
            CookAndRun.Audio.GameAudio.Play(CookAndRun.Audio.SoundCue.MenuOpen);
        }
        /// <summary>프론트 환경설정 버튼. 게임 정지를 유지한 채 음량/전체 화면 설정을 표시한다.</summary>
        public void OpenSettings() { if(!panel.activeSelf || settingsPanel.activeSelf)return;choices.SetActive(false);settingsPanel.SetActive(true);CookAndRun.Audio.GameAudio.Play(CookAndRun.Audio.SoundCue.MenuOpen); }
        /// <summary>프론트 설정 뒤로 버튼. 게임 정지를 유지하고 여섯 선택지로 돌아간다.</summary>
        public void CloseSettings() { if(settingsOpenedDirectly) { ResumeGame(); return; } if(!settingsPanel.activeSelf)return;settingsPanel.SetActive(false);choices.SetActive(true);CookAndRun.Audio.GameAudio.Play(CookAndRun.Audio.SoundCue.Cancel);PlayerPrefs.Save(); }
        /// <summary>프론트 메인 메뉴 버튼. A에 현재 회차 종료와 메뉴 복귀를 요청한다.</summary>
        public void MainMenu() { ResumeGame(); GameplayLoadingBridge.ReturnToMenu(); }
        /// <summary>프론트 게임 종료 버튼. 에디터는 Play 종료, 플레이어는 종료 요청한다.</summary>
        public void QuitGame()
        {
            ResumeGame();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
        void ReleaseTextures()
        {
            background.texture = null;
            foreach (var rt in new[] { blurred, intermediate }) if (rt != null) { rt.Release(); Destroy(rt); }
            blurred = intermediate = null;
        }
        void OnDestroy()
        {
            SceneManager.sceneLoaded -= Loaded;
            ReleaseTextures(); if (ownedBlur != null) Destroy(ownedBlur);
            if (instance == this) { if (GameplayLoadingBridge.IsSystemMenuOpen) GameplayLoadingBridge.SetSystemMenuOpen(false); instance = null; }
        }
    }
}

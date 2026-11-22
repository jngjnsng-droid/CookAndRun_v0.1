using System.Collections;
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
            volume.SetValueWithoutNotify(PlayerPrefs.GetFloat("CookAndRun.MasterVolume", AudioListener.volume));
            AudioListener.volume = volume.value;
            fullscreen.SetIsOnWithoutNotify(Screen.fullScreen);
            volume.onValueChanged.AddListener(value => { AudioListener.volume = value; PlayerPrefs.SetFloat("CookAndRun.MasterVolume", value); });
            fullscreen.onValueChanged.AddListener(value => { if (!Application.isEditor) Screen.fullScreen = value; });
        }
        void Loaded(Scene scene, LoadSceneMode mode) { if (GameplayLoadingBridge.IsSystemMenuOpen || opening) ResumeGame(); }
        void Update()
        {
            if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame || GameplayLoadingBridge.PauseShortcutConsumedThisFrame) return;
            if (!GameplayLoadingBridge.IsSystemMenuOpen && !opening && !CanOpenInKitchen())
                return; // 조립/배달 등 화면의 자체 ESC 닫기 처리를 보존한다.
            GameplayLoadingBridge.ConsumePauseShortcut();
            if (GameplayLoadingBridge.IsSystemMenuOpen && settingsPanel.activeSelf && panel.activeSelf) CloseSettings();
            else if (GameplayLoadingBridge.IsSystemMenuOpen || opening) ResumeGame();
            else OpenMenu();
        }
        private static bool CanOpenInKitchen()
        {
            return GameplayLoadingBridge.IsKitchenScene(SceneManager.GetActiveScene().name) && !BurgerAssemblyOverlay.BlocksKitchenInput &&
                GameplayLoadingBridge.CanOpenSystemMenu;
        }
        /// <summary>프론트 ESC/일시정지 버튼 요청. 주방 플레이 중에만 열며 조립/로딩/다른 씬에서는 무시한다.
        /// 인자·반환값 없음. 실제 정지는 A가 처리하며 화면은 시간을 직접 변경하지 않는다.</summary>
        public void OpenMenu()
        {
            if (!CanOpenInKitchen() || opening || GameplayLoadingBridge.IsSystemMenuOpen || !GameplayLoadingBridge.SetSystemMenuOpen(true)) return;
            CookAndRun.Audio.GameAudio.Play(CookAndRun.Audio.SoundCue.MenuOpen);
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
            operation++; opening = false; panel.SetActive(false);
            GameplayLoadingBridge.SetSystemMenuOpen(false); PlayerPrefs.Save();
        }
        /// <summary>프론트 스테이지 선택 버튼. 메뉴를 닫고 A의 선택 화면 이동을 요청한다.</summary>
        public void SelectStage() { ResumeGame(); GameplayLoadingBridge.ReturnToStageSelection(); }
        /// <summary>프론트 환경설정 버튼. 게임 정지를 유지한 채 음량/전체 화면 설정을 표시한다.</summary>
        public void OpenSettings() { if(settingsPanel.activeSelf)return;choices.SetActive(false);settingsPanel.SetActive(true);CookAndRun.Audio.GameAudio.Play(CookAndRun.Audio.SoundCue.MenuOpen); }
        /// <summary>프론트 설정 뒤로 버튼. 게임 정지를 유지하고 다섯 선택지로 돌아간다.</summary>
        public void CloseSettings() { if(!settingsPanel.activeSelf)return;settingsPanel.SetActive(false);choices.SetActive(true);CookAndRun.Audio.GameAudio.Play(CookAndRun.Audio.SoundCue.Cancel);PlayerPrefs.Save(); }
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

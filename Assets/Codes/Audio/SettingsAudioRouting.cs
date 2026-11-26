using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

namespace CookAndRun.Audio
{
    /// <summary>기존 소스 음량/페이드/일시정지를 보존하고 믹서에서 사용자 채널 음량만 적용한다.</summary>
    [DefaultExecutionOrder(-31000)]
    public sealed class SettingsAudioRouting : MonoBehaviour
    {
        static SettingsAudioRouting instance;
        AudioMixer mixer;
        AudioMixerGroup music, effects;
        float nextScan;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { instance = null; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            if (instance == null) new GameObject("Settings Audio Routing").AddComponent<SettingsAudioRouting>();
        }
        void Awake()
        {
            if (instance != null) { Destroy(gameObject); return; }
            instance = this; DontDestroyOnLoad(gameObject);
            mixer = Resources.Load<AudioMixer>("Audio/SettingsAudio");
            if (mixer != null) {
                music = mixer.FindMatchingGroups("Music")[0];
                effects = mixer.FindMatchingGroups("Effects")[0];
            }
        }
        void OnEnable() { GamePreferences.Changed += Apply; SceneManager.sceneLoaded += Loaded; }
        void Start() { Apply(); Scan(); }
        void OnDisable() { GamePreferences.Changed -= Apply; SceneManager.sceneLoaded -= Loaded; }
        void Loaded(Scene scene, LoadSceneMode mode) { Scan(); Apply(); }
        void Update() { if (Time.unscaledTime >= nextScan) { nextScan = Time.unscaledTime + .1f; Scan(); } }
        void Scan()
        {
            foreach (var source in FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Route(source);
        }
        /// <summary>음향/연출 담당: 런타임 AudioSource 생성 후 재생 전에 호출. BGM은 music=true, 효과음/음성은 false.
        /// 반환 없음. null/믹서 누락이면 무변경. 기존 등록 소스의 페이드 음량은 수정하지 않는다.</summary>
        public static void Register(AudioSource source, bool music = false)
        {
            if (instance == null || source == null) return;
            source.outputAudioMixerGroup = music ? instance.music : instance.effects;
        }
        void Route(AudioSource source)
        {
            if (source.outputAudioMixerGroup != null || mixer == null) return;
            // 기존 씬 BGM은 루프 소스 또는 BGMPlayer 이름이며 일회성 대사/효과음은 Effects로 연결한다.
            Register(source, source.loop || source.name.IndexOf("BGM", System.StringComparison.OrdinalIgnoreCase) >= 0);
        }
        void Apply()
        {
            AudioListener.volume = GamePreferences.Muted("Master") ? 0 : GamePreferences.Volume("Master");
            if (mixer == null) return;
            foreach (var channel in new[] { "Music", "Effects" }) {
                float value = GamePreferences.Muted(channel) ? 0 : GamePreferences.Volume(channel);
                mixer.SetFloat(channel + "Volume", value <= 0 ? -80 : 20 * Mathf.Log10(value));
            }
        }
        void OnApplicationPause(bool paused) { if (paused) PlayerPrefs.Save(); }
        void OnApplicationQuit() { PlayerPrefs.Save(); }
    }
}

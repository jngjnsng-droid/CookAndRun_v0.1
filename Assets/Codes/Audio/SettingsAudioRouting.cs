using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

namespace CookAndRun.Audio
{
    /// <summary>기존 소스 음량/페이드/일시정지를 보존하고 믹서에서 사용자 채널 음량만 적용한다.</summary>
    [DefaultExecutionOrder(-31000)]
    public sealed class SettingsAudioRouting : MonoBehaviour
    {
        const float SilenceDb = -80f;
        static SettingsAudioRouting instance;
        AudioMixer mixer;
        AudioMixerGroup music, effects;
        float nextScan;
        float musicTransitionGain = 1f;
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
            Register(source, IsMusic(source));
        }

        /// <summary>공통 전환: 재생을 보류하거나 페이드할 소스가 Music 채널이면 true다.
        /// 믹서에 아직 연결되지 않은 기존 씬 소스는 루프 또는 BGM 이름으로 판별한다. null이면 false다.</summary>
        public static bool IsMusic(AudioSource source)
        {
            if (source == null) return false;
            if (source.outputAudioMixerGroup != null) return instance != null && source.outputAudioMixerGroup == instance.music;
            return source.loop || source.name.IndexOf("BGM", System.StringComparison.OrdinalIgnoreCase) >= 0;
        }

        /// <summary>공통 전환: 페이드 프레임마다 Music 출력 배율(0~1)을 전달하고 완료/취소 시 1로 복원한다.
        /// 초기화 전이면 무시한다. 저장 음량과 음소거를 읽어 적용하며 환경설정이나 다른 채널을 변경하지 않는다.</summary>
        public static void SetMusicTransitionGain(float gain)
        {
            if (instance == null) return;
            instance.musicTransitionGain = Mathf.Clamp01(gain);
            instance.ApplyMusic();
        }

        void Apply()
        {
            AudioListener.volume = GamePreferences.Muted("Master") ? 0 : GamePreferences.Volume("Master");
            if (mixer == null) return;
            ApplyMusic();
            float value = GamePreferences.Muted("Effects") ? 0 : GamePreferences.Volume("Effects");
            mixer.SetFloat("EffectsVolume", ToDecibels(value));
        }
        void ApplyMusic()
        {
            if (mixer == null) return;
            float value = GamePreferences.Muted("Music") ? 0 : GamePreferences.Volume("Music") * musicTransitionGain;
            mixer.SetFloat("MusicVolume", Mathf.Max(SilenceDb, ToDecibels(value)));
        }
        static float ToDecibels(float value) => value <= 0 ? SilenceDb : 20 * Mathf.Log10(value);
        void OnApplicationPause(bool paused) { if (paused) PlayerPrefs.Save(); }
        void OnApplicationQuit() { PlayerPrefs.Save(); }
    }
}

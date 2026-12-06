using System;
using UnityEngine;

namespace CookAndRun.Audio
{
    /// <summary>프론트/B 설정 연결: 진행/시간/재화와 독립적인 사용자 환경설정. 음량 단위는 0~1이다.</summary>
    public static class GamePreferences
    {
        /// <summary>설정 UI의 OnEnable에서 구독하고 OnDisable에서 해제한다. 구독 직후 각 getter로 현재 값을 읽는다.</summary>
        public static event Action Changed;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { Changed = null; }
        static string Key(string channel, string suffix) => "CookAndRun." + channel + suffix;
        /// <summary>설정 표시 담당: Master/Music/Effects 채널의 저장 음량(0~1)을 읽는다. 미저장은 1.</summary>
        public static float Volume(string channel) => Mathf.Clamp01(PlayerPrefs.GetFloat(Key(channel, "Volume"), 1));
        /// <summary>설정 표시 담당: 해당 채널의 음소거 여부. 미저장은 false.</summary>
        public static bool Muted(string channel) => PlayerPrefs.GetInt(Key(channel, "Muted"), 0) != 0;
        /// <summary>설정 슬라이더 담당: Master/Music/Effects와 0~1 음량. 범위는 보정하고 비정상 수치는 무시한다. 반환 없음.</summary>
        public static void SetVolume(string channel, float value)
        {
            if (!Valid(channel) || float.IsNaN(value) || float.IsInfinity(value)) return;
            PlayerPrefs.SetFloat(Key(channel, "Volume"), Mathf.Clamp01(value)); Notify();
        }
        /// <summary>음소거 버튼 담당: 해당 채널 음소거만 변경하고 기존 음량을 보존한다. 잘못된 채널은 무시, 반환 없음.</summary>
        public static void SetMuted(string channel, bool value)
        {
            if (!Valid(channel)) return;
            PlayerPrefs.SetInt(Key(channel, "Muted"), value ? 1 : 0); Notify();
        }
        /// <summary>향후 선택형 상세 안내 담당: 화면을 열 때 읽는 ON/OFF 값. 기본 OFF이며 필수 튜토리얼 진행과 별개다.</summary>
        public static bool PlayGuideEnabled => PlayerPrefs.GetInt("CookAndRun.PlayGuide", 0) != 0;
        /// <summary>설정 버튼 담당: 상세 안내 사용 여부를 저장한다. 현재는 옵션만 제공하며 미구현 안내/난이도/진행을 변경하지 않는다.</summary>
        public static void SetPlayGuideEnabled(bool enabled)
        {
            PlayerPrefs.SetInt("CookAndRun.PlayGuide", enabled ? 1 : 0); Notify();
        }
        static bool Valid(string channel) => channel == "Master" || channel == "Music" || channel == "Effects";
        static void Notify() { Changed?.Invoke(); }
    }
}

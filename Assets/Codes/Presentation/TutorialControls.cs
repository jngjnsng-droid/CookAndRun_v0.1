using UnityEngine;
using UnityEngine.InputSystem;

namespace CookAndRun.Presentation
{
    internal enum TutorialControl { AssemblyFinish, PackingUp, PackingDown, PackingLeft, PackingRight, PackingSelect, PackingFinish }

    // 조립과 포장은 서로 다른 모달이므로 같은 키로 두 기능을 실행할 수 있다.
    internal static class TutorialControls
    {
        const string Prefix = "CookAndRun.TutorialControls.";
        static readonly Key[] Defaults = { Key.Space, Key.UpArrow, Key.DownArrow, Key.LeftArrow, Key.RightArrow, Key.F, Key.Space };
        static readonly Key[] Alternate = { Key.None, Key.W, Key.S, Key.A, Key.D, Key.None, Key.None };

        internal static Key Get(TutorialControl action, bool alternate = false)
        {
            var fallback = (alternate ? Alternate : Defaults)[(int)action];
            var key = (Key)PlayerPrefs.GetInt(Prefix + action + (alternate ? ".Alternate" : ""), (int)fallback);
            return IsOrderShortcut(key) ? fallback : key;
        }
        internal static bool HasAlternate(TutorialControl action) => Alternate[(int)action] != Key.None;
        internal static bool Pressed(TutorialControl action)
        {
            var keyboard = Keyboard.current;
            if (keyboard == null) return false;
            var key = Get(action);
            var alternate = Get(action, true);
            return (key != Key.None && keyboard[key].wasPressedThisFrame) ||
                (alternate != Key.None && keyboard[alternate].wasPressedThisFrame);
        }
        internal static string Label(TutorialControl action, bool alternate = false)
        {
            switch (Get(action, alternate))
            {
                case Key.Space: return "스페이스바";
                case Key.UpArrow: return "↑";
                case Key.DownArrow: return "↓";
                case Key.LeftArrow: return "←";
                case Key.RightArrow: return "→";
                default: return Get(action, alternate).ToString();
            }
        }
        internal static bool TrySet(TutorialControl action, bool alternate, Key key)
        {
            // 주문창·포장창·정지 메뉴에 쓰이는 조작은 재지정하지 않는다.
            if (key == Key.C || IsOrderShortcut(key) ||
                !(key >= Key.A && key <= Key.Z || key == Key.Space || key == Key.UpArrow ||
                  key == Key.DownArrow || key == Key.LeftArrow || key == Key.RightArrow)) return false;
            if (action != TutorialControl.AssemblyFinish)
            {
                for (int i = (int)TutorialControl.PackingUp; i <= (int)TutorialControl.PackingFinish; i++)
                {
                    var other = (TutorialControl)i;
                    if ((other != action || alternate) && Get(other) == key) return false;
                    if (HasAlternate(other) && (other != action || !alternate) && Get(other, true) == key) return false;
                }
            }
            else if (key == Key.A || key == Key.D || key == Key.LeftArrow ||
                     key == Key.RightArrow || key == Key.F) return false;
            PlayerPrefs.SetInt(Prefix + action + (alternate ? ".Alternate" : ""), (int)key);
            PlayerPrefs.Save();
            return true;
        }
        static bool IsOrderShortcut(Key key) => key == Key.Q || key == Key.E || key == Key.R;
        internal static void Reset()
        {
            for (int i = 0; i < Defaults.Length; i++)
            {
                PlayerPrefs.DeleteKey(Prefix + (TutorialControl)i);
                PlayerPrefs.DeleteKey(Prefix + (TutorialControl)i + ".Alternate");
            }
            PlayerPrefs.Save();
        }
    }
}

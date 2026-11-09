
using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(-1100)] // 전역 ESC 메뉴(-1000)보다 먼저 열린 안내 창을 닫는다.
public class GameRuleUI : MonoBehaviour
{
    [SerializeField] private GameObject gamerule;

    // 조리 담당: 안내/입력 판단 시 읽기 전용. 창이 없거나 닫혔으면 false이며 창 상태를 변경하지 않는다.
    public bool IsOpen => isActiveAndEnabled && gamerule != null && gamerule.activeInHierarchy;

    // 게임방법 창 열기
    public void OpenGameRule()
    {
        if (gamerule == null || gamerule.activeSelf) return;

        gamerule.SetActive(true);
        CookAndRun.Audio.GameAudio.Play(CookAndRun.Audio.SoundCue.OrderPaper);
    }

    // 게임방법 창 닫기
    public void CloseGameRule()
    {
        if (gamerule == null || !gamerule.activeSelf) return;

        gamerule.SetActive(false);
        CookAndRun.Audio.GameAudio.Play(CookAndRun.Audio.SoundCue.Cancel);
    }

    // ESC 키로 게임방법 창 닫기
    private void Update()
    {
        if (gamerule == null) return;

        if (gamerule.activeSelf &&
            Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame && !CookAndRun.Progression.GameplayLoadingBridge.PauseShortcutConsumedThisFrame)
        {
            CookAndRun.Progression.GameplayLoadingBridge.ConsumePauseShortcut();
            CloseGameRule();
        }
    }
}

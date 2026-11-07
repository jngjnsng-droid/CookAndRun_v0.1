
using UnityEngine;

public class GameRuleUI : MonoBehaviour
{
    [SerializeField] private GameObject gamerule;

    // 조리 담당: 안내/입력 판단 시 읽기 전용. 창이 없거나 닫혔으면 false이며 창 상태를 변경하지 않는다.
    public bool IsOpen => isActiveAndEnabled && gamerule != null && gamerule.activeInHierarchy;

    // 게임방법 창 열기
    public void OpenGameRule()
    {
        if (gamerule == null) return;

        gamerule.SetActive(true);
    }

    // 게임방법 창 닫기
    public void CloseGameRule()
    {
        if (gamerule == null) return;

        gamerule.SetActive(false);
    }

    // ESC 키로 게임방법 창 닫기
    private void Update()
    {
        if (gamerule == null) return;

        if (gamerule.activeSelf &&
            Input.GetKeyDown(KeyCode.Escape) && !CookAndRun.Progression.GameplayLoadingBridge.PauseShortcutConsumedThisFrame)
        {
            CloseGameRule();
        }
    }
}

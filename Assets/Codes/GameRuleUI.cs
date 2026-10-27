
using UnityEngine;

public class GameRuleUI : MonoBehaviour
{
    [SerializeField] private GameObject gamerule;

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
            Input.GetKeyDown(KeyCode.Escape))
        {
            CloseGameRule();
        }
    }
}

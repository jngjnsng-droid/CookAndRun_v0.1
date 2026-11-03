
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using CookAndRun.Progression;

/// <summary>MainPlay 전용 시작 버튼. 원래 MainMenuManager와 분리해 튜토리얼→요리→STAGE1 경로만 시작한다.</summary>
public class MainPlayMenuManager : MonoBehaviour
{
    [Header("페이드 아웃 설정")]
    public Image fadeImage;
    public float fadeDuration = 2f;

    private bool isStarting = false;

    private void Awake()
    {
        if (fadeImage != null)
        {
            Color color = Color.black;
            color.a = 0f;

            fadeImage.color = color;
            fadeImage.raycastTarget = false;
        }
    }

    // 게임 시작 버튼
    public void GameStart()
    {
        if (isStarting) return;

        isStarting = true;
        StartCoroutine(FadeOutAndLoadScene());
    }

    private IEnumerator FadeOutAndLoadScene()
    {
        CookAndRun.Opening.KitchenOpening.AllowReplay();
        CookAndRun.Cooking.KitchenStage1Link.ResetFoods();
        GameFlowController.EnsureExists().StartNewGame();
        GameplayLoadingBridge.StartGame(true);
        yield break;
    }

    // 게임 종료
    public void GameQuit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // 도움말
    public void GameHelp()
    {
        if (isStarting) return;
        isStarting = true;
        StartCoroutine(GameplayLoadingBridge.LoadScene("Help"));
    }

    // 설정
    public void GameSetting()
    {
        if (isStarting) return;
        isStarting = true;
        StartCoroutine(GameplayLoadingBridge.LoadScene("Setting"));
    }
}

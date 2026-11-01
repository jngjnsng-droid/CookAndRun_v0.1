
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
        if (fadeImage == null)
        {
            Debug.LogError("Fade Image를 연결하세요.");
            isStarting = false;
            yield break;
        }

        fadeImage.gameObject.SetActive(true);
        fadeImage.raycastTarget = true;

        Color color = Color.black;
        color.a = 0f;
        fadeImage.color = color;

        float timer = 0f;

        // 메인 메뉴가 점점 어두워짐
        while (timer < fadeDuration)
        {
            timer += Time.unscaledDeltaTime;

            color.a = Mathf.Clamp01(
                timer / Mathf.Max(fadeDuration, 0.001f)
            );

            fadeImage.color = color;

            yield return null;
        }

        // 완전히 검은 화면
        color.a = 1f;
        fadeImage.color = color;

        // 게임 시작
        GameFlowController.EnsureExists().StartNewGame();
        CookAndRun.Opening.KitchenOpening.AllowReplay();

        // 새 회차는 배달 연습부터 시작한다. 본편 주문/타이머는 튜토리얼 통과 후 생성한다.
        CookAndRun.Cooking.KitchenStage1Link.ResetFoods();
        SceneManager.LoadScene("Tutorial_delivery");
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
        SceneManager.LoadScene("Help");
    }

    // 설정
    public void GameSetting()
    {
        if (isStarting) return;
        SceneManager.LoadScene("Setting");
    }
}


using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using CookAndRun.Progression;

/// <summary>MainPlay 시작 버튼. A에 0번 새 게임 또는 현재 회차 재개를 요청하고 기존 주방으로 진입한다.</summary>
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

    // 프론트 담당: MainPlay의 게임 시작 버튼에서 한 번 호출한다. 인자/반환값 없음.
    // 중복 클릭은 무시하며, 본편 시작 씬 누락 시 현재 메뉴를 유지한다. 주방 복귀에는 호출하지 않는다.
    public void GameStart()
    {
        if (isStarting) return;
        if (!Application.CanStreamedLevelBeLoaded("Stage1_Start"))
        {
            Debug.LogError("MainPlay: Stage1_Start 씬을 빌드 목록에 등록하세요.");
            return;
        }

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

        // 기존 회차 재개에는 음식/오프닝 초기화를 실행하지 않는다. 영업 상태 변경은 A에 요청한다.
        if (!GameplayLoadingBridge.HasBusinessRun)
        {
            GameFlowController.EnsureExists().StartNewGame();
            CookAndRun.Opening.KitchenOpening.AllowReplay();
            CookAndRun.Cooking.KitchenStage1Link.ResetFoods();
        }
        if (!GameplayLoadingBridge.StartOrResumeMainPlay())
        {
            isStarting = false; fadeImage.raycastTarget = false;
            fadeImage.color = Color.clear;
        }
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

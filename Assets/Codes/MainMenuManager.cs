
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using CookAndRun.Progression;

public class MainMenuManager : MonoBehaviour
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
        CookAndRun.Audio.GameAudio.Play(CookAndRun.Audio.SoundCue.Click);
        StartCoroutine(FadeOutAndLoadScene());
    }

    private IEnumerator FadeOutAndLoadScene()
    {
        if (!GameplayLoadingBridge.HasBusinessRun)
        {
            // 새 회차 시작/씬 로드는 아래 A 요청 한 번으로 처리한다.
            CookAndRun.Opening.KitchenOpening.AllowReplay();
            CookAndRun.Cooking.KitchenStage1Link.ResetFoods();
        }
        if (!GameplayLoadingBridge.StartOrResumeMainPlay()) isStarting = false;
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

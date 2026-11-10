
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using CookAndRun.Progression;

/// <summary>MainPlay 시작 버튼. 처음부터/이어하기 선택 화면을 열고 선택 확정 시 A에 요청한다.</summary>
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

    // 프론트 담당: MainPlay의 게임 시작 버튼에서 호출한다. 인자/반환값 없음.
    // 선택 화면을 중복 생성하지 않는다. 실제 초기화/이어하기는 선택 화면에서 확정한다.
    public void GameStart()
    {
        if (isStarting) return;
        CookAndRun.Audio.GameAudio.Play(CookAndRun.Audio.SoundCue.Click);
        var choice = GetComponent<CookAndRun.Presentation.StartGameChoice>();
        if (choice == null) choice = gameObject.AddComponent<CookAndRun.Presentation.StartGameChoice>();
        choice.Open();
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

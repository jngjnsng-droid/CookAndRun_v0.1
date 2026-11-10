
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

    // 프론트 담당: 게임 시작 클릭 때 처음부터/이어하기 선택 화면을 연다. 인자/반환값 없음.
    // 중복 생성 없이 표시하며, 이 호출 자체로 진행·재화를 변경하지 않는다.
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

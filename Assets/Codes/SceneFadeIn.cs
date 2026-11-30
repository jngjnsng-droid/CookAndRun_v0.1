
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using CookAndRun.Progression;

public class SceneFadeIn : MonoBehaviour
{
    [Header("페이드 인 설정")]
    public Image fadeImage;
    public float fadeDuration = 1.5f;

    private GameFlowController flow;
    private int loadingRunId;
    private bool holdsLoading;
    private bool coversMusic;

    private void Awake()
    {
        if (GameplayLoadingBridge.IsTransitionActive)
        {
            if (fadeImage == null) fadeImage = GetComponent<Image>();
            if (fadeImage != null) { fadeImage.color = Color.clear; fadeImage.raycastTarget = false; }
            enabled = false;
            return;
        }
        flow = GameFlowController.EnsureExists();
        if (CookAndRun.Cooking.BurgerKitchenReturn.IsFastReturn(gameObject.scene))
        {
            // 버거 완료/취소 복귀는 페이드와 이동 잠금 토큰을 만들지 않는다.
            if (fadeImage == null) fadeImage = GetComponent<Image>();
            if (fadeImage != null)
            {
                fadeImage.color = Color.clear;
                fadeImage.raycastTarget = false;
                fadeImage.gameObject.SetActive(false);
            }
            enabled = false;
            return;
        }
        loadingRunId = flow.BeginLoading();
        holdsLoading = true;

        if (fadeImage == null)
            fadeImage = GetComponent<Image>();

        if (fadeImage == null)
        {
            Debug.LogError("SceneFadeIn: FadePanel Image가 없습니다.");
            ReleaseLoading();
            return;
        }

        // Kitchen 씬 시작 시 검은 화면
        Color color = Color.black;
        color.a = 1f;
        fadeImage.color = color;
        coversMusic = true;
        CookAndRun.Presentation.SceneTransition.CoverMusic(1f);

        fadeImage.raycastTarget = true;

        // 화면 가장 앞으로 표시
        fadeImage.transform.SetAsLastSibling();
    }

    private void Start()
    {
        if (fadeImage == null) return;

        StartCoroutine(FadeInRoutine());
    }

    private IEnumerator FadeInRoutine()
    {
        float timer = 0f;

        while (timer < fadeDuration)
        {
            timer += Time.unscaledDeltaTime;

            Color color = Color.black;

            // 검은색에서 서서히 투명하게
            color.a = 1f - Mathf.Clamp01(
                timer / Mathf.Max(fadeDuration, 0.001f)
            );

            fadeImage.color = color;

            yield return null;
        }

        Color finalColor = Color.black;
        finalColor.a = 0f;
        fadeImage.color = finalColor;

        ReleaseLoading();

        // 페이드 완료 후 클릭 허용
        fadeImage.raycastTarget = false;
        fadeImage.gameObject.SetActive(false);
    }

    private void ReleaseLoading()
    {
        if (!holdsLoading) return;

        holdsLoading = false;

        if (flow != null)
            flow.EndLoading(loadingRunId);
        if (coversMusic)
        {
            coversMusic = false;
            CookAndRun.Presentation.SceneTransition.RevealCoveredMusic();
        }
    }

    private void OnDisable()
    {
        ReleaseLoading();
    }
}

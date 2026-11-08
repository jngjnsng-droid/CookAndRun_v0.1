using System.Linq;
using CookAndRun.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>기존 선택 씬의 여섯 번호/이름표만 정렬한다. 원본 아틀라스, 배경, 다른 씬, OnClick은 보존한다.</summary>
public static class StageSelectionRefinement
{
    [MenuItem("CookAndRun/Stage Selection/Align Buttons And Clear Feedback")]
    public static void Configure()
    {
        var previous = EditorSceneManager.GetSceneManagerSetup();
        try
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Stage_Select.unity");
            var selection = Object.FindFirstObjectByType<StageSelectionScreen>();
            var map = selection.transform.Find("MapViewport/MapContent");
            float[] x = {.078f,.25115f,.419f,.585f,.757f,.9215f};
            // 원본의 보이는 외곽을 측정한 영역. 공유 Sprite 분할/PPU는 변경하지 않는다.
            var numberBounds = new[] {new Rect(43,7,236,243),new Rect(19,5,236,243),new Rect(9,6,237,243),
                new Rect(35,6,237,243),new Rect(4,22,237,243),new Rect(36,6,236,243)};
            var labelBounds = new[] {new Rect(5,6,270,114),new Rect(4,6,256,114),new Rect(6,7,256,114),
                new Rect(8,6,256,114),new Rect(6,6,257,114),new Rect(8,6,257,114)};
            for (int i = 0; i < 6; i++)
            {
                var button = map.Find("Stage"+i+"Button").GetComponent<Button>();
                var rect = (RectTransform)button.transform;
                rect.anchorMin = rect.anchorMax = new Vector2(x[i],i==1||i==5?.4088f:.41f);
                rect.pivot = Vector2.one*.5f; rect.anchoredPosition = Vector2.zero;
                rect.sizeDelta = new Vector2(154,154); rect.localScale = Vector3.one;
                var hit = button.GetComponent<Image>();
                var art = button.transform.Find("Artwork")?.GetComponent<Image>();
                if (art == null)
                {
                    var child = new GameObject("Artwork",typeof(RectTransform),typeof(Image));
                    child.transform.SetParent(button.transform,false); art = child.GetComponent<Image>();
                    art.sprite = hit.sprite;
                }
                art.color = Color.white; art.raycastTarget = false; art.preserveAspect = true;
                // 클릭 영역은 모두 154×154로 유지하고 그림의 투명 여백만 보정한다.
                hit.sprite = null; hit.color = Color.clear; hit.raycastTarget = true;
                FitArtwork(art,numberBounds[i],154,true,Vector2.zero);
                var label = map.Find("Stage"+i+"Label").GetComponent<Image>();
                label.rectTransform.anchorMin = label.rectTransform.anchorMax = new Vector2(x[i],.265f);
                label.rectTransform.pivot = Vector2.one*.5f; label.rectTransform.localScale = Vector3.one;
                label.raycastTarget = false; label.color = Color.white;
                FitArtwork(label,labelBounds[i],244,false,Vector2.zero);
                var style = button.GetComponent<StageSelectionButtonStyle>();
                if (style == null) style = button.gameObject.AddComponent<StageSelectionButtonStyle>();
                style.Configure(i,button,art,label);
            }
            var badge = map.Find("TutorialClearBadge") as RectTransform;
            if (badge != null)
            {
                badge.anchorMin = badge.anchorMax = new Vector2(x[0],.53f);
                badge.anchoredPosition = Vector2.zero; badge.sizeDelta = new Vector2(150,58);
            }
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        }
        finally
        {
            if (previous.Any(s=>s.isLoaded&&s.isActive)) EditorSceneManager.RestoreSceneManagerSetup(previous);
            else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        }
    }
    static void FitArtwork(Image image, Rect opaque, float visibleSize, bool useHeight, Vector2 center)
    {
        float scale = visibleSize / (useHeight ? opaque.height : opaque.width);
        var source = image.sprite.rect;
        var rect = image.rectTransform;
        rect.sizeDelta = source.size * scale;
        rect.anchoredPosition = center - (opaque.center - source.size*.5f) * scale;
        image.preserveAspect = true;
    }
}

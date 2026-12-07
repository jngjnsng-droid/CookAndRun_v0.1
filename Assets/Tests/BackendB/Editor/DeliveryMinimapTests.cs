using System.Collections;
using CookAndRun.Delivery;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public sealed class DeliveryMinimapTests
{
    [Test] public void SavedMapUsesActualSpriteBoundsAndClampsBothEdges()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Tutorial_delivery.unity");
        try
        {
            var map = Object.FindFirstObjectByType<DeliveryMinimap>(); Assert.NotNull(map);
            var bounds = map.mapSource.bounds;
            Assert.That(Vector2.Distance(map.WorldToNormalized(bounds.min), Vector2.zero), Is.LessThan(.00001));
            Assert.That(Vector2.Distance(map.WorldToNormalized(bounds.center), Vector2.one * .5f), Is.LessThan(.00001));
            Assert.That(Vector2.Distance(map.WorldToNormalized(bounds.max), Vector2.one), Is.LessThan(.00001));
            foreach (var point in new[] { bounds.min - Vector3.one * 100, bounds.max + Vector3.one * 100 })
            {
                map.player.position = point; map.destination.position = point; map.Refresh();
                AssertMarkerInside(map.playerMarker, map.mapImage.rectTransform);
                AssertMarkerInside(map.destinationMarker, map.mapImage.rectTransform);
            }
            foreach (var graphic in map.GetComponentsInChildren<Graphic>(true)) Assert.IsFalse(graphic.raycastTarget);
            Assert.IsEmpty(map.GetComponentsInChildren<Button>(true));
        }
        finally { EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); }
    }
    [Test] public void MappingRespectsCropTransformAndSpriteFlip()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Tutorial_delivery.unity");
        try
        {
            var map = Object.FindFirstObjectByType<DeliveryMinimap>();
            map.normalizedRegion = new Rect(.1f, .2f, .8f, .6f);
            map.mapSource.transform.localScale = new Vector3(1.7f, .6f, 1);
            map.mapSource.transform.rotation = Quaternion.Euler(0, 0, 23);
            var sprite = map.mapSource.sprite;
            var center = (sprite.rect.size * .5f - sprite.pivot) / sprite.pixelsPerUnit;
            Assert.That(Vector2.Distance(map.WorldToNormalized(map.mapSource.transform.TransformPoint(center)), Vector2.one * .5f), Is.LessThan(.00001));
            map.mapSource.flipX = true; map.Refresh(); Assert.Less(map.mapImage.uvRect.width, 0);
            var flippedCenter = new Vector3(-center.x, center.y);
            Assert.That(Vector2.Distance(map.WorldToNormalized(map.mapSource.transform.TransformPoint(flippedCenter)), Vector2.one * .5f), Is.LessThan(.00001));
        }
        finally { EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); }
    }
    static readonly string[] DeliveryScenes =
    {
        "Tutorial_delivery", "Stage1_Delivery", "Stage1_Delivery_Practice", "Stage2_Delivery",
        "Stage3_Delivery", "Stage3_Delivery_Practice", "Stage4_Delivery", "Stage5_Delivery"
    };

    [UnityTearDown] public IEnumerator LeavePlayMode()
    {
        if (Application.isPlaying) yield return new ExitPlayMode();
    }

    [UnityTest] public IEnumerator DeliveryScreenHasNoActiveMinimap([ValueSource(nameof(DeliveryScenes))] string scene)
    {
        if (!Application.isPlaying) EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        yield return new EnterPlayMode();
        // 공원은 연습 진입점, 방송국은 전용 주방에서 배달에 필요한 회차를 만든다.
        string entry = scene == "Stage4_Delivery" ? "Practice" :
            scene == "Stage5_Delivery" ? "Stage5_Kitchen" : scene;
        var loading = EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/" + entry + ".unity",
            new LoadSceneParameters(LoadSceneMode.Single));
        while (!loading.isDone) yield return null;
        yield return null;
        if (entry == "Stage5_Kitchen")
        {
            float readyBy = Time.realtimeSinceStartup + 30;
            while (Time.realtimeSinceStartup < readyBy &&
                (Stage1Run.Instance?.Batch?.OrderIds.Length != 3 ||
                 !CookAndRun.Progression.GameFlowController.Instance.CanAcceptActions))
            {
                GameObject.Find("StudioRulesUnderstood")?.GetComponent<Button>().onClick.Invoke();
                yield return null;
            }
            var run = Stage1Run.Instance;
            Assert.AreEqual(3, run?.Batch?.OrderIds.Length);
            foreach (var id in run.Batch.OrderIds)
            {
                var order = run.Batch.Delivery.ReadOrder(id);
                Assert.IsTrue(run.TryReceiveCookedBag(new Bag { id = id, contents = order.expected }, run.AttemptToken));
            }
            loading = SceneManager.LoadSceneAsync(run.DeliveryScene);
            while (!loading.isDone) yield return null;
        }
        float timeout = Time.realtimeSinceStartup + 30;
        while (SceneManager.GetActiveScene().name != scene && Time.realtimeSinceStartup < timeout) yield return null;
        yield return null;
        Assert.AreEqual(scene, SceneManager.GetActiveScene().name);
        var view = Object.FindFirstObjectByType<TutorialDeliveryView>();
        Assert.NotNull(view);
        Assert.IsNull(Object.FindFirstObjectByType<DeliveryMinimap>());
        if (view.minimapHud != null) Assert.IsFalse(view.minimapHud.gameObject.activeInHierarchy);
        Assert.NotNull(view.prompt);
        yield return new ExitPlayMode();
    }

    static void AssertMarkerInside(RectTransform marker, RectTransform image)
    {
        var corners = new Vector3[4]; marker.GetWorldCorners(corners);
        foreach (var corner in corners)
        {
            var local = image.InverseTransformPoint(corner);
            Assert.That(local.x, Is.InRange(image.rect.xMin - .01f, image.rect.xMax + .01f));
            Assert.That(local.y, Is.InRange(image.rect.yMin - .01f, image.rect.yMax + .01f));
        }
    }
}

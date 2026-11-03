using System.Collections;
using System.Reflection;
using CookAndRun.Delivery;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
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
    [UnityTest] public IEnumerator LivePositionsCompletionAndDialogLayout()
    {
        yield return new EnterPlayMode();
        yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/Tutorial_delivery.unity", new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
        yield return null;
        DeliveryMinimap map = null;
        for (int frame = 0; frame < 60 && map == null; frame++)
        {
            map = Object.FindFirstObjectByType<DeliveryMinimap>(FindObjectsInactive.Include);
            if (map == null) yield return null;
        }
        Assert.NotNull(map, "로드 후 미니맵 누락. 활성 씬: " + UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
        Assert.IsTrue(map.gameObject.activeInHierarchy, "미니맵 부모 활성 상태");
        var c = map.delivery;
        var bounds = map.mapSource.bounds;
        c.playerMovement.enabled = false;
        float previous = float.NegativeInfinity;
        for (int i = 0; i < 3; i++)
        {
            c.playerBody.position = new Vector2(Mathf.Lerp(bounds.min.x + .6f, bounds.max.x - .6f, i * .5f), c.player.position.y);
            c.playerBody.linearVelocity = Vector2.zero;
            yield return new WaitForFixedUpdate(); yield return null;
            Assert.Greater(map.playerMarker.anchoredPosition.x, previous); previous = map.playerMarker.anchoredPosition.x;
            var uv = map.WorldToNormalized(c.player.position);
            // 작은 HUD에서도 마커가 테두리를 넘지 않으므로, 끝 지점은 마커 반폭만큼 안쪽에 표시된다.
            var imageRect=map.mapImage.rectTransform.rect;
            float padding=map.playerMarker.rect.width*map.playerMarker.localScale.x*.5f+map.edgePadding;
            float expected=Mathf.Clamp(Mathf.Lerp(imageRect.xMin,imageRect.xMax,uv.x),imageRect.xMin+padding,imageRect.xMax-padding);
            Assert.That(Mathf.Abs(map.playerMarker.anchoredPosition.x - expected), Is.LessThan(.01));
            AssertMarkerInside(map.playerMarker, map.mapImage.rectTransform);
            DeliveryPlayTests.Capture(c.view, "MinimapPosition" + i);
        }
        c.playerBody.position = new Vector2(bounds.center.x - 2, c.player.position.y);
        yield return new WaitForFixedUpdate(); yield return null;
        float before = map.playerMarker.anchoredPosition.x;
        float bodyBefore = c.playerBody.position.x;
        var simulationMode = Physics2D.simulationMode;
        Physics2D.simulationMode = SimulationMode2D.Script;
        c.playerBody.WakeUp();
        c.playerBody.linearVelocity = new Vector2(2, 0);
        for (int i = 0; i < 5; i++) Physics2D.Simulate(.02f);
        Physics2D.simulationMode = simulationMode;
        yield return null; yield return null;
        Assert.Greater(c.playerBody.position.x, bodyBefore, "검증용 Rigidbody 시뮬레이션 이동");
        Assert.Greater(map.playerMarker.anchoredPosition.x, before);
        c.playerBody.linearVelocity = Vector2.zero;
        var destinationUv = map.WorldToNormalized(c.doorstep.position);
        Assert.That(Mathf.Abs(map.destinationMarker.anchoredPosition.x - Mathf.Lerp(map.mapImage.rectTransform.rect.xMin, map.mapImage.rectTransform.rect.xMax, destinationUv.x)), Is.LessThan(.01));
        // 이동/물리 추적 검증 후 상호작용 검증 위치는 충돌/보간의 영향을 받지 않도록 고정한다.
        c.playerBody.simulated = false;
        c.player.position = c.doorstep.position + Vector3.left * (c.doorRadius*.5f);
        c.playerBody.linearVelocity = Vector2.zero;
        Physics2D.SyncTransforms(); yield return null;
        Assert.IsTrue(c.view.prompt.activeSelf,"현관 안내: 거리="+Vector2.Distance(c.player.position,c.doorstep.position)+", timeScale="+Time.timeScale);
        typeof(TutorialDeliveryController).GetMethod("OpenOrder", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(c, null);
        Assert.IsTrue(c.view.actionArea.activeSelf,"현관 F 메뉴 진입");
        c.ChooseDelivery(DeliveryAction.Door); yield return null;
        Assert.IsTrue(c.view.bagArea.activeInHierarchy, "현관 범위에서 문앞 전달 가방 열기");
        foreach (var resolution in new[] { new Vector2Int(1280, 900), new Vector2Int(1920, 1080), new Vector2Int(720, 1280) })
        {
            // RenderTexture 해상도가 적용된 동안 검사한다. Capture 후에는 Editor GameView 크기로 복원된다.
            CaptureAndCheck(c.view, map, "MinimapBag" + resolution.x, resolution.x, resolution.y);
        }
        c.SelectBag("봉투-03"); c.OpenConfirmation(); c.Confirm();
        Assert.NotNull(c.LastResult, "유효 전달 완료 후에 미니맵 완료 표시 검사");
        yield return null;
        Assert.IsTrue(map.DestinationCompleted); Assert.AreEqual(map.completedColor, map.destinationColor.color);
        StringAssert.Contains("완료", map.destinationLegend.text); Assert.IsTrue(map.playerMarker.gameObject.activeInHierarchy);
        map.enabled = false; map.enabled = true; Assert.IsTrue(map.DestinationCompleted, "늦은 재구독도 현재 결과로 동기화");
        CaptureAndCheck(c.view, map, "MinimapCompleted", 1280, 900);
        yield return new ExitPlayMode();
    }
    static void CaptureAndCheck(TutorialDeliveryView view, DeliveryMinimap map, string name, int width, int height)
    {
        // EnterPlayMode 도메인 재로드를 넘는 IEnumerator에 캡처 클로저를 보관하지 않는다.
        DeliveryPlayTests.Capture(view, name, width, height,
            () => {
                typeof(TutorialDeliveryView).GetMethod("LateUpdate", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(view, null);
                Canvas.ForceUpdateCanvases();
                Assert.IsFalse(ScreenRect(map.panel).Overlaps(ScreenRect(view.window.GetComponent<RectTransform>())), "미니맵/배달창 겹침 " + name);
            });
    }
    static Rect ScreenRect(RectTransform rect)
    {
        var corners = new Vector3[4]; rect.GetWorldCorners(corners);
        return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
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

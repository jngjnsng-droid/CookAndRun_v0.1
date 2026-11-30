using System;
using System.IO;
using System.Reflection;
using CookAndRun.Delivery;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public sealed class StudioDoorwayVisibilityTests
{
    [TestCase(1)]
    [TestCase(2)]
    [TestCase(3)]
    public void ActualDoorwayKeepsTheOpenedLeafAwayFromTheResident(int room) => CheckDoorway(room, false);

    [Test]
    public void GiantBowsBehindTheDoorFrameThroughoutHandoff() => CheckDoorway(2, true);

    static void CheckDoorway(int room, bool checkBow)
    {
        var root = new GameObject("Doorway verification", typeof(RectTransform), typeof(Canvas));
        var inactive = new GameObject("Inactive delivery dependencies");
        inactive.SetActive(false);
        var cameraNode = new GameObject("Verification camera", typeof(Camera));
        var art = ScriptableObject.CreateInstance<Stage1DeliveryArt>();
        var motion = ScriptableObject.CreateInstance<DeliveryFirstPersonMotionPack>();
        var pack = ScriptableObject.CreateInstance<DeliveryAssetPack>();
        var transparent = new Texture2D(1, 1);
        transparent.SetPixel(0, 0, Color.clear);
        transparent.Apply();
        var placeholder = Sprite.Create(transparent, new Rect(0, 0, 1, 1), Vector2.one * .5f);
        object doorway = null;
        RenderTexture target = null;
        var type = typeof(StudioFirstPersonHandOff).Assembly.GetType("CookAndRun.Delivery.StudioGuestDoorway", true);
        try
        {
            var scene = inactive.AddComponent<Stage1DeliveryController>();
            scene.firstPerson = inactive.AddComponent<DeliveryFirstPersonPresentation>();
            scene.view = inactive.AddComponent<TutorialDeliveryView>();
            art.playerHands = motion;
            motion.handoff = new[] { placeholder, placeholder, placeholder, placeholder };
            motion.handGripPixels = new Vector2[4];
            pack.envelope = placeholder;
            scene.firstPerson.stage1Art = art;
            scene.view.assetPack = pack;
            var desk = (RectTransform)root.transform;
            desk.sizeDelta = new Vector2(1280, 720);
            root.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            doorway = Activator.CreateInstance(type, BindingFlags.Instance | BindingFlags.NonPublic,
                null, new object[] { desk, room, scene }, null);
            type.GetMethod("Swing", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(doorway, new object[] { 1f });
            // 제2대기실은 실제 수령 때 문틀을 짚고 숙이는 자세도 함께 확인한다.
            if (room == 2 && !checkBow)
                type.GetMethod("Handoff", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(doorway, new object[] { .68f });
            var leaf = root.transform.Find("Doorway/DoorLeaf").GetComponent<RawImage>();
            Canvas.ForceUpdateCanvases();
            Assert.IsFalse(leaf.canvasRenderer.hasRectClipping,
                "maskable=false만 설정하면 이전 RectMask2D 등록이 남는다. 문 밑부분이 바닥선에서 잘리지 않도록 등록까지 해제해야 한다.");
            var opening = (RectTransform)leaf.transform.parent;
            Assert.That(leaf.rectTransform.anchoredPosition.x, Is.EqualTo(opening.rect.xMin).Within(.001f),
                "실제 제1·2·3대기실의 경첩 축이 각 문의 왼쪽 문틀에 붙어 있어야 한다.");
            var atlas = (Texture2D)leaf.texture;
            int left = Mathf.RoundToInt(leaf.uvRect.x * atlas.width);
            int bottom = Mathf.RoundToInt(leaf.uvRect.y * atlas.height);
            int width = Mathf.RoundToInt(leaf.uvRect.width * atlas.width);
            int height = Mathf.RoundToInt(leaf.uvRect.height * atlas.height);
            int last = -1, lowest = height;
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    if (atlas.GetPixel(left + x, bottom + y).a > .5f)
                    {
                        last = Mathf.Max(last, x);
                        lowest = Mathf.Min(lowest, y);
                    }
            float edge = leaf.rectTransform.anchoredPosition.x +
                (last + 1 - leaf.rectTransform.pivot.x * width) * leaf.rectTransform.sizeDelta.x / width;
            Assert.Less(edge, -opening.rect.width * .25f, "실제 현관에서도 문짝과 손잡이가 인물 앞의 중앙 영역을 침범하면 안 된다.");
            float bottomEdge = leaf.rectTransform.anchoredPosition.y +
                (lowest - leaf.rectTransform.pivot.y * height) * leaf.rectTransform.sizeDelta.y / height;
            Assert.Less(bottomEdge, opening.rect.yMin - 10,
                "열린 문 앞쪽 아랫모서리는 문턱보다 앞의 바닥으로 내려와야 하며 수평으로 잘리면 안 된다.");
            Assert.NotNull(root.transform.Find("Doorway/Resident").GetComponent<Image>().sprite);

            var output = Environment.GetEnvironmentVariable("COOKANDRUN_DOOR_CAPTURE_DIR");
            var camera = cameraNode.GetComponent<Camera>();
            if ((checkBow || !string.IsNullOrEmpty(output)) && SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
            {
                foreach (var child in root.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = 31;
                camera.transform.position = new Vector3(0, 0, -1000);
                camera.orthographic = true;
                camera.orthographicSize = 360;
                camera.nearClipPlane = .1f;
                camera.farClipPlane = 2000;
                camera.cullingMask = 1 << 31;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Color.black;
                target = new RenderTexture(1280, 720, 24);
                camera.targetTexture = target;
                if (!checkBow) Capture(camera, output, $"Room{room}-Open");
            }
            if (checkBow)
            {
                var guest = opening.Find("Resident").GetComponent<Image>();
                var reach = StudioCast.Load().Guest(2, StudioGuestPose.Reach);
                var body = guest.rectTransform;
                var initialScale = body.localScale;
                var initialPosition = body.anchoredPosition;
                var lowerLip = body.anchoredPosition.y + body.rect.height * body.localScale.y * (1 - 195 / 400f);
                Assert.Greater(lowerLip, opening.rect.height, "열린 입 아래쪽까지 윗문틀 뒤에 있어야 한다.");
                var handoff = type.GetMethod("Handoff", BindingFlags.Instance | BindingFlags.NonPublic);
                foreach (float time in new[] { 0f, .06f, .12f, .2f, .3f, .4f, .68f, .82f, 1f })
                {
                    handoff.Invoke(doorway, new object[] { time });
                    Assert.That(opening.GetComponent<RectMask2D>().padding, Is.EqualTo(Vector4.zero), $"문틀 고정 t={time}");
                    CollectionAssert.AreEqual(new[] { guest }, opening.GetComponentsInChildren<Image>(), $"겹치지 않는 전신 한 장 t={time}");
                    Assert.AreSame(reach, guest.sprite);
                    Assert.AreEqual(1f, guest.color.a);
                    Assert.IsTrue(guest.maskable);
                    Assert.Less(body.GetSiblingIndex(), leaf.transform.GetSiblingIndex());
                    Assert.AreEqual(body.localScale.x, body.localScale.y);
                    Assert.That(body.anchoredPosition.y + body.rect.height * body.localScale.y * (9f/400), Is.EqualTo(0).Within(.01f));
                    if (time == 0)
                    {
                        Assert.AreEqual(initialScale, body.localScale);
                        Assert.AreEqual(initialPosition, body.anchoredPosition, "건네기 시작하는 프레임에서 인물 위치가 튀지 않는다.");
                    }
                    if (target == null) continue;
                    if (time == .68f)
                    {
                        var visible = Capture(camera, output, "Room2-Bow68");
                        guest.enabled = false;
                        var empty = Capture(camera, null, null);
                        guest.enabled = true;
                        AssertPixelsInsideDoor(camera, opening, visible, empty);
                        foreach (var point in new[] { new Vector2(82, 32), new Vector2(239, 149), new Vector2(202, 287) })
                        {
                            var rect = guest.rectTransform.rect;
                            var local = rect.min + Vector2.Scale(rect.size, new Vector2(point.x / 320, 1 - point.y / 400));
                            var screen = camera.WorldToScreenPoint(guest.rectTransform.TransformPoint(local));
                            int pixel = Mathf.FloorToInt(screen.y) * target.width + Mathf.FloorToInt(screen.x);
                            Assert.AreNotEqual(empty[pixel], visible[pixel], $"문짝 뒤로 가려지면 안 되는 손마디·눈·빈손 원화 좌표 {point}");
                        }
                    }
                    else if (!string.IsNullOrEmpty(output))
                        Capture(camera, output, "Room2-Bow" + Mathf.RoundToInt(time * 100).ToString("D2"));
                }
            }
        }
        finally
        {
            if (doorway != null)
                foreach (var sprite in (System.Collections.Generic.List<Sprite>)type.GetField("owned", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(doorway))
                    Object.DestroyImmediate(sprite);
            Object.DestroyImmediate(root);
            Object.DestroyImmediate(inactive);
            Object.DestroyImmediate(cameraNode);
            if (target != null) Object.DestroyImmediate(target);
            Object.DestroyImmediate(art);
            Object.DestroyImmediate(motion);
            Object.DestroyImmediate(pack);
            Object.DestroyImmediate(placeholder);
            Object.DestroyImmediate(transparent);
        }
    }

    static Color32[] Capture(Camera camera, string output, string name)
    {
        Canvas.ForceUpdateCanvases();
        camera.Render();
        var target = camera.targetTexture;
        var active = RenderTexture.active;
        var texture = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
        try
        {
            RenderTexture.active = target;
            texture.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            texture.Apply();
            if (!string.IsNullOrEmpty(output))
            {
                Directory.CreateDirectory(output);
                File.WriteAllBytes(Path.Combine(output, name + ".png"), texture.EncodeToPNG());
            }
            return texture.GetPixels32();
        }
        finally
        {
            RenderTexture.active = active;
            Object.DestroyImmediate(texture);
        }
    }

    static void AssertPixelsInsideDoor(Camera camera, RectTransform opening, Color32[] visible, Color32[] empty)
    {
        var min = camera.WorldToScreenPoint(opening.TransformPoint(opening.rect.min));
        var max = camera.WorldToScreenPoint(opening.TransformPoint(opening.rect.max));
        int width = camera.targetTexture.width, inside = 0, outside = 0;
        for (int pixel = 0; pixel < visible.Length; pixel++)
        {
            var a = visible[pixel];
            var b = empty[pixel];
            if (a.r == b.r && a.g == b.g && a.b == b.b) continue;
            int x = pixel % width, y = pixel / width;
            if (x < min.x - 1 || x > max.x + 1 || y < min.y - 1 || y > max.y + 1) outside++;
            else inside++;
        }
        Assert.Greater(inside, 1000, "실제로 숙인 인물이 문 안에 렌더되어야 한다.");
        Assert.Zero(outside, "인물이 숙일 때 문설주·바닥·복도 외벽을 덮으면 안 된다.");
    }
}

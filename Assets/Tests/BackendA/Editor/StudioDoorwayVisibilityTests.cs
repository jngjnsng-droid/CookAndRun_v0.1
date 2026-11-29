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
    public void ActualDoorwayKeepsTheOpenedLeafAwayFromTheResident(int room)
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
            if (room == 2)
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
            if (!string.IsNullOrEmpty(output) && SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
            {
                foreach (var child in root.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = 31;
                var camera = cameraNode.GetComponent<Camera>();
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
                Canvas.ForceUpdateCanvases();
                camera.Render();
                var previous = RenderTexture.active;
                RenderTexture.active = target;
                var capture = new Texture2D(1280, 720, TextureFormat.RGB24, false);
                capture.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                capture.Apply();
                RenderTexture.active = previous;
                Directory.CreateDirectory(output);
                File.WriteAllBytes(Path.Combine(output, $"Room{room}-Open.png"), capture.EncodeToPNG());
                Object.DestroyImmediate(capture);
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
}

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
        Texture2D atlas = null;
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
            if (room == 3)
            {
                scene.firstPerson.stage3Art = UnityEditor.AssetDatabase.LoadAssetAtPath<Stage3DeliveryArt>(
                    "Assets/Sprites/Stage3/Delivery/Stage3DeliveryArt.asset");
                scene.view.assetPack = UnityEditor.AssetDatabase.LoadAssetAtPath<DeliveryAssetPack>(
                    "Assets/Sprites/Common/Delivery/DeliveryAssetPack.asset");
                Assert.NotNull(scene.firstPerson.stage3Art.playerHands);
                Assert.NotNull(scene.view.assetPack.envelope);
            }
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
            atlas = StudioDoorFramesTests.ReadSourcePixels(leaf);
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
            if (room != 3) Assert.IsNull(opening.Find("DiscoveryBubble"));
            if (room == 2)
            {
                Assert.That(bottomEdge, Is.EqualTo(opening.rect.yMin).Within(.01f));
                Assert.NotNull(opening.Find("Resident").GetComponent<RawImage>().texture);
            }
            else
            {
                Assert.Less(bottomEdge, opening.rect.yMin - 10);
                Assert.NotNull(opening.Find("Resident").GetComponent<Image>().sprite);
            }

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
            if (room == 3)
            {
                var advance = type.GetMethod("AdvanceOpening", BindingFlags.Instance | BindingFlags.NonPublic);
                var actor = opening.Find("Resident").GetComponent<Image>();
                var cue = opening.Find("DiscoveryBubble").GetComponent<RawImage>();
                Assert.IsFalse(cue.enabled);
                Assert.IsFalse(cue.raycastTarget);
                Assert.AreSame(Resources.Load<Texture2D>("Stage5/MiniatureCity/LeeSooGeun_DiscoveryBubble"), cue.texture);
                int blinkCount = 0;
                bool wasVisible = false;
                var initialFace = actor.sprite;
                Assert.AreEqual("LeeSooGeun_Idle", initialFace.texture.name);
                var roomImage = opening.Find("Inside").GetComponent<RawImage>();
                Assert.AreEqual("Room3CarpetInterior", roomImage.texture.name);
                Assert.AreEqual(TextureWrapMode.Clamp, roomImage.texture.wrapModeV);
                var sill = opening.Find("DoorSill").GetComponent<RawImage>();
                Assert.AreEqual("Room3DoorSill", sill.texture.name);
                Assert.IsFalse(sill.raycastTarget);
                Assert.Less(sill.transform.GetSiblingIndex(), leaf.transform.GetSiblingIndex());
                var hall = root.transform.Find("StudioHall").GetComponent<RawImage>();
                Assert.AreSame(Resources.Load<Texture2D>("Stage5/StudioHall"), hall.texture);
                Assert.AreEqual(new Rect(0, 0, 1, 1), hall.uvRect);
                Assert.IsNull(root.transform.Find("HallEnd"), "제3대기실 오른쪽에 파노라마 전체를 반사하면 문과 명패도 복제된다.");
                float previousU = 2132f / 2172f;
                float rightEdge = hall.rectTransform.rect.xMin + previousU * hall.rectTransform.rect.width;
                for (int i = 0; i <= 4; i++)
                {
                    bool isCap = i == 4;
                    var strip = hall.transform.Find(isCap ? "EndWallCap" : "EndWallStrip" + i).GetComponent<RawImage>();
                    Assert.AreSame(hall.texture, strip.texture);
                    var uv = strip.uvRect;
                    Assert.That(uv.x, Is.EqualTo(previousU).Within(.00001f));
                    previousU = uv.x + uv.width;
                    Assert.That(Mathf.Min(uv.x, previousU), Is.EqualTo((isCap ? 2132f : 2104f) / 2172f).Within(.00001f));
                    Assert.That(Mathf.Max(uv.x, previousU), Is.EqualTo(isCap ? 1f : 2132f / 2172f).Within(.00001f));
                    Assert.AreEqual(0f, uv.y);
                    Assert.AreEqual(1f, uv.height);
                    var rect = strip.rectTransform;
                    Assert.That(rect.anchoredPosition.x + rect.rect.xMin, Is.EqualTo(rightEdge).Within(.01f));
                    Assert.That(rect.rect.width, Is.EqualTo(hall.rectTransform.rect.width * Mathf.Abs(uv.width)).Within(.01f));
                    rightEdge = rect.anchoredPosition.x + rect.rect.xMax;
                }
                // 복도 파노라마의 세 번째 창 전체가 문 안쪽 배경 등에 가려지면 안 된다.
                var hallRect = hall.rectTransform.rect;
                float pixelScale = hallRect.width / 2172f;
                var window = new Rect(hallRect.xMin + 1431 * pixelScale, hallRect.yMax - 523 * pixelScale,
                    458 * pixelScale, 180 * pixelScale);
                foreach (var graphic in hall.GetComponentsInChildren<Graphic>())
                {
                    if (graphic == hall) continue;
                    var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(hall.rectTransform, graphic.rectTransform);
                    var area = Rect.MinMaxRect(bounds.min.x, bounds.min.y, bounds.max.x, bounds.max.y);
                    Assert.IsFalse(window.Overlaps(area), $"{graphic.name}이(가) 제3대기실 창문을 가립니다.");
                }
                foreach (var image in root.GetComponentsInChildren<RawImage>(true))
                {
                    Assert.AreNotEqual("Room3TownEyeLevel", image.texture?.name);
                    Assert.AreNotEqual("Room3City", image.texture?.name);
                }
                Assert.IsNull(opening.Find("Masonry"));
                Assert.Less(roomImage.transform.GetSiblingIndex(), sill.transform.GetSiblingIndex());
                Assert.Less(sill.transform.GetSiblingIndex(), actor.transform.GetSiblingIndex());
                Assert.Less(actor.transform.GetSiblingIndex(), leaf.transform.GetSiblingIndex());
                var plate = roomImage.rectTransform;
                var planted = Rect.PointToNormalized(plate.rect, plate.InverseTransformPoint(actor.rectTransform.position));
                Vector2 initialFoot = actor.rectTransform.position;
                Vector2 footOnSill = sill.rectTransform.pivot;
                Assert.That(footOnSill.x, Is.InRange(.05f, .95f));
                Assert.That(footOnSill.y, Is.InRange(.15f, .85f));
                float initialHeight = actor.rectTransform.rect.height * opening.localScale.y;
                float lastHeight = 0;
                Vector2 carpetMark = plate.rect.min + Vector2.Scale(plate.rect.size, planted + new Vector2(-.004f, .0025f));
                Vector2 footToCarpet = (Vector2)plate.TransformPoint(carpetMark) - initialFoot;
                Assert.That(initialFoot.y, Is.EqualTo(desk.rect.yMin + desk.rect.height * .085f).Within(.05f));
                // 실내 원화의 상단 몰딩과 걸레받이가 복도 원화에 실제로 그려진 높이(위에서부터 픽셀).
                var trimRows = new[] { new Vector2(402, 441), new Vector2(602, 500), new Vector2(628, 508) };
                Assert.AreSame(actor.transform.parent, plate.parent);
                Assert.AreEqual(Vector3.one, plate.localScale);
                Assert.IsFalse(roomImage.raycastTarget);
                var projectedSizes = new Vector2[70];
                var screenRect = Rect.MinMaxRect(-640, -360, 640, 360);
                for (int frame = 0; frame <= 69; frame++)
                {
                    float seconds = frame / 12f;
                    bool ready = (bool)advance.Invoke(doorway, new object[] { seconds });
                    Assert.AreEqual(seconds >= 5.67f, ready);
                    Assert.GreaterOrEqual(hall.rectTransform.TransformPoint(new Vector2(rightEdge, 0)).x, screenRect.xMax);
                    float projectedHeight = actor.rectTransform.rect.height * opening.localScale.y;
                    Assert.GreaterOrEqual(projectedHeight + .001f, lastHeight);
                    if (seconds <= 2.30f)
                        Assert.That(projectedHeight, Is.EqualTo(initialHeight).Within(.01f));
                    bool visible = cue.enabled && cue.color.a > .1f;
                    if (visible)
                    {
                        Assert.That(seconds, Is.InRange(.78f, 2.30f));
                        Assert.That(projectedHeight, Is.EqualTo(initialHeight).Within(.01f));
                        Assert.That(cue.rectTransform.position.x, Is.EqualTo(actor.rectTransform.position.x).Within(.01f));
                        Assert.Greater(cue.rectTransform.position.y, actor.rectTransform.position.y + projectedHeight * (220f / 384f));
                        if (!wasVisible) blinkCount++;
                    }
                    wasVisible = visible;
                    float interiorWidth = plate.TransformVector(Vector2.right * plate.rect.width).magnitude;
                    Vector2 foot = actor.rectTransform.position;
                    Assert.That(foot.x, Is.EqualTo(screenRect.center.x).Within(.05f));
                    Vector2 projectedMark = plate.TransformPoint(carpetMark);
                    Assert.Less(Vector2.Distance(projectedMark - foot, footToCarpet * (projectedHeight / initialHeight)), .05f);
                    Vector2 doorwayContact = plate.TransformPoint(plate.rect.min + Vector2.Scale(plate.rect.size, Rect.PointToNormalized(roomImage.uvRect, planted)));
                    Assert.That(doorwayContact.x, Is.EqualTo(foot.x).Within(.05f));
                    Vector2 surfaceContact = sill.rectTransform.TransformPoint(
                        sill.rectTransform.rect.min + Vector2.Scale(sill.rectTransform.rect.size, footOnSill));
                    Assert.Less(Vector2.Distance(foot, surfaceContact), .05f, $"문턱을 벗어난 발 {frame}");
                    Assert.IsTrue(screenRect.Contains(foot));
                    if (seconds <= 2.30f)
                        Assert.That(foot.y, Is.EqualTo(initialFoot.y).Within(.05f));
                    projectedSizes[frame] = new Vector2(interiorWidth, projectedHeight);
                    Vector2 doorLo = opening.TransformPoint(opening.rect.min), doorHi = opening.TransformPoint(opening.rect.max);
                    Vector2 backdropLo = plate.TransformPoint(plate.rect.min), backdropHi = plate.TransformPoint(plate.rect.max);
                    Vector2 visibleLo = Vector2.Max(doorLo, screenRect.min), visibleHi = Vector2.Min(doorHi, screenRect.max);
                    Assert.LessOrEqual(backdropLo.x, visibleLo.x + .1f);
                    foreach (var row in trimRows)
                    {
                        float roomY = plate.rect.yMax - row.x * plate.rect.height / roomImage.texture.height;
                        float hallY = hallRect.yMax - row.y * pixelScale;
                        float doorTrim = plate.TransformPoint(new Vector2(0, roomY)).y;
                        float windowTrim = hall.rectTransform.TransformPoint(new Vector2(0, hallY)).y;
                        float pixelsOnScreen = hall.rectTransform.TransformVector(Vector2.up * pixelScale).magnitude;
                        Assert.That(doorTrim, Is.EqualTo(windowTrim).Within(pixelsOnScreen * .55f),
                            $"문과 큰 창의 장식선 {row.x}px, 프레임 {frame}");
                    }
                    float backOfSill = sill.rectTransform.TransformPoint(sill.rectTransform.rect.max).y;
                    Assert.LessOrEqual(backdropLo.y, Mathf.Max(visibleLo.y, backOfSill) + .1f);
                    Assert.GreaterOrEqual(backdropHi.x, visibleHi.x - .1f);
                    Assert.GreaterOrEqual(backdropHi.y, visibleHi.y - .1f);
                    lastHeight = projectedHeight;
                    if (target != null && !string.IsNullOrEmpty(output))
                    {
                        camera.transform.position = new Vector3(0, 0, -1000);
                        Capture(camera, output, $"Room3-Approach{frame:D2}");
                    }
                }
                Assert.AreEqual(3, blinkCount);
                Assert.IsFalse(cue.enabled);
                Assert.AreEqual(new Rect(0, 0, 1, 1), roomImage.uvRect);
                Assert.That(lastHeight / initialHeight, Is.EqualTo(253f / 4.68f).Within(.01f));
                Assert.That(lastHeight * 220f / 384f / screenRect.height, Is.InRange(.64f, .70f));
                Assert.IsNotNull(roomImage.material);
                Assert.AreEqual("CookAndRun/Stage5 Room Carpet", roomImage.material.shader.name);
                Vector2 wide = projectedSizes[0], close = projectedSizes[projectedSizes.Length - 1];
                Assert.That(close.x / wide.x, Is.EqualTo(close.y / wide.y).Within(.01f));
                Assert.That(plate.rect.width / plate.rect.height,
                    Is.EqualTo((float)roomImage.texture.width / roomImage.texture.height).Within(.0001f));
                for (int frame = 0; frame < projectedSizes.Length; frame++)
                {
                    var size = projectedSizes[frame];
                    Assert.That(size.x / wide.x, Is.EqualTo(size.y / wide.y).Within(.001f), $"인물과 배경 확대율 {frame}");
                }
                type.GetMethod("Handoff", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(doorway, new object[] { .462f });
                var parcel = root.transform.Find("CarriedBag");
                Assert.IsTrue(parcel.gameObject.activeSelf);
                Vector2 hand = actor.rectTransform.TransformPoint(new Vector2(-2, 65) * actor.rectTransform.rect.height / 384f);
                Assert.Less(Vector2.Distance(hand, parcel.position), .1f);
                type.GetMethod("Handoff", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(doorway, new object[] { .7f });
                Assert.AreEqual("LeeSooGeun_Receive", actor.sprite.texture.name);
                Assert.IsFalse(root.transform.Find("CarriedBag").gameObject.activeSelf);
                foreach (float progress in new[] { 0f, .25f, .46f, .47f, .75f, 1f })
                {
                    type.GetMethod("Handoff", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(doorway, new object[] { progress });
                    Vector2 foot = actor.rectTransform.position;
                    Assert.Less(Vector2.Distance(foot, sill.rectTransform.position), .05f, $"봉투 수령 중 문턱 접점 {progress}");
                    Assert.IsTrue(screenRect.Contains(foot));
                    if (target != null && !string.IsNullOrEmpty(output))
                        Capture(camera, output, $"Room3-Parcel{Mathf.RoundToInt(progress * 100):D3}");
                }
                var speech = root.transform.Find("Reaction/Line").GetComponent<Text>();
                type.GetMethod("Greet", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(doorway, null);
                Assert.AreEqual("저 잘 보이시죠?", speech.text);
                if (target != null && !string.IsNullOrEmpty(output)) Capture(camera, output, "Room3-Greeting");

                // 정상 전달, 잘못된 음식, 결제 오류 각각의 대사와 표정을 함께 검증한다.
                var order = new DeliveryOrder { orderId = "room3", customerId = "guest", destinationId = "studio",
                    required = DeliveryAction.Hand };
                order.expected.foods.Add(new Amount("cola", "콜라"));
                foreach (var outcome in new[] { "Success", "WrongFood", "WrongPayment" })
                {
                    var session = new DeliverySession();
                    Assert.IsTrue(session.AddOrder(order));
                    var bag = new Bag { id = "bag" };
                    bag.contents.foods.Add(new Amount(outcome == "WrongFood" ? "fries" : "cola", "음식"));
                    Assert.IsTrue(session.AddBag(bag));
                    var payment = outcome == "WrongPayment" ? DeliveryPayment.Cash : DeliveryPayment.Prepaid;
                    Assert.IsTrue(session.TryDeliverAccepted(order.orderId, bag.id, DeliveryAction.Hand, session.Revision,
                        true, null, null, out var result, out var rejection, chosenPayment: payment), rejection);
                    bool success = outcome == "Success";
                    Assert.AreEqual(success, result.Success);
                    type.GetMethod("React", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(doorway, new object[] { result });
                    type.GetMethod("TickGuest", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(doorway, new object[] { .67f });
                    Assert.AreEqual(success ? "딱 제 거네요! 감독님,\n한입만 먹고 갈게요!" : "잠깐만요! 제가 주문한 거랑\n다른데요?", speech.text);
                    Assert.AreEqual(success ? "LeeSooGeun_Dance" : "LeeSooGeun_Disappointed", actor.sprite.texture.name);
                    if (target != null && !string.IsNullOrEmpty(output)) Capture(camera, output, "Room3-" + outcome);
                }
                var retreat = type.GetMethod("Retreat", BindingFlags.Instance | BindingFlags.NonPublic);
                foreach (var progress in new[] { 0f, .5f, 1f })
                {
                    retreat.Invoke(doorway, new object[] { progress });
                    Assert.IsFalse(cue.enabled);
                }
            }
            if (checkBow)
            {
                var guest = opening.Find("Resident").GetComponent<RawImage>();
                var body = guest.rectTransform;
                var initial = guest.uvRect;
                var handoff = type.GetMethod("Handoff", BindingFlags.Instance | BindingFlags.NonPublic);
                foreach (float time in new[] { 0f, .06f, .12f, .2f, .3f, .4f, .68f, .82f, 1f })
                {
                    handoff.Invoke(doorway, new object[] { time });
                    Assert.That(opening.GetComponent<RectMask2D>().padding, Is.EqualTo(Vector4.zero), $"문틀 고정 t={time}");
                    Assert.AreEqual(opening.rect.size, body.rect.size);
                    Assert.AreEqual(Vector2.zero, body.anchoredPosition);
                    Assert.AreEqual(Vector3.one, body.localScale);
                    Assert.AreEqual(1f, guest.color.a);
                    Assert.IsTrue(guest.maskable);
                    Assert.Less(body.GetSiblingIndex(), leaf.transform.GetSiblingIndex());
                    if (time == 0) Assert.AreEqual(initial, guest.uvRect);
                    if (time >= .2f) Assert.AreNotEqual(initial, guest.uvRect);
                    if (target == null) continue;
                    if (time == .68f)
                    {
                        var visible = Capture(camera, output, "Room2-Bow68");
                        guest.enabled = false;
                        var empty = Capture(camera, null, null);
                        guest.enabled = true;
                        AssertPixelsInsideDoor(camera, opening, visible, empty);
                        foreach (var point in new[] { new Vector2(162, 100), new Vector2(140, 140), new Vector2(174, 265) })
                        {
                            var rect = guest.rectTransform.rect;
                            var local = rect.min + Vector2.Scale(rect.size, new Vector2(point.x / 224, 1 - point.y / 392));
                            var screen = camera.WorldToScreenPoint(guest.rectTransform.TransformPoint(local));
                            int pixel = Mathf.FloorToInt(screen.y) * target.width + Mathf.FloorToInt(screen.x);
                            Assert.AreNotEqual(empty[pixel], visible[pixel], $"문짝 뒤로 가려지면 안 되는 눈·입·손 원화 좌표 {point}");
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
            Object.DestroyImmediate(atlas);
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

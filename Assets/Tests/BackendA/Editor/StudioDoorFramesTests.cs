using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

public sealed class StudioDoorFramesTests
{
    [TestCase(1, 126, 198)]
    [TestCase(2, 112, 196)]
    [TestCase(3, 134, 197)]
    public void SeparateThickDoorPosesKeepTheirHingeFixedAndCloseInReverse(int room, float width, float height)
    {
        var node = new GameObject("Door", typeof(RectTransform), typeof(RawImage));
        Texture2D atlas = null;
        try
        {
            var image = node.GetComponent<RawImage>();
            var type = System.Type.GetType("CookAndRun.Delivery.StudioDoorFrames, CookAndRun.Delivery.Unity", true);
            var frames = System.Activator.CreateInstance(type, BindingFlags.Instance | BindingFlags.NonPublic,
                null, new object[] { image, room, new Vector2(width, height) * 2.85f }, null);
            var setOpen = type.GetMethod("SetOpen", BindingFlags.Instance | BindingFlags.NonPublic);
            atlas = ReadSourcePixels(image);
            Assert.NotNull(atlas, "문 열림 원화 리소스가 필요하다.");
            Assert.AreEqual(room == 2 ? 1872 : 1254, atlas.width);
            Assert.AreEqual(room == 2 ? 1568 : 1254, atlas.height);
            Assert.IsFalse(image.maskable);
            var hinge = image.rectTransform.anchoredPosition;
            Assert.That(hinge.x, Is.EqualTo(-width * 2.85f / 2).Within(.001f),
                "세 문의 경첩 축은 각각의 문틀 안쪽 가장자리에 붙어 있어야 한다.");
            var poses = new Rect[room == 2 ? 32 : 4];
            for (int frame = 0; frame < poses.Length; frame++)
            {
                setOpen.Invoke(frames, new object[] { (float)frame / (poses.Length - 1) });
                poses[frame] = image.uvRect;
                Assert.AreEqual(hinge, image.rectTransform.anchoredPosition);
                Assert.AreEqual(Vector3.one, image.rectTransform.localScale);
                if (room != 2) Assert.That(image.uvRect.y, Is.EqualTo((3 - room) / 3f).Within(.001f));
                if (room != 2 && frame > 0) Assert.Greater(poses[frame].x, poses[frame - 1].x);
                Assert.LessOrEqual(image.uvRect.xMax, 1);
                // 실제 알파가 있는 원화인지 확인한다. 투명 셀/검은 바탕으로 대체되면 실패한다.
                int x = Mathf.FloorToInt(image.uvRect.x * atlas.width);
                int y = Mathf.RoundToInt(image.uvRect.y * atlas.height);
                Assert.Less(atlas.GetPixel(x + (room == 2 ? 0 : 5), y + 5).a, .01f);
                if (room == 2)
                {
                    Assert.AreEqual(height * 2.85f, image.rectTransform.rect.height);
                    Assert.AreEqual(1f, atlas.GetPixel(x + 12, y).a);
                    Assert.AreEqual(1f, atlas.GetPixel(x + 12, y + 391).a);
                }
                Assert.Greater(atlas.GetPixel(x + (room == 2 ? 20 : 90), y + 200).a, .9f);
                Assert.Greater(atlas.GetPixel(x + (room == 2 ? 20 : 90), y + 200).r, .02f);
                int frameWidth = Mathf.RoundToInt(image.uvRect.width * atlas.width);
                if (frame == 0)
                {
                    int closedLast = -1;
                    for (int pixel = 0; pixel < frameWidth; pixel++)
                        if (atlas.GetPixel(x + pixel, y + 200).a > .5f) closedLast = pixel;
                    var closedRect = image.rectTransform;
                    float closedRight = closedRect.anchoredPosition.x +
                        (closedLast + 1 - closedRect.pivot.x * frameWidth) * closedRect.sizeDelta.x / frameWidth;
                    Assert.That(closedRight, Is.EqualTo(width * 2.85f / 2).Within(2),
                        "경첩을 문틀에 붙인 뒤에도 닫힌 문의 반대쪽에 틈이 생기면 안 된다.");
                }
                foreach (int hingePixelY in (room == 2 ? new[] { 77, 310 } : new[] { 105, 310 }))
                {
                    int firstOpaque = frameWidth;
                    for (int pixel = 0; pixel < frameWidth; pixel++)
                        if (atlas.GetPixel(x + pixel, y + (room == 2 ? 392 : 418) - hingePixelY).a > .5f)
                        {
                            firstOpaque = pixel;
                            break;
                        }
                    Assert.Less(firstOpaque, frameWidth, "위·아래 경첩 높이에 문 원화가 있어야 한다.");
                    var frameRect = image.rectTransform;
                    float joinedEdge = frameRect.anchoredPosition.x +
                        (firstOpaque - frameRect.pivot.x * frameWidth) * frameRect.sizeDelta.x / frameWidth;
                    Assert.LessOrEqual(joinedEdge, -width * 2.85f / 2 + 1,
                        "열림 각도마다 위·아래 경첩 부분이 문틀에 닿아 있어야 한다.");
                }
            }
            for (int frame = poses.Length - 1; frame >= 0; frame--)
            {
                setOpen.Invoke(frames, new object[] { (float)frame / (poses.Length - 1) });
                Assert.AreEqual(poses[frame], image.uvRect);
                Assert.AreEqual(hinge, image.rectTransform.anchoredPosition);
            }
            setOpen.Invoke(frames, new object[] { -1f });
            Assert.AreEqual(poses[0], image.uvRect);
            setOpen.Invoke(frames, new object[] { 2f });
            Assert.AreEqual(poses[poses.Length - 1], image.uvRect);
            Assert.IsNull(image.GetComponent<BaseMeshEffect>());
            // 손잡이까지 포함한 실제 알파를 검사한다. 최종 컷이 얼굴 앞까지
            // 남아 있는 문제를 피벗/UV만 확인하는 테스트로 놓치지 않도록 한다.
            int left = Mathf.RoundToInt(image.uvRect.x * atlas.width);
            int bottom = Mathf.RoundToInt(image.uvRect.y * atlas.height);
            int cellWidth = Mathf.RoundToInt(image.uvRect.width * atlas.width);
            int cellHeight = Mathf.RoundToInt(image.uvRect.height * atlas.height);
            int first = cellWidth, last = -1;
            for (int y = 0; y < cellHeight; y++)
                for (int x = 0; x < cellWidth; x++)
                    if (atlas.GetPixel(left + x, bottom + y).a > .5f)
                    {
                        first = Mathf.Min(first, x);
                        last = Mathf.Max(last, x);
                    }
            Assert.GreaterOrEqual(last, first);
            Assert.LessOrEqual(last - first + 1, 55, "최종 문 실루엣은 닫힌 문의 1/4 이하여야 한다.");
            var rect = image.rectTransform;
            float rightEdge = rect.anchoredPosition.x +
                (last + 1 - rect.pivot.x * cellWidth) * rect.sizeDelta.x / cellWidth;
            Assert.Less(rightEdge, -width * 2.85f * .25f,
                "완전히 열린 문과 손잡이는 출입구 왼쪽 1/4 안에 머물러 인물을 가리지 않아야 한다.");
        }
        finally { Object.DestroyImmediate(atlas); Object.DestroyImmediate(node); }
    }
    // 플레이용 텍스처에 CPU 복사본을 상주시킬 필요 없이 에디터에서 원화 알파를 검사한다.
    internal static Texture2D ReadSourcePixels(RawImage image)
    {
        var source = UnityEditor.AssetDatabase.GetAssetPath(image.texture);
        var pixels = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        pixels.LoadImage(System.IO.File.ReadAllBytes(source));
        return pixels;
    }
}

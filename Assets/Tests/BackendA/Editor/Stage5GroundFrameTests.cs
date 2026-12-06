using System.Reflection;
using CookAndRun.Delivery;
using NUnit.Framework;
using UnityEngine;

public sealed class Stage5GroundFrameTests
{
    [Test]
    public void ProneShoesExtendPastTheCellBoundaryWithoutBeingCutOff()
    {
        var root = new GameObject("Ground frame verification");
        try
        {
            var hall = root.AddComponent<StudioDeliveryHall>();
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            typeof(StudioDeliveryHall).GetMethod("LoadCourierGroundFrames", flags).Invoke(hall, null);
            var frames = (Sprite[])typeof(StudioDeliveryHall).GetField("courierGroundFrames", flags).GetValue(hall);
            Assert.AreEqual(18, frames.Length);
            Assert.AreEqual("CourierGroundV8", frames[5].texture.name);
            Assert.Less(frames[5].rect.xMin, 1280, "엎드린 뒷신발은 6번째 셀 왼쪽에도 이어진다.");
            Assert.Less(frames[5].rect.xMin, 1272, "경계 밖의 신발 끝까지 보존한다.");
            Assert.Less(frames[5].texture.GetPixel(0, 0).a, .01f);
            foreach (var frame in frames)
            {
                Assert.NotNull(frame);
                Assert.Greater(frame.rect.width, 100);
                Assert.Less(frame.rect.width, 256, "이웃 캐릭터가 섞이지 않는다.");
            }
        }
        finally { Object.DestroyImmediate(root); }
    }
}

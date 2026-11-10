using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public sealed class StageFailureScreenTests
{
    [Test]
    public void FailureViewUsesSixFixedCellsBlackBackdropAndTwoActions()
    {
        var type = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("CookAndRun.Presentation.StageFailureScreen")).First(t => t != null);
        var root = new GameObject("FailureTest");
        try
        {
            var screen = root.AddComponent(type);
            type.GetMethod("Build", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(screen, null);
            var frames = (Sprite[])type.GetField("frames", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(screen);
            Assert.AreEqual(6, frames.Length);
            Assert.AreEqual(new Rect(0, 512, 512, 512), frames[0].rect);
            Assert.AreEqual(new Rect(1024, 0, 512, 512), frames[5].rect);
            Assert.IsTrue(frames.All(f => f.pivot == new Vector2(256, 256)));
            Assert.AreEqual(Color.black, root.transform.Find("FailureCanvas/Black").GetComponent<Image>().color);
            var canvas = root.GetComponentInChildren<Canvas>(true);
            Assert.AreEqual(RenderMode.ScreenSpaceOverlay, canvas.renderMode);
            Assert.Less(canvas.sortingOrder, 32767);
            var buttons = root.GetComponentsInChildren<Button>(true);
            Assert.AreEqual(2, buttons.Length);
            CollectionAssert.AreEquivalent(new[] { "재도전", "스테이지 선택" }, buttons.Select(b => b.GetComponentInChildren<Text>().text));
            Assert.IsTrue(buttons.All(b => b.GetComponentInChildren<Text>().font != null));
            // 생성한 스프라이트는 에디터 테스트에서 즉시 정리한다.
            foreach (var frame in frames) Object.DestroyImmediate(frame);
        }
        finally { Object.DestroyImmediate(root); }
    }
}

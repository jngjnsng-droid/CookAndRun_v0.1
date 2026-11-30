using System.IO;
using System.Linq;
using System.Reflection;
using CookAndRun.Delivery;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public sealed class OrderHudLayoutTests
{
    [Test]
    public void TimerArtworkHasTransparentGuttersAndCompleteDigits()
    {
        var texture = new Texture2D(2, 2);
        texture.LoadImage(File.ReadAllBytes("Assets/Resources/OrderHudArt/TimerDigits.png"));
        try
        {
            Assert.Less(texture.GetPixel(320, 800).a, .1f, "숫자 사이 배경이 투명해야 한다.");
            Assert.Greater(texture.GetPixel(100, 810).a, .8f, "첫 숫자가 보여야 한다.");
            Assert.Greater(texture.GetPixel(750, 170).a, .8f, "콜론이 보여야 한다.");
        }
        finally { Object.DestroyImmediate(texture); }
    }

    [Test]
    public void ExpandedOrderHeaderKeepsItsArtworkProportions()
    {
        var panel = new GameObject("OrderPanel", typeof(RectTransform), typeof(Image), typeof(Stage1OrderBoard));
        try
        {
            var legacy = Child(panel.transform, "Legacy").gameObject.AddComponent<Text>();
            var closeObject = Child(panel.transform, "Close").gameObject;
            closeObject.AddComponent<Image>();
            var close = closeObject.AddComponent<Button>();
            panel.GetComponent<Stage1OrderBoard>().Initialize(null, legacy, close);
            var sprite = close.GetComponent<Image>().sprite;
            Assert.NotNull(sprite);
            float artworkRatio = sprite.rect.width / sprite.rect.height;
            float displayedRatio = ((RectTransform)close.transform).rect.width / ((RectTransform)close.transform).rect.height;
            Assert.AreEqual(artworkRatio, displayedRatio, .03f);
        }
        finally { Object.DestroyImmediate(panel); }
    }

    [Test]
    public void CookingOrderTextKeepsFoodAndOmitsDeliveryRequests()
    {
        var data = AssetDatabase.LoadAssetAtPath<TutorialDeliveryData>("Assets/Codes/BackendB/TutorialZeroCola.asset");
        Assert.IsNotNull(data);
        var cooking = SchoolOrderWording.Describe(data.order, true, false);
        var delivery = SchoolOrderWording.Describe(data.order);
        StringAssert.Contains("햄버거", cooking);
        StringAssert.Contains("콜라", cooking);
        StringAssert.Contains("감자튀김", cooking);
        StringAssert.StartsWith(cooking, delivery);
        Assert.Greater(delivery.Length, cooking.Length);
    }
    [TestCase(1280, 900)]
    [TestCase(800, 600)]
    [TestCase(1920, 1080)]
    public void TimerAndOrderButtonStayInsideScreenWithoutOverlapping(int width, int height)
    {
        var root = new GameObject("HUD", typeof(RectTransform), typeof(Stage1HUD));
        root.SetActive(false);
        try
        {
            var rect = root.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(width, height);
            var hud = root.GetComponent<Stage1HUD>();
            var top = Child(root.transform, "OldTop");
            hud.status = Child(top, "Status").gameObject.AddComponent<Text>();
            hud.orders = Child(root.transform, "OrderButton").gameObject.AddComponent<Button>();
            hud.ordersPanel = Child(root.transform, "OrderPanel").gameObject;
            hud.resultPanel = Child(root.transform, "ResultPanel").gameObject;
            hud.pausePanel = Child(root.transform, "PausePanel").gameObject;
            typeof(Stage1HUD).GetMethod("BuildTimer", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(hud, null);
            hud.RefreshResponsiveLayout();
            var timer = root.transform.Find("중앙 타이머") as RectTransform;
            var button = (RectTransform)hud.orders.transform;
            var panel = (RectTransform)hud.ordersPanel.transform;
            Assert.Greater(button.rect.width / button.rect.height, 3.8f);
            Assert.Less(button.rect.width / button.rect.height, 4.1f);
            if (width >= 900)
                Assert.LessOrEqual(timer.rect.width / 2, width / 2f - button.rect.width - 16);
            else
                Assert.GreaterOrEqual(-button.anchoredPosition.y, 12 + timer.rect.height);
            Assert.LessOrEqual(-button.anchoredPosition.y + button.rect.height, height);
            Assert.LessOrEqual(-panel.anchoredPosition.y + panel.rect.height * panel.localScale.y, height);
            foreach (RectTransform digit in timer)
                Assert.AreEqual(56f, digit.rect.height, .01f, "모든 숫자의 높이가 같아야 한다.");
        }
        finally { Object.DestroyImmediate(root); }
    }

    static RectTransform Child(Transform parent, string name)
    {
        var child = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        child.SetParent(parent, false);
        return child;
    }
}

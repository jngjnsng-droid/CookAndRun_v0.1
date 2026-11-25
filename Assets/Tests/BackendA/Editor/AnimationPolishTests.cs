using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public sealed class AnimationPolishTests
{
    static Type Find(string name) => AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType(name)).First(t=>t!=null);
    const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

    [Test]
    public void RunUsesSixNewFramesInReadingOrderWithConsistentGroundHeight()
    {
        var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Animations/TutorialPlayer_Delivery_Run.anim");
        var keys=AnimationUtility.GetObjectReferenceCurve(clip,AnimationUtility.GetObjectReferenceCurveBindings(clip).Single());
        Assert.AreEqual(6,keys.Length);
        float[] bottoms={47,44,58,62,64,80};
        for(int i=0;i<6;i++)
        {
            var sprite=(Sprite)keys[i].value;
            Assert.IsNotNull(sprite);
            StringAssert.Contains("픽셀 배달원의 6프레임 질주",AssetDatabase.GetAssetPath(sprite).Normalize());
            Assert.AreEqual(new Rect(i%3*512,i<3?512:0,512,512),sprite.rect);
            Assert.AreEqual(-177/196.5f,(bottoms[i]-sprite.pivot.y)/sprite.pixelsPerUnit,.001f);
        }
        Assert.IsTrue(clip.isLooping);
    }

    [Test]
    public void SpeechGrowsWithTextAndKeepsTextInsideBubble()
    {
        var root=new GameObject("LayoutTest",typeof(RectTransform));
        try
        {
            root.GetComponent<RectTransform>().sizeDelta=new Vector2(1280,720);
            var bubble=new GameObject("Bubble",typeof(RectTransform),typeof(Image));bubble.transform.SetParent(root.transform,false);
            var label=new GameObject("Text",typeof(RectTransform),typeof(Text));label.transform.SetParent(bubble.transform,false);
            var text=label.GetComponent<Text>();text.font=CookAndRun.Delivery.DeliveryReadableStyle.GameFont;text.text="출발!";
            var type=Find("CookAndRun.Opening.CutsceneSpeechLayout");
            type.GetMethod("Attach",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{bubble.GetComponent<Image>(),text,null,null,null});
            var layout=bubble.GetComponent(type);var apply=type.GetMethod("Apply",Hidden);
            float shortWidth=bubble.GetComponent<RectTransform>().rect.width;
            Assert.Less(shortWidth,300);
            text.text="오늘은 주문이 정말 많네! 음식을 꼼꼼히 확인하고 안전하게 배달하자.";
            apply.Invoke(layout,null);
            var rect=bubble.GetComponent<RectTransform>();
            Assert.Greater(rect.rect.width,shortWidth);Assert.LessOrEqual(rect.rect.width,460);
            Assert.GreaterOrEqual(text.rectTransform.rect.height,text.preferredHeight-1);
        }
        finally { Object.DestroyImmediate(root); }
    }

    [UnityTest]
    public IEnumerator SkippingDeliveryAnimationAppliesFinalPoseWithoutWaiting()
    {
        yield return new EnterPlayMode();
        var go=new GameObject("SkipTest");
        try
        {
            var type=Find("CookAndRun.Delivery.DeliveryFirstPersonPresentation");var component=go.AddComponent(type);
            type.GetField("skipAnimation",Hidden).SetValue(component,true);
            yield return null;
            float pose=-1;
            var animate=(IEnumerator)type.GetMethod("Animate",Hidden).Invoke(component,new object[]{30f,(Action<float>)(t=>pose=t)});
            Assert.IsFalse(animate.MoveNext());Assert.AreEqual(1,pose);
            var timeline=(IEnumerator)type.GetMethod("Timeline",Hidden).Invoke(component,new object[]{30f,(Action<float>)(t=>pose=t)});
            Assert.IsFalse(timeline.MoveNext());Assert.AreEqual(30,pose);
        }
        finally { Object.DestroyImmediate(go); }
        yield return new ExitPlayMode();
    }
}

using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using CookAndRun.Delivery;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object=UnityEngine.Object;

internal static class OrderPanelReadabilityTests
{
    internal static IEnumerator CheckAllTabs(Stage1HUD hud,Component assembly)
    {
        var run=Object.FindFirstObjectByType<Stage1Run>();Assert.IsNotNull(run);
        int viewed=run.ViewedOrderIndex;
        int revision=run.Batch.Delivery.Revision;
        var before=run.Batch.OrderIds.Select(id=>JsonUtility.ToJson(run.Batch.Delivery.ReadOrder(id))).ToArray();
        for(int i=0;i<run.Batch.OrderIds.Length;i++) {
            hud.ordersPanel.transform.Find("Orders/Order"+i).GetComponent<Button>().onClick.Invoke();
            yield return null;yield return null;
            Check(hud,assembly,run.Batch.Delivery.ReadOrder(run.Batch.OrderIds[i]));
            foreach(int width in new[]{1920,960})Capture("Stage1_Order"+i+"_"+width,width,width*9/16);
        }
        Assert.AreEqual(revision,run.Batch.Delivery.Revision);
        CollectionAssert.AreEqual(before,run.Batch.OrderIds.Select(id=>JsonUtility.ToJson(run.Batch.Delivery.ReadOrder(id))).ToArray());
        hud.ordersPanel.transform.Find("Orders/Order"+viewed).GetComponent<Button>().onClick.Invoke();
    }

    internal static void Check(Stage1HUD hud,Component assembly,DeliveryOrder order)
    {
        Canvas.ForceUpdateCanvases();hud.RefreshResponsiveLayout();Canvas.ForceUpdateCanvases();
        var root=(RectTransform)hud.transform;
        var panel=DeliveryUiLayout.Bounds((RectTransform)hud.ordersPanel.transform,root);
        foreach(string name in new[]{"Finish_Making_Burger_UI","Go_To_Back_UI","BurgerDraftControls"}) {
            var target=GameObject.Find(name)?.transform as RectTransform;
            if(target!=null)Assert.IsFalse(panel.Overlaps(DeliveryUiLayout.Bounds(target,root)),"주문창이 "+name+"을 가리지 않아야 한다.");
        }
        var canvas=hud.GetComponent<Canvas>();var uiCamera=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
        var map=assembly.GetType().GetMethod("MapPoint",BindingFlags.Instance|BindingFlags.NonPublic);
        var camera=assembly.GetComponentInParent<Canvas>()?.worldCamera;
        if(camera==null)camera=Camera.main;
        // 실제 조립판의 재료 통 상단 전체와 완성 버거 중심이 주문창 밖이어야 한다.
        foreach(var point in new[]{new Vector2(190,430),new Vector2(370,430),new Vector2(550,430),new Vector2(740,430),new Vector2(930,430),new Vector2(1110,430),new Vector2(1280,430),new Vector2(1340,430),new Vector2(1400,430),new Vector2(1500,430),new Vector2(890,700)}) {
            Vector2 local;var world=(Vector3)map.Invoke(assembly,new object[]{point});
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root,camera.WorldToScreenPoint(world),uiCamera,out local);
            Assert.IsFalse(panel.Contains(local),"실제 재료/버거 좌표를 가리지 않음: "+point);
        }
        var details=hud.ordersPanel.transform.Find("OrderViewport/Details");
        if(order.awkwardKorean) {
            Assert.AreEqual(SchoolOrderWording.Describe(order, true, false), details.Find("SchoolOriginalRequest").GetComponent<Text>().text);
            return;
        }
        string[] positions={"patty","lettuce","tomato","cheese","onion","olives","ketchup","mustard","mayonnaise","bun"};
        for(int b=0;b<order.expected.burgers.Count;b++) {
            string prefix=b==0?"Item_":"Burger"+b+"_";
            var wanted=positions.Where(id=>order.expected.burgers[b].ingredients.Any(a=>a.id==id&&a.count>0)).ToArray();
            CollectionAssert.AreEqual(wanted,details.Cast<Transform>().Where(t=>t.name.StartsWith(prefix)).Select(t=>t.name.Substring(prefix.Length)).ToArray());
            foreach(string id in wanted) {
                var label=details.Find(prefix+id+"/NameQuantity").GetComponent<Text>();
                StringAssert.EndsWith(" ×"+order.expected.burgers[b].ingredients.Where(a=>a.id==id).Sum(a=>a.count),label.text);
                Assert.GreaterOrEqual(label.resizeTextMinSize,13,"읽는 글씨를 과도하게 축소하지 않음");
                Assert.LessOrEqual(label.preferredHeight,label.rectTransform.rect.height+1,label.text+" 글자 높이");
            }
        }
        var scroll=details.GetComponentInParent<ScrollRect>();
        Assert.LessOrEqual(details.GetComponent<RectTransform>().rect.height,scroll.viewport.rect.height+1,"기본 한 개 버거의 재료는 조립창에서 스크롤 없이 확인");
    }
    static void Capture(string name,int width,int height)
    {
        var audit=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("CookAndRun.Delivery.Editor.DeliveryGraphicsAudit")).First(t=>t!=null);
        audit.GetMethod("CaptureScene").Invoke(null,new object[]{"UserSettings/PresentationFinalReview/Captures/"+name+".png",width,height});
    }
}

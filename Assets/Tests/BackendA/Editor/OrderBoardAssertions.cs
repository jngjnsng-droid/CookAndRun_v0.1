using System.Linq;
using CookAndRun.Delivery;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

internal static class OrderBoardAssertions
{
    internal static void Picture(Transform panel,DeliveryOrder order,bool cooking = false)
    {
        var details=panel.Find("OrderViewport/Details");Assert.IsNotNull(details);
        Assert.IsNull(details.Find("SchoolOriginalRequest"),"일반 주문은 중복 문장 없이 공통 그림 구성");
        Assert.IsNotNull(details.Find("Destination"));
        bool sections = panel.Find("FoodSection")?.gameObject.activeInHierarchy == true;
        Assert.AreEqual(!cooking && !sections, details.Find("DeliveryHeading") != null);
        var art=Resources.Load<DeliveryArtAssets>("DeliveryUiArtwork");int expectedCount=0;
        var foods=order.expected.foods.GroupBy(a=>a.id).Where(g=>g.Sum(a=>a.count)>0).ToArray();
        for(int i=0;i<foods.Length;i++){Item(details.Find("Food_"+i),foods[i].Key,foods[i].Sum(a=>a.count),art);expectedCount++;}
        for(int b=0;b<order.expected.burgers.Count;b++) {
            string[] assemblyOrder={"patty","lettuce","tomato","cheese","onion","olives","ketchup","mustard","mayonnaise","bun"};
            var expectedOrder=assemblyOrder.Where(id=>order.expected.burgers[b].ingredients.Any(a=>a.id==id && a.count>0)).ToArray();
            var actualOrder=details.Cast<Transform>().Where(t=>t.name.StartsWith(b==0?"Item_":"Burger"+b+"_"))
                .Select(t=>t.name.Substring((b==0?"Item_":"Burger"+b+"_").Length)).ToArray();
            CollectionAssert.AreEqual(expectedOrder,actualOrder,"조립대 왼쪽부터의 재료 순서를 모든 화면에서 유지");
            foreach(var group in order.expected.burgers[b].ingredients.GroupBy(a=>a.id).Where(g=>g.Sum(a=>a.count)>0)) {
                Item(details.Find((b==0?"Item_":"Burger"+b+"_")+group.Key),group.Key,group.Sum(a=>a.count),art);expectedCount++;
            }
        }
        Assert.AreEqual(expectedCount,details.GetComponentsInChildren<Text>().Count(t=>t.name=="NameQuantity"),"음식과 버거별 실제 재료를 빠짐/중복 없이 표시");
        foreach(var text in details.GetComponentsInChildren<Text>()) {
            if(string.IsNullOrWhiteSpace(text.text))continue;
            using(var generator=new TextGenerator()) {
                generator.Populate(text.text,text.GetGenerationSettings(text.rectTransform.rect.size));
                Assert.Greater(generator.verts.Count,4,text.name+" 문자가 줄 높이 때문에 통째로 잘리지 않아야 한다.");
            }
        }
        if (cooking || sections) return;
        Action(details,"NoBell",(order.forbidden&DeliveryAction.Bell)!=0,true);
        Action(details,"NoKnock",(order.forbidden&DeliveryAction.Knock)!=0,true);
        Action(details,"Ring",(order.required&DeliveryAction.Bell)!=0,false);
        Action(details,"Knock",(order.required&DeliveryAction.Knock)!=0,false);
        Action(details,"AtDoor",(order.required&DeliveryAction.Door)!=0,false);
        Action(details,"HandOver",(order.required&DeliveryAction.Hand)!=0,false);
    }
    static void Item(Transform item,string id,int count,DeliveryArtAssets art)
    {
        Assert.IsNotNull(item,id);Assert.AreSame(art.Food(id),item.Find("Icon").GetComponent<Image>().sprite,id+" 그림");
        var text=item.Find("NameQuantity").GetComponent<Text>();StringAssert.EndsWith(" ×"+count,text.text,id+" 실제 수량");
        Assert.IsNull(item.Find("Quantity"),"수량이 별도 줄에 떠 있지 않음");
        var area=DeliveryUiLayout.Bounds(text.rectTransform,(RectTransform)item);
        Assert.GreaterOrEqual(area.yMin,((RectTransform)item).rect.yMin-.1f);Assert.LessOrEqual(area.yMax,((RectTransform)item).rect.yMax+.1f);
    }
    static void Action(Transform details,string name,bool expected,bool forbidden)
    {
        var node=details.Find(name+"Caption");Assert.AreEqual(expected,node!=null,name);
        if(node==null)return;
        Assert.IsNotNull(details.Find(name+"Icon").GetComponent<Image>().sprite,name+" 그림");
        var color=node.GetComponent<Text>().color;
        Assert.IsTrue(forbidden?color.r>color.g:color.g>color.r,name+" 금지/필수 색상");
    }
}

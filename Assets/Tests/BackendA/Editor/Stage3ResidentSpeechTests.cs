using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using CookAndRun.Delivery;
using CookAndRun.Progression;
using CookAndRun.Audio;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object=UnityEngine.Object;
public sealed class Stage3ResidentSpeechTests
{
    [SetUp] public void Save()=>TutorialTestActions.BeginSavedProfile(nameof(Stage3ResidentSpeechTests),63);
    [TearDown] public void Restore()=>TutorialTestActions.EndSavedProfile(nameof(Stage3ResidentSpeechTests));
    [UnityTearDown] public IEnumerator Exit(){if(Application.isPlaying)yield return new ExitPlayMode();}
    [Test] public void ResidentsAndBlueSolesUseTheRegisteredArt()
    {
        var art=AssetDatabase.LoadAssetAtPath<Stage3DeliveryArt>("Assets/Sprites/Stage3/Delivery/Stage3DeliveryArt.asset");
        CollectionAssert.AreEqual(new[]{"장미 할머니","잠옷 아저씨","식물 집사","메리야스 아저씨","연필 할아버지"},art.houses.Select(h=>h.residentName));
        Assert.AreEqual(5,art.houses.Select(h=>h.successLine).Distinct().Count());Assert.AreEqual(5,art.houses.Select(h=>h.failureLine).Distinct().Count());
        foreach(var h in art.houses){Assert.IsNotEmpty(h.successLine);Assert.IsNotEmpty(h.failureLine);}
        var blue=art.houses[1];
        for(int f=7;f<=12;f++)Assert.Less(Vector2.Distance(blue.feet[f],SolePixel(blue.npc[f])),.6f,"actual slipper bottoms, not stray adjacent-row pixels");
        Assert.AreEqual(22,blue.feet[12].y);Assert.AreEqual(22,blue.npcOpaque[12].yMin);
        Assert.AreEqual(blue.foot.y-4,blue.npcOpening.yMin,.001f);
    }
    [UnityTest] public IEnumerator BlueBellActualFailureAndClosedDoorSuccessUseOneReply()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);yield return new EnterPlayMode();yield return BlueJourney();yield return new ExitPlayMode();
    }
    static IEnumerator BlueJourney()
    {
        Stage3DeliveryV12Tests.BeginReview();GameplayLoadingBridge.SceneLoader=Load;
        yield return Load("Stage3_Delivery_Practice");yield return Ready();
        var c=Object.FindFirstObjectByType<Stage1DeliveryController>();var run=Stage1Run.Instance;var p=c.firstPerson;
        c.playerBody.simulated=false;c.player.position=c.doors[1].position;yield return null;c.OpenInteraction();yield return null;yield return null;
        int handOrder=p.hands.transform.GetSiblingIndex();bool pressed=false;
        Assert.IsTrue(c.ActivateInteractionSlot(2));
        while(c.CustomerState!=DeliveryCustomerState.Available) {
            if(p.stage3Bell.sprite==p.stage3BellFrames[1]) {
                Assert.AreEqual(p.BellPressTick,p.BellSoundTick);Assert.AreEqual(1,p.BellSoundCount);
                Assert.Greater(p.hands.transform.GetSiblingIndex(),p.stage3Bell.transform.GetSiblingIndex());
                var pack=p.stage3Art.playerHands.cutscenePack;var pixel=pack.bellFingertips[p.VisibleHandFrame];
                var rect=p.hands.rectTransform;var local=(pixel-rect.pivot*p.hands.sprite.rect.size)*(rect.rect.width/p.hands.sprite.rect.width);
                var tip=(Vector2)p.composition.InverseTransformPoint(rect.TransformPoint(local));
                Assert.Less(Vector2.Distance(tip,p.Stage3BellContact),.01f,"tip contacts the painted lower button");
                Assert.Greater(Vector2.Distance(p.Stage3BellContact,p.stage3Bell.rectTransform.anchoredPosition),1);
                if(!pressed){Stage3DeliveryV12Tests.Capture(c.view);pressed=true;}
            }
            yield return null;
        }
        Assert.IsTrue(pressed);Assert.AreEqual(handOrder,p.hands.transform.GetSiblingIndex());
        yield return null;Assert.IsTrue(c.ActivateInteractionSlot(1));
        var order=run.Batch.Delivery.ReadOrder(run.Batch.OrderIds[run.SelectedOrder]);
        string bag=run.Batch.Delivery.BagIds.First(id=>DeliveryJudge.Compare(order,run.Batch.Delivery.ReadBag(id).contents,order.required).Count==0);
        c.SelectBag(bag);c.OpenConfirmation();c.Confirm();Assert.IsTrue(c.LastResult.FoodMatches);Assert.IsFalse(c.LastResult.Success);
        bool reaction=false;var seen=new System.Collections.Generic.HashSet<int>();float until=Time.realtimeSinceStartup+40;
        while(!c.ReactionFinished && Time.realtimeSinceStartup<until) {
            if(p.Phase==DeliveryPresentationPhase.Reacting && p.noticeBubble.gameObject.activeSelf) {
                Assert.AreEqual(p.stage3Art.houses[1].failureLine,p.notice.text);AssertSpeech(p,false);
                if(!reaction){Stage3DeliveryV12Tests.Capture(c.view);reaction=true;}
            }
            if(p.Phase==DeliveryPresentationPhase.Turning || p.Phase==DeliveryPresentationPhase.ClosingDoor) {
                AssertBlueRegistration(p);
                if(seen.Add(p.VisibleNpcFrame))Stage3DeliveryV12Tests.Capture(c.view);
            }
            yield return null;
        }
        Assert.IsTrue(c.ReactionFinished && reaction);CollectionAssert.IsSubsetOf(new[]{10,11,12},seen);
        Assert.IsFalse(c.view.speech.gameObject.activeSelf);Assert.AreEqual("",c.view.speechText.text);
        c.view.resultDetails.onClick.Invoke();
        foreach(var reason in c.LastResult.DeliveryReasons)StringAssert.Contains(reason,c.view.body.text);
        c.AcknowledgeResult();
        var flow=GameFlowController.Instance;Assert.IsTrue(flow.ReturnToStageSelection());
        yield return Until(()=>SceneManager.GetActiveScene().name=="Stage_Select" && !flow.IsSwitchingScene);
        yield return Load("Stage3_Delivery_Practice");yield return Ready();
        c=Object.FindFirstObjectByType<Stage1DeliveryController>();run=Stage1Run.Instance;p=c.firstPerson;
        c.playerBody.simulated=false;c.player.position=c.doors[1].position;yield return null;c.OpenInteraction();yield return null;yield return null;
        Assert.IsTrue(c.ActivateInteractionSlot(3));order=run.Batch.Delivery.ReadOrder(run.Batch.OrderIds[run.SelectedOrder]);
        bag=run.Batch.Delivery.BagIds.First(id=>DeliveryJudge.Compare(order,run.Batch.Delivery.ReadBag(id).contents,order.required).Count==0);
        c.SelectBag(bag);c.OpenConfirmation();c.Confirm();Assert.IsTrue(c.LastResult.Success);
        reaction=false;until=Time.realtimeSinceStartup+40;
        while(!c.ReactionFinished && Time.realtimeSinceStartup<until) {
            if(p.Phase==DeliveryPresentationPhase.Reacting && p.noticeBubble.gameObject.activeSelf) {
                Assert.AreEqual(p.stage3Art.houses[1].successLine,p.notice.text);AssertSpeech(p,true);
                if(!reaction){Stage3DeliveryV12Tests.Capture(c.view);reaction=true;}
            }
            yield return null;
        }
        Assert.IsTrue(c.ReactionFinished && reaction);Assert.IsTrue(p.DoorIsClosed);Assert.IsFalse(c.view.speech.gameObject.activeSelf);
        Stage3DeliveryV12Tests.Capture(c.view);Stage3DeliveryV12Tests.WriteReview("BlueBellSolesAndGround");
    }
    [UnityTest] public IEnumerator AllTenResidentRepliesStayUpperLeftAndBlueSuccessKeepsRealSoles()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);yield return new EnterPlayMode();yield return ResidentsJourney();yield return new ExitPlayMode();
    }
    static IEnumerator ResidentsJourney()
    {
        Stage3DeliveryV12Tests.BeginReview();GameplayLoadingBridge.SceneLoader=Load;yield return Load("Stage3_Delivery_Practice");yield return Ready();
        var c=Object.FindFirstObjectByType<Stage1DeliveryController>();var p=c.firstPerson;c.playerBody.simulated=false;
        for(int house=0;house<5;house++)foreach(bool success in new[]{true,false}) {
            c.player.position=c.doors[house].position;yield return null;c.OpenInteraction();yield return null;yield return null;
            Assert.IsTrue(c.ActivateInteractionSlot(1));yield return Until(()=>c.CustomerState==DeliveryCustomerState.Available);
            c.view.Hide();bool finished=false,visible=false;int starts=0;float began=0,ended=0;
            p.StartCoroutine(Play(p.Deliver(Result(success),"ignored generic response"),()=>finished=true));
            float until=Time.realtimeSinceStartup+40;
            while(!finished && Time.realtimeSinceStartup<until) {
                bool shown=p.noticeBubble.gameObject.activeSelf;
                if(shown && !visible){starts++;began=Time.time;Stage3DeliveryV12Tests.Capture(c.view);}
                if(!shown && visible)ended=Time.time;
                if(shown) {
                    Assert.AreEqual(success?p.stage3Art.houses[house].successLine:p.stage3Art.houses[house].failureLine,p.notice.text);
                    AssertSpeech(p,false);
                }
                visible=shown;
                if(house==1 && (p.Phase==DeliveryPresentationPhase.Turning || p.Phase==DeliveryPresentationPhase.ClosingDoor))AssertBlueRegistration(p);
                yield return null;
            }
            Assert.IsTrue(finished);Assert.AreEqual(1,starts);Assert.GreaterOrEqual(ended-began,p.Stage3ReadingSeconds-.08f);
            Assert.IsTrue(p.DoorIsClosed);c.Close();yield return Until(()=>c.CanStartInteraction);
        }
        Stage3DeliveryV12Tests.WriteReview("AllResidentReplies");
    }
    static void AssertSpeech(DeliveryFirstPersonPresentation p,bool ground)
    {
        Assert.IsNotNull(p.notice.font);foreach(char c in p.notice.text)if(!char.IsWhiteSpace(c))Assert.IsTrue(p.notice.font.HasCharacter(c),"speech glyph "+c);
        var bubble=DeliveryUiLayout.Bounds(p.noticeBubble.rectTransform,p.composition);
        var viewport=DeliveryUiLayout.Bounds((RectTransform)p.overlay.transform,p.composition);
        Rect target=ground?p.stage3Art.houses[1].opening:VisibleBounds(p.npc,p.composition);
        Assert.Less(bubble.xMax,target.xMin-8,"body stays entirely left of the resident/door");
        Assert.Greater(bubble.yMax,target.center.y,"upper left region");
        Assert.GreaterOrEqual(bubble.xMin,viewport.xMin+10);Assert.GreaterOrEqual(bubble.yMin,viewport.yMin+10);
        Assert.LessOrEqual(bubble.yMax,viewport.yMax-10);Assert.LessOrEqual(p.notice.preferredHeight,p.notice.rectTransform.rect.height+1);
        Assert.Greater(p.composition.InverseTransformVector(p.speechTail.TransformDirection(Vector3.down)).x,0,"tail points toward resident");
        if(ground){Assert.IsFalse(p.npc.gameObject.activeSelf);Assert.IsTrue(p.DoorIsClosed);}
        var audio=Object.FindFirstObjectByType<GameAudio>();
        var owner=typeof(GameAudio).GetField("voiceOwner",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(audio);
        Assert.IsTrue(owner==null || ReferenceEquals(owner,p),"음성 소유자는 현재 말하는 현관 주민이거나 재생 종료 상태다.");
    }
    static void AssertBlueRegistration(DeliveryFirstPersonPresentation p)
    {
        var h=p.stage3Art.houses[1];var rect=p.npc.rectTransform;var sprite=p.npc.sprite;var sole=SolePixel(sprite);
        var local=rect.rect.min+Vector2.Scale(sole/sprite.rect.size,rect.rect.size);
        var actual=(Vector2)p.composition.InverseTransformPoint(rect.TransformPoint(local));
        Assert.Less(Vector2.Distance(actual,h.foot),1.5f,"actual shoe bottoms do not hop with the first pull");
        Assert.AreEqual(h.npcScale,rect.rect.height/sprite.rect.height,.0001f);Assert.AreEqual(h.foot,rect.anchoredPosition);
        float height=(h.npcOpaque[p.VisibleNpcFrame].yMax-sole.y)*h.npcScale;
        Assert.Less(Mathf.Abs(height-257*h.npcScale),4*h.npcScale,"head height remains aligned to the real soles");
        if(p.Phase==DeliveryPresentationPhase.ClosingDoor)Assert.AreEqual(p.VisibleNpcFrame>=10?12:9,p.VisibleNpcFrame);
    }
    static Vector2 SolePixel(Sprite sprite)
    {
        var r=sprite.rect;var pixels=sprite.texture.GetPixels32();int first=999;
        for(int y=0;y<60;y++)for(int x=60;x<230;x++) {
            var c=pixels[((int)r.y+y)*sprite.texture.width+(int)r.x+x];
            if(c.a>=128 && c.b>c.r*1.1f && c.b>c.g*1.02f)first=Math.Min(first,y);
        }
        Assert.Less(first,60);int sole=first-5,lo=999,hi=-1;
        for(int y=sole;y<sole+14;y++)for(int x=60;x<230;x++)if(pixels[((int)r.y+y)*sprite.texture.width+(int)r.x+x].a>=128){lo=Math.Min(lo,x);hi=Math.Max(hi,x);}
        return new Vector2((lo+hi)*.5f,sole);
    }
    static Rect VisibleBounds(Image image,RectTransform root)
    {
        var r=image.sprite.rect;var pixels=image.sprite.texture.GetPixels32();int loX=9999,loY=9999,hiX=0,hiY=0;
        for(int y=0;y<r.height;y++)for(int x=0;x<r.width;x++)if(pixels[((int)r.y+y)*image.sprite.texture.width+(int)r.x+x].a>=128){loX=Math.Min(loX,x);loY=Math.Min(loY,y);hiX=Math.Max(hiX,x);hiY=Math.Max(hiY,y);}
        var rect=image.rectTransform.rect;var scale=rect.size/r.size;
        return DeliveryUiLayout.Bounds(image.rectTransform,new Rect(rect.min+Vector2.Scale(new Vector2(loX,loY),scale),Vector2.Scale(new Vector2(hiX-loX+1,hiY-loY+1),scale)),root);
    }
    static DeliveryResult Result(bool success)
    {
        var s=new DeliverySession();var meal=new Meal();meal.foods.Add(new Amount("cola","콜라"));
        s.AddOrder(new DeliveryOrder{orderId="preview",customerId="other",destinationId="10",expected=meal,required=DeliveryAction.Hand,forbidden=DeliveryAction.Bell});
        s.AddBag(new Bag{id="preview",contents=JsonUtility.FromJson<Meal>(JsonUtility.ToJson(meal))});
        Assert.IsTrue(s.TryDeliver("preview","preview",DeliveryAction.Hand|(success?DeliveryAction.None:DeliveryAction.Bell),s.Revision,true,out var result,out var reason),reason);
        Assert.IsTrue(result.FoodMatches);Assert.AreEqual(success,result.Success);return result;
    }
    static IEnumerator Play(IEnumerator routine,Action done){yield return routine;done();}
    static IEnumerator Ready(){yield return Until(()=>Stage1Run.Instance?.Batch!=null && GameFlowController.Instance.CanAcceptActions);}
    static IEnumerator Load(string name){var op=SceneManager.LoadSceneAsync(name);while(!op.isDone)yield return null;}
    static IEnumerator Until(Func<bool> ready){float end=Time.realtimeSinceStartup+40;while(!ready() && Time.realtimeSinceStartup<end)yield return null;Assert.IsTrue(ready(),"resident presentation timeout");}
}

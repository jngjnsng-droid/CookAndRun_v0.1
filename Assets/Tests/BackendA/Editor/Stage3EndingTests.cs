using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using CookAndRun.Delivery;
using CookAndRun.Progression;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Flow=CookAndRun.Progression.GameFlowController;
using Object=UnityEngine.Object;
public sealed class Stage3EndingTests
{
    [SetUp] public void Save()=>TutorialTestActions.BeginSavedProfile(nameof(Stage3EndingTests),7);
    [TearDown] public void Restore()=>TutorialTestActions.EndSavedProfile(nameof(Stage3EndingTests));
    static Type TypeOf(string name)=>AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("CookAndRun.Opening."+name)).First(t=>t!=null);
    static T Field<T>(object o,string name)=>(T)o.GetType().GetField(name,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).GetValue(o);
    [Test] public void SheetUsesUniformCellsAndGroundedFeet()
    {
        var settings=Resources.Load<ScriptableObject>("Stage3EndingSettings");Assert.IsNotNull(settings);
        var frames=Field<Sprite[]>(settings,"characterFrames");Assert.AreEqual(12,frames.Length);
        var sheet=new Texture2D(2,2);
        try
        {
            ImageConversion.LoadImage(sheet,System.IO.File.ReadAllBytes(AssetDatabase.GetAssetPath(frames[0])));
            var pixels=sheet.GetPixels32();
            foreach(var f in frames)
            {
                Assert.AreEqual(new Vector2(362,362),f.rect.size);Assert.AreEqual(100,f.pixelsPerUnit);
                var importer=(TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(f));
                Assert.AreEqual(FilterMode.Point,importer.filterMode);Assert.IsFalse(importer.mipmapEnabled);
                Assert.AreEqual(TextureImporterCompression.Uncompressed,importer.textureCompression);
                int bottom=362,min=362,max=-1;
                for(int y=0;y<362;y++)for(int x=0;x<362;x++)
                    if(pixels[((int)f.rect.y+y)*sheet.width+(int)f.rect.x+x].a>128)bottom=Math.Min(bottom,y);
                for(int y=bottom;y<bottom+12;y++)for(int x=0;x<362;x++)
                    if(pixels[((int)f.rect.y+y)*sheet.width+(int)f.rect.x+x].a>128){min=Math.Min(min,x);max=Math.Max(max,x);}
                Assert.AreEqual(bottom,f.pivot.y,.01f);Assert.AreEqual((min+max+1)*.5f,f.pivot.x,.01f);
            }
        }
        finally{Object.DestroyImmediate(sheet);}
    }
    [UnityTest] public IEnumerator FullEndingKeepsAllPosesAndCommitsOnce(){yield return new EnterPlayMode();yield return Journey(0);yield return new ExitPlayMode();}
    [UnityTest] public IEnumerator SkipDuringReturnRestoresState(){yield return new EnterPlayMode();yield return Journey(1);yield return new ExitPlayMode();}
    [UnityTest] public IEnumerator SkipDuringDialogueRestoresState(){yield return new EnterPlayMode();yield return Journey(2);yield return new ExitPlayMode();}
    [UnityTest] public IEnumerator NoDeliveryTimeoutDoesNotPlayEnding(){yield return new EnterPlayMode();yield return Journey(3);yield return new ExitPlayMode();}
    static IEnumerator Journey(int mode)
    {
        yield return SceneManager.LoadSceneAsync("Stage3_Start");
        yield return Until(()=>GameObject.Find("Stage3Chef")!=null && !GameplayLoadingBridge.IsTransitionActive && !Flow.Instance.IsSwitchingScene);
        TypeOf("Stage3Opening").GetMethod("Skip").Invoke(Object.FindFirstObjectByType(TypeOf("Stage3Opening")),null);
        yield return Until(()=>Flow.Instance.CanAcceptActions && Stage1Run.Instance.Batch.BatchNumber==1);
        var flow=Flow.Instance;var run=Stage1Run.Instance;int token=run.AttemptToken,ended=0;
        flow.ChapterEnded+=r=>ended++;
        Assert.IsTrue(flow.LoadGameplayScene("Stage1_Delivery"));
        yield return Until(()=>SceneManager.GetActiveScene().name=="Stage1_Delivery" && flow.CanAcceptActions && !GameplayLoadingBridge.IsTransitionActive);
        for(int i=0;i<(mode==3?0:1);i++)
        {
            var order=run.Batch.Delivery.ReadOrder(run.Batch.OrderIds[i]);string bag="ending3-"+i;
            Assert.IsTrue(run.TryReceiveCookedBag(new Bag{id=bag,contents=order.expected},token));
            Assert.IsTrue(run.Batch.Delivery.TryDeliverAccepted(order.orderId,bag,order.required,run.Batch.Delivery.Revision,true,
                r=>run.Settle(r,run.Batch.Rooms[i],token),null,out var result,out var reason),reason);
            flow.PublishStage1Settlement();
            Assert.IsTrue(flow.IsStage3EndingPending);
            Assert.IsFalse(flow.IsGenericEndingPending);
        }
        if(mode==3)
        {
            flow.Session.AdvanceTime(flow.Session.RemainingSeconds);
            yield return null;Assert.IsFalse(flow.IsStage3EndingPending);Assert.IsFalse(flow.Session.LastResult.Passed);yield break;
        }
        Assert.IsFalse(run.Batch.AllCompleted);Assert.IsFalse(flow.CanAcceptActions);Assert.AreEqual(0,Time.timeScale);
        Assert.IsFalse(flow.IsStageCleared(3));Assert.IsFalse(flow.CompleteStage3Ending(token-1));Assert.IsFalse(run.NextBatch());
        long wallet=flow.Session.Wallet;double remaining=flow.Session.RemainingSeconds;
        yield return Until(()=>GameObject.Find("Stage3EndingCanvas")!=null);
        var ending=Object.FindFirstObjectByType(TypeOf("Stage3Ending"));
        if(mode==1)TypeOf("Stage3Ending").GetMethod("Skip").Invoke(ending,null);
        else
        {
            yield return Until(()=>GameObject.Find("Stage3EndingChef")!=null);
            var actor=GameObject.Find("Stage3EndingChef").GetComponent<SpriteRenderer>();
            Assert.IsFalse(GameObject.Find("Player").GetComponent<SpriteRenderer>().enabled);
            Assert.AreEqual(actor.transform.localScale.x,actor.transform.localScale.y);Assert.IsTrue(actor.flipX);
            var settings=Resources.Load<ScriptableObject>("Stage3EndingSettings");var frames=Field<Sprite[]>(settings,"characterFrames");
            foreach(int pose in new[]{1,2,6,9,11})
            {
                yield return Until(()=>actor.sprite==frames[pose] && GameObject.Find("Stage3EndingDialogue")!=null);
                Assert.AreEqual(remaining,flow.Session.RemainingSeconds,.01);Assert.AreEqual(wallet,flow.Session.Wallet);Assert.AreEqual(0,ended);
                if(mode==2){TypeOf("Stage3Ending").GetMethod("Skip").Invoke(ending,null);break;}
                Capture("Pose"+(pose+1));
            }
        }
        yield return Until(()=>!flow.IsStage3EndingPending && !GameplayLoadingBridge.IsTransitionActive);
        Assert.AreEqual("Kitchen",SceneManager.GetActiveScene().name);Assert.AreEqual(1,ended);
        Assert.IsTrue(flow.Session.LastResult.Passed);Assert.IsTrue(flow.IsStageCleared(3));Assert.IsTrue(flow.IsStageUnlocked(4));
        Assert.AreEqual(wallet,flow.Session.Wallet);Assert.AreEqual(1,flow.Session.CompletedOrders);
        Assert.IsFalse(flow.CompleteStage3Ending(token));Assert.IsFalse(flow.TryClearStage3());
        Assert.IsTrue(GameObject.Find("Player").GetComponent<SpriteRenderer>().enabled);
        Assert.IsTrue(Camera.main.GetComponents<Behaviour>().Single(c=>c.GetType().Name=="CinemachineBrain").enabled);
        Assert.IsNull(GameObject.Find("Stage3EndingCanvas"));Assert.IsTrue(run.hud.resultPanel.activeInHierarchy);
        if(mode==0)Capture("Result");
    }
    static void Capture(string name)
    {
        var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("CookAndRun.Delivery.Editor.DeliveryGraphicsAudit")).First(t=>t!=null);
        type.GetMethod("CaptureScene").Invoke(null,new object[]{"Documentation/Stage3EndingValidation/"+name+".png",1280,720});
    }
    static IEnumerator Until(Func<bool> condition)
    {
        float end=Time.realtimeSinceStartup+65;
        while(!condition() && Time.realtimeSinceStartup<end)yield return null;
        Assert.IsTrue(condition(),"3번 엔딩 대기 시간 초과");
    }
}

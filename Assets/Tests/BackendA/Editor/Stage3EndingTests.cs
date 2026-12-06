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
    [UnityTearDown] public IEnumerator StopPlay() { if(Application.isPlaying)yield return new ExitPlayMode(); }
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
    [UnityTest] public IEnumerator SkipDuringThiefAlleyCleansUp(){yield return new EnterPlayMode();yield return Journey(4);yield return new ExitPlayMode();}
    [UnityTest] public IEnumerator SkipDuringInfiltrationCleansUp(){yield return new EnterPlayMode();yield return Journey(5);yield return new ExitPlayMode();}
    [UnityTest] public IEnumerator SkipDuringBlackoutStopsSounds(){yield return new EnterPlayMode();yield return Journey(6);yield return new ExitPlayMode();}
    [Test] public void ThiefSheetsKeepGroundContactAndPixelSettings()
    {
        var settings=Resources.Load<ScriptableObject>("Stage3EndingSettings");
        foreach(var item in new[]{("thiefPlanFrames",12),("thiefLaughFrames",4),("thiefWalkFrames",6),("thiefLookFrames",3)})
        {
            var frames=Field<Sprite[]>(settings,item.Item1);Assert.AreEqual(item.Item2,frames.Length);
            var sheet=new Texture2D(2,2);
            try
            {
                ImageConversion.LoadImage(sheet,System.IO.File.ReadAllBytes(AssetDatabase.GetAssetPath(frames[0])));
                var pixels=sheet.GetPixels32();
                foreach(var frame in frames)
                {
                    Assert.AreEqual(100,frame.pixelsPerUnit);
                    var importer=(TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(frame));
                    Assert.AreEqual(FilterMode.Point,importer.filterMode);Assert.IsFalse(importer.mipmapEnabled);
                    Assert.AreEqual(TextureImporterCompression.Uncompressed,importer.textureCompression);
                    int bottom=9999;
                    for(int y=0;y<frame.rect.height;y++)for(int x=0;x<frame.rect.width;x++)
                        if(pixels[((int)frame.rect.y+y)*sheet.width+(int)frame.rect.x+x].a>128)bottom=Math.Min(bottom,y);
                    Assert.AreEqual(bottom,frame.pivot.y,1.01f,frame.name+" 발바닥 정렬");
                }
            }
            finally{Object.DestroyImmediate(sheet);}
        }
    }
    static IEnumerator Journey(int mode)
    {
        yield return SceneManager.LoadSceneAsync("Stage3_Start");
        yield return Until(()=>GameObject.Find("Stage3Chef")!=null && !GameplayLoadingBridge.IsTransitionActive && !Flow.Instance.IsSwitchingScene);
        TypeOf("Stage3Opening").GetMethod("Skip").Invoke(Object.FindFirstObjectByType(TypeOf("Stage3Opening")),null);
        yield return Until(()=>Flow.Instance.CanAcceptActions && Stage1Run.Instance.Batch.BatchNumber==1);
        var flow=Flow.Instance;var run=Stage1Run.Instance;int token=run.AttemptToken,ended=0;
        flow.ChapterEnded+=r=>ended++;
        Assert.IsTrue(flow.LoadGameplayScene("Stage3_Delivery"));
        yield return Until(()=>SceneManager.GetActiveScene().name=="Stage3_Delivery" && flow.CanAcceptActions && !GameplayLoadingBridge.IsTransitionActive);
        for(int i=0;i<(mode==3?0:3);i++)
        {
            var order=run.Batch.Delivery.ReadOrder(run.Batch.OrderIds[i]);string bag="ending3-"+i;
            Assert.IsTrue(run.TryReceiveCookedBag(new Bag{id=bag,contents=order.expected},token));
            Assert.IsTrue(run.Batch.Delivery.TryDeliverAccepted(order.orderId,bag,order.required,run.Batch.Delivery.Revision,true,
                r=>run.Settle(r,run.Batch.Rooms[i],token),null,out var result,out var reason),reason);
            flow.PublishStage1Settlement();
            Assert.IsFalse(flow.IsStage3EndingPending);
        }
        if(mode==3)
        {
            flow.Session.AdvanceTime(flow.Session.RemainingSeconds);
            yield return null;Assert.IsFalse(flow.IsStage3EndingPending);Assert.IsFalse(flow.Session.LastResult.Passed);yield break;
        }
        Assert.IsTrue(run.Batch.AllCompleted);Assert.IsTrue(flow.Session.LastResult.Passed);Assert.IsTrue(flow.ConfirmStage3Clear(token));Assert.IsFalse(flow.CanAcceptActions);Assert.AreEqual(0,Time.timeScale);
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
                Assert.AreEqual(remaining,flow.Session.RemainingSeconds,.01);Assert.AreEqual(wallet,flow.Session.Wallet);Assert.AreEqual(1,ended);
                if(mode==2){TypeOf("Stage3Ending").GetMethod("Skip").Invoke(ending,null);break;}
                Capture("Pose"+(pose+1));
            }
        }
        if(mode==0 || mode>=4)
        {
            var settings=Resources.Load<ScriptableObject>("Stage3EndingSettings");
            yield return Until(()=>GameObject.Find("Stage3EndingThief")!=null && GameObject.Find("Stage3EndingFade").GetComponent<Image>().color.a<.01f);
            var thief=GameObject.Find("Stage3EndingThief").GetComponent<SpriteRenderer>();
            var backdrop=GameObject.Find("Stage3ThiefBackdrop").GetComponent<SpriteRenderer>();
            var source=GameObject.Find("Stage3ThiefSequence").GetComponent<AudioSource>();
            Assert.IsFalse(flow.IsStageCleared(3));Assert.AreEqual(1,ended);
            Assert.AreEqual(wallet,flow.Session.Wallet);Assert.AreEqual(remaining,flow.Session.RemainingSeconds,.01);
            if(mode==4)TypeOf("Stage3Ending").GetMethod("Skip").Invoke(ending,null);
            else
            {
                var plan=Field<Sprite[]>(settings,"thiefPlanFrames");
                foreach(int frame in new[]{3,7,11})
                {
                    yield return Until(()=>thief.sprite==plan[frame] && GameObject.Find("Stage3EndingDialogue")!=null);
                    Stage3PortraitAssertions.Shows("Stage3EndingDialogue","도둑",frame==3?"01_anxious":frame==7?"02_wary":"03_sly");
                    Assert.AreEqual(thief.transform.localScale.x,thief.transform.localScale.y);
                    Assert.IsFalse(flow.IsStageCleared(3));Assert.AreEqual(1,ended);Capture("ThiefAlley"+frame);
                }
                var laughs=Field<Sprite[]>(settings,"thiefLaughFrames");
                yield return Until(()=>laughs.Contains(thief.sprite));Assert.IsNull(GameObject.Find("Stage3EndingDialogue"));Capture("ThiefAlleyLaugh");
                yield return Until(()=>backdrop.sprite==Field<Sprite>(settings,"nightKitchenBackground") &&
                    GameObject.Find("Stage3EndingFade").GetComponent<Image>().color.a<.01f);
                Assert.AreEqual(Field<Vector3>(ending,"kitchenFoot").y,thief.transform.position.y,.001f);
                Assert.Less(Camera.main.WorldToViewportPoint(thief.bounds.max).x,0,"잠입 시작은 화면 왼쪽 바깥");
                yield return Until(()=>Camera.main.WorldToViewportPoint(thief.transform.position).x>.2f);Capture("ThiefSneak");
                Assert.IsNull(GameObject.Find("Stage3EndingDialogue"));Assert.AreEqual(1,ended);
                if(mode==5)TypeOf("Stage3Ending").GetMethod("Skip").Invoke(ending,null);
                else
                {
                    foreach(var frame in Field<Sprite[]>(settings,"thiefLookFrames"))
                    {
                        yield return Until(()=>thief.sprite==frame);Capture(frame.name);
                        Assert.AreEqual(Field<Vector3>(ending,"kitchenFoot").y,thief.transform.position.y,.001f);
                    }
                    yield return Until(()=>laughs.Contains(thief.sprite));Capture("ThiefKitchenLaugh");
                    yield return Until(()=>source.isPlaying);
                    var blackout=GameObject.Find("Stage3EndingFade").GetComponent<Image>();
                    Assert.AreEqual(1,blackout.color.a);Assert.AreEqual(1,ended);Capture("ThiefBlackout");
                    if(mode==6)TypeOf("Stage3Ending").GetMethod("Skip").Invoke(ending,null);
                    else
                    {
                        float lastSound=Time.realtimeSinceStartup;
                        while(flow.IsStage3EndingPending)
                        {
                            if(source!=null && source.isPlaying)lastSound=Time.realtimeSinceStartup;
                            if(blackout!=null)Assert.AreEqual(1,blackout.color.a);
                            Assert.AreEqual(1,ended);yield return null;
                        }
                        Assert.GreaterOrEqual(Time.realtimeSinceStartup-lastSound,.9f,"소동 후 약 1초 정적");
                    }
                }
            }
        }
        yield return Until(()=>SceneManager.GetActiveScene().name=="Stage_Select" && !flow.IsSwitchingScene && !GameplayLoadingBridge.IsTransitionActive);
        Assert.AreEqual(1,ended);Assert.IsTrue(flow.IsStageCleared(3));Assert.IsTrue(flow.IsStageUnlocked(4));
        Assert.AreEqual(wallet,flow.Session.Wallet);Assert.IsFalse(flow.CompleteStage3Ending(token));
        Assert.IsNull(GameObject.Find("Stage3ThiefSequence"));Assert.IsNull(GameObject.Find("Stage3EndingCanvas"));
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
        while(!condition() && Time.realtimeSinceStartup<end) {TutorialTestActions.ClickBriefingIfVisible();
            var guide=Object.FindFirstObjectByType<Stage3RuleBriefing>();
            if(guide!=null && guide.IsVisible)guide.Confirm();
            yield return null;}
        Assert.IsTrue(condition(),"3번 엔딩 대기 시간 초과");
    }
}

internal static class Stage3PortraitAssertions
{
    internal static void Shows(string labelName, string speakerName, string textureName)
    {
        var label = GameObject.Find(labelName);
        Assert.IsNotNull(label);
        var panel = label.transform.parent;
        Assert.AreEqual(0f, ((RectTransform)panel).anchorMin.y);
        Assert.AreEqual(speakerName, panel.Find("Speaker").GetComponent<UnityEngine.UI.Text>().text);
        var portrait = panel.Find("ChefPortrait").GetComponent<UnityEngine.UI.RawImage>();
        Assert.IsTrue(portrait.isActiveAndEnabled);
        Assert.IsNotNull(portrait.texture);
        Assert.AreEqual(textureName.Normalize(), portrait.texture.name.Normalize());
    }
}

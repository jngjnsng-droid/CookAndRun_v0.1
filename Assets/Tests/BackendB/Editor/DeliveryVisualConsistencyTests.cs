using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using CookAndRun.Delivery;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

public sealed class DeliveryVisualConsistencyTests
{
    const float KitchenFraction=246f/128/10.2f;
    [UnityTearDown] public IEnumerator Cleanup()
    {
        Time.timeScale=1;Time.captureDeltaTime=0;
        if(Application.isPlaying)yield return new ExitPlayMode();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
    }
    static Rect Alpha(Sprite s)
    {
        var t=new Texture2D(2,2);t.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(s.texture)));
        int minX=(int)s.rect.width,minY=(int)s.rect.height,maxX=0,maxY=0;
        for(int y=0;y<s.rect.height;y++)for(int x=0;x<s.rect.width;x++)
            if(t.GetPixel((int)s.rect.x+x,(int)s.rect.y+y).a>=.25f)
            {minX=Mathf.Min(minX,x);minY=Mathf.Min(minY,y);maxX=Mathf.Max(maxX,x);maxY=Mathf.Max(maxY,y);}
        Object.DestroyImmediate(t);return new Rect(minX,minY,maxX-minX+1,maxY-minY+1);
    }
    [Test] public void EnvelopeKeepsNpcPaperFoldAndLabelPixels()
    {
        var pack=AssetDatabase.LoadAssetAtPath<DeliveryAnimationAssetPack>("Assets/Sprites/Tutorial/Delivery/AnimationPackV3/DeliveryAnimationPack.asset");
        var npc=pack.npc[4];var source=new Texture2D(2,2);source.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(npc.texture)));
        try
        {
            for(int y=3;y<65;y++)for(int x=17;x<=51;x++)
                Assert.AreEqual((Color32)source.GetPixel((int)(npc.rect.x+pack.npcBagPixels.x+x),(int)(npc.rect.y+pack.npcBagPixels.y+y)),
                    (Color32)pack.envelope.texture.GetPixel(x,y),$"종이/접힘/라벨 원본 픽셀 {x},{y}");
            Assert.AreEqual(FilterMode.Point,pack.envelope.texture.filterMode);
        }
        finally {Object.DestroyImmediate(source);}
        EditorSceneManager.OpenScene("Assets/Scenes/Stage1_Delivery.unity");
        var view=Object.FindFirstObjectByType<Stage1DeliveryController>().view;
        Assert.AreSame(pack.envelope,view.handoffIcon.sprite);
        Assert.AreEqual(UnityEngine.UI.Image.Type.Simple,view.handoffIcon.type);Assert.IsTrue(view.handoffIcon.preserveAspect);
    }
    [TestCase("Tutorial_delivery")]
    [TestCase("Stage1_Delivery")]
    [TestCase("Stage1_Delivery_Practice")]
    public void EveryMotionMatchesKitchenScreenHeightAndColliderFeet(string scene)
    {
        EditorSceneManager.OpenScene("Assets/Scenes/"+scene+".unity");
        var v=Object.FindObjectsByType<DeliveryCharacterPresentation>(FindObjectsSortMode.None).First(p=>p.calibratedFrames!=null&&p.calibratedFrames.Length>0);
        var root=v.transform;var rootScale=root.localScale;var box=v.GetComponent<BoxCollider2D>();var size=box.size;var offset=box.offset;
        var animator=v.GetComponent<Animator>();var frames=animator.runtimeAnimatorController.animationClips
            .SelectMany(c=>AnimationUtility.GetObjectReferenceCurveBindings(c).SelectMany(b=>AnimationUtility.GetObjectReferenceCurve(c,b)))
            .Select(k=>k.value).OfType<Sprite>().Distinct().ToArray();
        CollectionAssert.AreEquivalent(frames,v.calibratedFrames);
        float foot=root.TransformPoint(box.offset-new Vector2(0,box.size.y*.5f)).y;
        foreach(var s in frames)
        {
            v.source.sprite=s;v.RefreshPresentation();var a=Alpha(s);var scale=v.display.transform.lossyScale;
            Assert.AreEqual(scale.x,scale.y,.00001f,"균일 배율");
            float height=a.height/s.pixelsPerUnit*scale.y;
            Assert.AreEqual(KitchenFraction,height/(2*Camera.main.orthographicSize),.0001f,s.name);
            float bottom=v.display.transform.TransformPoint(new Vector3(0,(a.yMin-s.pivot.y)/s.pixelsPerUnit)).y;
            Assert.AreEqual(foot,bottom,.0001f,"발 접지: "+s.name);
        }
        Assert.AreEqual(rootScale,root.localScale);Assert.AreEqual(size,box.size);Assert.AreEqual(offset,box.offset);
    }
    [UnityTest] public IEnumerator HandoffKeepsNpcArtworkThroughContactReactionAndClosing()
    {
        yield return new EnterPlayMode();
        {
        var loading=EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/Tutorial_delivery.unity",new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
        while(!loading.isDone)yield return null;
        yield return null;yield return null;
        var c=Object.FindFirstObjectByType<TutorialDeliveryController>();
        Debug.Log("VISUAL_RUNTIME playing="+Application.isPlaying+" scene="+UnityEngine.SceneManagement.SceneManager.GetActiveScene().path+" controller="+(c!=null));
        Assert.IsTrue(c!=null,"저장한 튜토리얼 씬의 컨트롤러");
        var p=c.firstPerson;Assert.IsTrue(p!=null,"기존 1인칭 표시 연결");
        Assert.IsTrue(c.playerBody!=null);Assert.IsTrue(c.player!=null);Assert.IsTrue(c.doorstep!=null);Assert.IsTrue(c.playerMovement!=null);
        c.playerBody.simulated=false;c.player.position=c.doorstep.position;c.playerMovement.enabled=true;
        typeof(TutorialDeliveryController).GetMethod("OpenOrder",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(c,null);
        yield return null;Time.captureDeltaTime=1f/30;Assert.IsTrue(c.ActivateInteractionSlot(1));
        float deadline=Time.realtimeSinceStartup+60;
        while(c.CustomerState!=DeliveryCustomerState.Available&&Time.realtimeSinceStartup<deadline)yield return null;
        Assert.AreEqual(DeliveryCustomerState.Available,c.CustomerState);
        yield return null;Assert.IsTrue(c.ActivateInteractionSlot(1),"등장 완료 다음 프레임에 직접 전달 선택");
        c.SelectBag(c.data.practiceBags[0].id);c.OpenConfirmation();
        int count=c.RemainingBags,events=0;c.DeliveryCompleted+=r=>events++;c.Confirm();
        Assert.IsNotNull(c.LastResult,"기존 컨트롤러에서 한 번 확정한 전달 결과");
        bool offered=false,received=false,closed=false;Vector2[] before=null;
        deadline=Time.realtimeSinceStartup+60;
        while(!c.ReactionFinished&&Time.realtimeSinceStartup<deadline)
        {
            if(p.Phase==DeliveryPresentationPhase.Offering)
            {
                Assert.AreSame(p.animationPack.envelope,p.envelope.sprite,"공통 수령 봉투 Sprite 공유");
                Assert.IsTrue(p.envelope.gameObject.activeSelf);Assert.IsFalse(p.EnvelopeOwnedByNpc);
                if(!offered&&p.VisibleHandFrame==2){DeliveryPlayTests.Capture(c.view,"../../Library/VisualConsistency/Offer",1280,720);offered=true;}
                if(p.VisibleNpcFrame==3)
                {
                    var corners=new Vector3[4];p.envelope.rectTransform.GetWorldCorners(corners);
                    before=corners.Select(q=>(Vector2)p.composition.InverseTransformPoint(q)).ToArray();
                }
            }
            if(p.EnvelopeOwnedByNpc&&!received)
            {
                Assert.IsNotNull(before);Assert.AreEqual(p.npcGrip,p.envelope.transform.parent);
                Assert.IsFalse(p.envelope.gameObject.activeSelf,"원화와 봉투 중복 없음");Assert.IsTrue(p.NpcBagVisible);
                Assert.Less(p.TransferContinuityError,.01f,"전환 모서리 연속성");
                var bag=p.animationPack.npcBagPixels;var s=p.npc.sprite;
                var actual=new[]{bag.min,new Vector2(bag.xMin,bag.yMax),bag.max,new Vector2(bag.xMax,bag.yMin)};
                Vector2 factor=p.npc.rectTransform.rect.size/s.rect.size;
                for(int i=0;i<4;i++)
                {
                    Vector2 point=p.composition.InverseTransformPoint(p.npc.rectTransform.TransformPoint(Vector2.Scale(actual[i]-s.pivot,factor)));
                    Assert.Less(Vector2.Distance(before[i],point),.01f,"수령 원화 실제 외곽/회전/크기 "+i);
                }
                var preserved=new Vector3[4];p.envelope.rectTransform.GetWorldCorners(preserved);
                for(int i=0;i<4;i++)Assert.Less(Vector2.Distance(before[i],p.composition.InverseTransformPoint(preserved[i])),.01f,"부모 변경 후 화면 좌표 보존 "+i);
                DeliveryPlayTests.Capture(c.view,"../../Library/VisualConsistency/Received",1280,720);received=true;
            }
            if(p.EnvelopeOwnedByNpc)
                Assert.IsFalse(Object.FindObjectsByType<UnityEngine.UI.Image>(FindObjectsSortMode.None)
                    .Any(image=>image.gameObject.activeInHierarchy&&image.sprite==p.animationPack.envelope),"수령 후 접촉 효과의 봉투 복제/찌그러짐 없음");
            if(p.Phase==DeliveryPresentationPhase.ClosingDoor&&!closed)
            {
                Assert.IsTrue(p.EnvelopeOwnedByNpc);Assert.IsFalse(p.envelope.gameObject.activeSelf);
                DeliveryPlayTests.Capture(c.view,"../../Library/VisualConsistency/Closing",1280,720);closed=true;
            }
            Assert.AreEqual(count-1,c.RemainingBags);Assert.AreEqual(1,events);yield return null;
        }
        Assert.IsTrue(offered,"내미는 장면");Assert.IsTrue(received,"수령 장면");Assert.IsTrue(closed,"문 닫기 장면");
        Assert.IsTrue(c.ReactionFinished);Assert.IsTrue(p.DoorIsClosed);
        Assert.Greater(p.SharedSupportSeconds,.1f);Assert.IsFalse(p.registeredArms.enabled);Assert.IsTrue(c.playerMovement.enabled);
        }
        yield return new ExitPlayMode();
    }
}

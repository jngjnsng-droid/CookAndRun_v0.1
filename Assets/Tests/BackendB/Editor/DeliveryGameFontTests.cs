using System;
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
using UnityEngine.UI;
using Object=UnityEngine.Object;

public sealed class DeliveryGameFontTests
{
    const string FontPath="Assets/Resources/Fonts/Cafe24Ssurround-v2.0.ttf";
    [UnityTearDown] public IEnumerator Cleanup() {Time.timeScale=1;if(Application.isPlaying)yield return new ExitPlayMode();EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);}
    static void Check(GameObject root,Font font)
    {
        foreach(var text in root.GetComponentsInChildren<Text>(true))Assert.AreEqual(font,text.font,root.name+"/"+text.name+" 저장된 글꼴");
    }
    [Test] public void SavedScenesPrefabsAndStyleReferenceProvidedFont()
    {
        var font=AssetDatabase.LoadAssetAtPath<Font>(FontPath);Assert.NotNull(font);int texts=0;
        foreach(var item in EditorBuildSettings.scenes.Where(s=>s.enabled)) {
            var scene=EditorSceneManager.OpenScene(item.path);
            foreach(var root in scene.GetRootGameObjects()){Check(root,font);texts+=root.GetComponentsInChildren<Text>(true).Length;}
        }
        Assert.Greater(texts,50);
        foreach(string guid in AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/Prefabs","Assets/Resources"}))Check(AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid)),font);
        foreach(string guid in AssetDatabase.FindAssets("t:DeliveryTextStyle"))Assert.AreEqual(font,AssetDatabase.LoadAssetAtPath<DeliveryTextStyle>(AssetDatabase.GUIDToAssetPath(guid)).font);
    }
    [Test] public void NpcResponsesHaveGlyphsInProvidedFont()
    {
        var font=AssetDatabase.LoadAssetAtPath<Font>(FontPath);Assert.NotNull(font);
        var lines=AssetDatabase.FindAssets("t:TutorialDeliveryData").Select(g=>AssetDatabase.LoadAssetAtPath<TutorialDeliveryData>(AssetDatabase.GUIDToAssetPath(g)))
            .SelectMany(d=>new[]{d.successResponse,d.failureResponse}.Concat(d.responses.Select(r=>r.response)));
        string value=string.Join("\n",lines.Select(DeliveryReadableStyle.DisplayText));font.RequestCharactersInTexture(value,20,FontStyle.Normal);
        var missing=value.Distinct().Where(c=>!char.IsWhiteSpace(c) && !font.HasCharacter(c)).ToArray();
        Assert.IsEmpty(missing,"NPC 대사에 없는 글리프: "+new string(missing));
    }
    [UnityTest] public IEnumerator FirstPersonReactionUsesCafe24AndFitsAcrossAspects()
    {
        yield return new EnterPlayMode();
        { // 도메인 재로드가 끝난 뒤 캡처 콜백의 로컬 참조를 생성한다.
        yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/Tutorial_delivery.unity",new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));yield return null;
        var c=Object.FindFirstObjectByType<TutorialDeliveryController>();Assert.NotNull(c);var p=c.firstPerson;Assert.NotNull(p);
        var expectedFont=Resources.Load<Font>("Fonts/Cafe24Ssurround-v2.0");Assert.NotNull(expectedFont);
        c.playerBody.simulated=false;c.player.position=c.doorstep.position;
        typeof(TutorialDeliveryController).GetMethod("OpenOrder",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(c,null);yield return null;
        Assert.IsTrue(c.ActivateInteractionSlot(1));float deadline=Time.realtimeSinceStartup+14;
        while(c.CustomerState!=DeliveryCustomerState.Available && Time.realtimeSinceStartup<deadline)yield return null;
        Assert.AreEqual(DeliveryCustomerState.Available,c.CustomerState);
        c.ChooseDelivery(DeliveryAction.Hand);c.SelectBag(c.data.practiceBags[0].id);c.OpenConfirmation();c.Confirm();
        deadline=Time.realtimeSinceStartup+14;while(p.Phase!=DeliveryPresentationPhase.Reacting && Time.realtimeSinceStartup<deadline)yield return null;
        Assert.AreEqual(DeliveryPresentationPhase.Reacting,p.Phase);Assert.AreEqual(expectedFont,p.notice.font);
        Assert.IsFalse(p.notice.text.Contains("…"));Time.timeScale=0;
        Directory.CreateDirectory("Documentation/DeliveryValidation/FontUpdate");
        foreach(var size in new[]{new Vector2Int(1280,720),new Vector2Int(1280,900),new Vector2Int(720,1280)}) {
            DeliveryPlayTests.Capture(c.view,"FontUpdate/NpcReaction-"+size.x+"x"+size.y,size.x,size.y,()=> {
                Assert.AreEqual(expectedFont,p.notice.font);p.notice.SetAllDirty();Canvas.ForceUpdateCanvases();
                int required=p.notice.text.Count(ch=>!char.IsWhiteSpace(ch));
                Assert.GreaterOrEqual(p.notice.cachedTextGenerator.characterCountVisible,required,"반응 전체 글자가 실제 생성되어야 함");
            });
        }
        Check(c.view.gameObject,expectedFont);Time.timeScale=1;
        deadline=Time.realtimeSinceStartup+14;while(!c.ReactionFinished && Time.realtimeSinceStartup<deadline)yield return null;
        Assert.IsTrue(c.ReactionFinished);Assert.IsTrue(p.DoorIsClosed);Assert.IsFalse(p.IsOpen);Assert.IsTrue(c.playerMovement.enabled);
        Assert.NotNull(DeliveryReadableStyle.GameFont,"화면 종료가 공용 글꼴을 파괴하지 않음");
        Assert.AreEqual(expectedFont,DeliveryReadableStyle.GameFont);
        }
        yield return new ExitPlayMode();
    }
}

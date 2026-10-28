using System.Collections;
using System.Reflection;
using System.Linq;
using CookAndRun.Delivery;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

public sealed class DeliveryArtworkTests
{
    [Test] public void ImportedArtworkAndSceneReferencesAreComplete()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Tutorial_delivery.unity");
        try
        {
            var c = Object.FindFirstObjectByType<TutorialDeliveryController>(); var v = c.view;
            Assert.AreEqual(12, v.art.foods.Length); Assert.AreEqual(4, v.art.actions.Length);
            Assert.NotNull(v.receipt); Assert.NotNull(v.receipt.blur.blurMaterial); Assert.IsFalse(v.receipt.blur.requestCamera.enabled);
            Assert.AreEqual(4, c.happyFrames.Length); Assert.AreEqual(4, c.angryFrames.Length);
            Assert.IsTrue(c.happyFrames.Concat(c.angryFrames).All(s => s != null));
            foreach (var slot in v.slots) { Assert.AreEqual(v.art.Food("bag"), slot.icon.sprite); Assert.AreEqual(v.art.selection, slot.selection.sprite); }
            foreach (var graphic in v.tooltip.GetComponentsInChildren<Graphic>(true)) Assert.IsFalse(graphic.raycastTarget, graphic.name);
            Assert.AreEqual(v.art.receipt, v.receiptImage.sprite); Assert.AreEqual(v.art.bag, v.bagImage.sprite);
            foreach (var sprite in v.art.foods)
                foreach (var other in v.art.foods.Where(s => s != sprite)) Assert.IsFalse(sprite.rect.Overlaps(other.rect), sprite.name + "/" + other.name);
        }
        finally { EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single); }
    }
    [UnityTest] public IEnumerator ReceiptPrivacyAndActualReactions()
    {
        yield return new EnterPlayMode();
        for (int attempt = 0; attempt < 2; attempt++)
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/Tutorial_delivery.unity",new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
            yield return null;
            var c=Object.FindFirstObjectByType<TutorialDeliveryController>(); var v=c.view; string originalRequest=c.data.order.requestText;
            v.receiptButton.onClick.Invoke(); yield return null;
            Assert.IsFalse(v.receipt.RequestsRevealed); Assert.IsTrue(v.receipt.blur.output.gameObject.activeInHierarchy);
            Assert.IsFalse(v.receipt.requestScroll.gameObject.activeInHierarchy); Assert.NotNull(v.receipt.blur.output.texture);
            Assert.IsTrue(c.playerMovement.enabled); Assert.IsFalse(v.primaryLabel.text.Contains("가방"));
            if(attempt==0) DeliveryPlayTests.Capture(v,"ArtTravelBlur");
            c.player.position=c.customer.position+Vector3.left*1.2f; Physics2D.SyncTransforms(); yield return null;
            Assert.LessOrEqual(Vector2.Distance(c.player.position,c.customer.position),c.interactionRadius,"대화 진입 전 실제 Transform 거리");
            OpenDialogue(c);
            yield return null; yield return null; yield return null;
            Assert.IsTrue(c.CanReadRequests); Assert.IsTrue(v.receipt.RequestsRevealed); Assert.IsFalse(v.receipt.blur.output.gameObject.activeInHierarchy);
            Assert.IsFalse(c.playerMovement.enabled); Assert.AreEqual(originalRequest,v.receipt.requestText.text);
            yield return null;
            if(attempt==0)
            {
                DeliveryPlayTests.Capture(v,"ArtConversation");
                c.player.position+=Vector3.right*20; Physics2D.SyncTransforms(); yield return null; yield return null;
                Assert.IsFalse(v.receipt.RequestsRevealed); Assert.IsTrue(c.playerMovement.enabled);
                DeliveryPlayTests.Capture(v,"ArtRangeExitBlur");
                c.Close(); c.OpenTravelReceipt(); Assert.IsFalse(v.receipt.RequestsRevealed); c.Close();
                c.player.position=c.customer.position+Vector3.left*1.2f; Physics2D.SyncTransforms(); yield return null; yield return null;
                DeliveryPlayTests.Capture(v,"ArtFPrompt");
                typeof(TutorialDeliveryController).GetMethod("OpenOrder",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(c,null);
            }
            c.OpenBag(); if(attempt==0) DeliveryPlayTests.Capture(v,"ArtBag");
            v.ShowTooltip(c.data.practiceBags[attempt==0?2:0]);
            Assert.IsFalse(v.tooltipText.text.Contains(originalRequest));
            if(attempt==0) DeliveryPlayTests.Capture(v,"ArtBagTooltip");
            v.HideTooltip(); c.SelectBag(attempt==0?"봉투-03":"봉투-01"); c.OpenActions(); c.ToggleAction(DeliveryAction.Door);
            if(attempt==0) DeliveryPlayTests.Capture(v,"ArtActions");
            c.OpenConfirmation(); if(attempt==0) DeliveryPlayTests.Capture(v,"ArtConfirmation");
            var position=c.customer.position; var scale=c.customer.localScale;
            float idleFoot=VisibleFoot(c.npcRenderer);
            c.Confirm(); c.Confirm(); Assert.AreEqual(4,c.RemainingBags); Assert.AreEqual(attempt==0,c.LastResult.Success);
            Assert.IsFalse(c.npcAnimator.enabled); Assert.Contains(c.npcRenderer.sprite,attempt==0?c.happyFrames:c.angryFrames);
            Assert.That(Mathf.Abs(VisibleFoot(c.npcRenderer)-idleFoot),Is.LessThan(.035f));
            yield return new WaitForSecondsRealtime(.45f);
            Assert.IsFalse(v.receipt.hint.gameObject.activeInHierarchy,"결과창에 대화 안내를 중복 표시하지 않음");
            DeliveryPlayTests.Capture(v,attempt==0?"ArtSuccessReaction":"ArtAngryReaction");
            Assert.AreEqual(position,c.customer.position); Assert.AreEqual(scale,c.customer.localScale);
            yield return new WaitForSecondsRealtime(c.reactionSeconds);
            Assert.IsTrue(c.npcAnimator.enabled); Assert.IsTrue(v.primary.interactable); Assert.AreEqual(originalRequest,c.data.order.requestText);
        }
        yield return new ExitPlayMode();
    }
    static void OpenDialogue(TutorialDeliveryController c)
    {
        // 배치 환경에서 물리 키 이벤트를 검증했다고 주장하지 않는다. F가 호출하는 동일 진입 함수를 검증한다.
        var open=typeof(TutorialDeliveryController).GetMethod("OpenOrder",BindingFlags.NonPublic|BindingFlags.Instance);
        open.Invoke(c,null); open.Invoke(c,null);
    }
    static float VisibleFoot(SpriteRenderer renderer)
    {
        var sprite=renderer.sprite; var texture=new Texture2D(2,2);
        ImageConversion.LoadImage(texture,System.IO.File.ReadAllBytes(AssetDatabase.GetAssetPath(sprite.texture)));
        int bottom=int.MaxValue;
        for(int y=(int)sprite.rect.yMin;y<(int)sprite.rect.yMax;y++)
        {
            for(int x=(int)sprite.rect.xMin;x<(int)sprite.rect.xMax;x++) if(texture.GetPixel(x,y).a>=.25f) { bottom=y; break; }
            if(bottom!=int.MaxValue) break;
        }
        Object.Destroy(texture);
        return renderer.transform.TransformPoint(new Vector3(0,(bottom-sprite.rect.yMin-sprite.pivot.y)/sprite.pixelsPerUnit,0)).y;
    }
}

using System.Collections;
using System.Reflection;
using CookAndRun.Delivery;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

public sealed class DeliveryPlayTests
{
    [UnityTest] public IEnumerator SavedSceneCanCompleteSuccessAndFailureExactlyOnce()
    {
        yield return new EnterPlayMode();
        for (int attempt = 0; attempt < 2; attempt++)
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/Tutorial_delivery.unity", new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
            yield return null;
            var c = Object.FindFirstObjectByType<TutorialDeliveryController>();
            Assert.NotNull(c); var v = c.view;
            // NPC와 겹치지 않는 상호작용 거리에서 검증하여 반응 영역도 확인한다.
            c.player.position = c.customer.position + Vector3.left * 1.2f;
            yield return null;
            Assert.IsTrue(v.prompt.activeSelf);
            typeof(TutorialDeliveryController).GetMethod("OpenOrder", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(c, null);
            v.primary.onClick.Invoke(); Assert.IsTrue(v.bagArea.activeSelf);
            var bagId = attempt == 0 ? "봉투-03" : "봉투-01";
            c.SelectBag(bagId); v.ShowTooltip(c.data.practiceBags[attempt == 0 ? 2 : 0]);
            if (attempt == 0) { yield return null; Capture(v, "DeliveryBag"); }
            v.primary.onClick.Invoke(); c.ToggleAction(DeliveryAction.Door); v.primary.onClick.Invoke();
            int events = 0; System.Action<DeliveryResult> handler = result => events++;
            c.DeliveryCompleted += handler;
            v.primary.onClick.Invoke(); c.Confirm();
            Assert.NotNull(c.LastResult); Assert.AreEqual(attempt == 0, c.LastResult.Success);
            Assert.AreEqual(4, c.RemainingBags); Assert.AreEqual(1, events);
            Assert.IsFalse(v.primary.interactable);
            yield return new WaitForSecondsRealtime(c.reactionSeconds + .2f);
            Assert.IsTrue(v.primary.interactable);
            if (attempt == 0) { yield return null; Capture(v, "DeliveryResult"); }
            v.primary.onClick.Invoke(); Assert.AreEqual("가게로 돌아가기", v.primaryLabel.text);
            Assert.AreEqual(4, c.RemainingBags); Assert.AreEqual(1, events);
            c.DeliveryCompleted -= handler;
            if (attempt == 1)
            {
                c.shopScene = "missing-shop"; c.ReturnToShop(); StringAssert.Contains("빌드 목록", v.message.text);
                c.shopScene = "Kitchen"; c.ReturnToShop(); c.ReturnToShop();
                yield return null;
                for (int i = 0; i < 300 && UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "Kitchen"; i++) yield return null;
                Assert.AreEqual("Kitchen", UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
            }
        }
        yield return new ExitPlayMode();
    }
    internal static void Capture(TutorialDeliveryView view, string name, int width = 1280, int height = 900, System.Action validate = null)
    {
        var canvas = view.GetComponent<Canvas>(); var camera = Camera.main;
        var mode = canvas.renderMode; var oldCamera = canvas.worldCamera;
        var scaler = canvas.GetComponent<UnityEngine.UI.CanvasScaler>(); bool scalerEnabled = scaler.enabled;
        float oldScale = canvas.scaleFactor;
        float oldDistance = canvas.planeDistance;
        var target = new RenderTexture(width, height, 24);
        var oldTarget = camera.targetTexture; var oldActive = RenderTexture.active;
        var image = new Texture2D(width, height, TextureFormat.RGB24, false);
        try
        {
            canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 1;
            camera.targetTexture = target;
            scaler.enabled = false;
            canvas.scaleFactor = Mathf.Sqrt((width / scaler.referenceResolution.x) * (height / scaler.referenceResolution.y));
            Canvas.ForceUpdateCanvases();
            var minimap = Object.FindFirstObjectByType<DeliveryMinimap>();
            if (minimap != null) minimap.Refresh();
            Canvas.ForceUpdateCanvases(); validate?.Invoke(); camera.Render();
            RenderTexture.active = target; image.ReadPixels(new Rect(0, 0, width, height), 0, 0); image.Apply();
            // Unity 종료 시 정리되는 Temp 대신 검증 자료 폴더에 보관한다.
            var directory = System.IO.Path.GetFullPath(Application.dataPath + "/../Documentation/DeliveryValidation");
            System.IO.Directory.CreateDirectory(directory);
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(directory, name + ".png"), image.EncodeToPNG());
        }
        finally
        {
            camera.targetTexture = oldTarget; RenderTexture.active = oldActive;
            canvas.renderMode = mode; canvas.worldCamera = oldCamera; canvas.planeDistance = oldDistance;
            canvas.scaleFactor = oldScale; scaler.enabled = scalerEnabled;
            Object.Destroy(image); Object.Destroy(target);
        }
    }
}

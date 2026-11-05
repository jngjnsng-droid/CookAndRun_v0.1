using System.Collections;
using System.Reflection;
using CookAndRun.Delivery;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

public sealed class DeliveryPlayTests
{
    [UnityTest] public IEnumerator NumberShortcutsRespectStateHoldModalsAndMouseDeduplication()
    {
        yield return new EnterPlayMode();
        var previousSettings=UnityEngine.InputSystem.InputSystem.settings;
        var settings=Object.Instantiate(previousSettings);
        settings.backgroundBehavior=UnityEngine.InputSystem.InputSettings.BackgroundBehavior.IgnoreFocus;
        settings.editorInputBehaviorInPlayMode=UnityEngine.InputSystem.InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        UnityEngine.InputSystem.InputSystem.settings=settings;
        var keyboard=UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Keyboard>();keyboard.MakeCurrent();
        try {
            for(int number=1;number<=3;number++) {
                yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/Tutorial_delivery.unity",new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));yield return null;
                var c=Object.FindFirstObjectByType<TutorialDeliveryController>();var v=c.view;
                c.playerMovement.enabled=false;c.playerBody.simulated=false;c.player.position=c.doorstep.position+Vector3.left*(c.doorRadius*.5f);
                ApplyKeys(c,keyboard,UnityEngine.InputSystem.Key.F,UnityEngine.InputSystem.Key.Digit1);
                Assert.IsTrue(v.actionArea.activeSelf);Assert.AreEqual(DeliveryAction.None,c.PerformedActions(c.data.order.orderId),"F와 숫자를 함께 눌러도 메뉴만 열기");
                ApplyKeys(c,keyboard);yield return null;
                c.OpenTravelReceipt();ApplyKeys(c,keyboard,UnityEngine.InputSystem.Key.Digit2);
                Assert.AreEqual(DeliveryCustomerState.Inside,c.CustomerState);Assert.IsFalse(c.ActivateInteractionSlot(1));
                ApplyKeys(c,keyboard,UnityEngine.InputSystem.Key.Escape);ApplyKeys(c,keyboard);yield return null;
                Time.timeScale=0;ApplyKeys(c,keyboard,UnityEngine.InputSystem.Key.Digit1);
                Assert.AreEqual(DeliveryAction.None,c.PerformedActions(c.data.order.orderId));
                ApplyKeys(c,keyboard);Time.timeScale=1;yield return null;
                var key=number==1?UnityEngine.InputSystem.Key.Digit1:number==2?UnityEngine.InputSystem.Key.Digit2:UnityEngine.InputSystem.Key.Digit3;
                ApplyKeys(c,keyboard,key);
                Assert.IsFalse(c.ActivateInteractionSlot(number),"같은 프레임 마우스/키보드 중복 거부");
                if(number==3) {
                    Assert.IsTrue(v.bagArea.activeInHierarchy);Assert.AreEqual(DeliveryCustomerState.Inside,c.CustomerState);
                    ApplyKeys(c,keyboard,UnityEngine.InputSystem.Key.Digit2);Assert.AreEqual(DeliveryAction.None,c.PerformedActions(c.data.order.orderId));
                    c.SelectBag("봉투-03");c.OpenConfirmation();ApplyKeys(c,keyboard,UnityEngine.InputSystem.Key.F);
                    Assert.IsNull(c.LastResult);Assert.AreEqual(5,c.RemainingBags,"F는 최종 확인으로 전달되지 않음");
                } else {
                    var action=number==1?DeliveryAction.Knock:DeliveryAction.Bell;
                    Assert.AreEqual(action,c.PerformedActions(c.data.order.orderId));
                    float until=Time.realtimeSinceStartup+6;
                    while(c.CustomerState!=DeliveryCustomerState.Available && Time.realtimeSinceStartup<until) yield return null;
                    Assert.AreEqual(DeliveryCustomerState.Available,c.CustomerState);
                    UnityEngine.InputSystem.InputSystem.Update();c.SendMessage("Update");Assert.AreEqual(action,c.PerformedActions(c.data.order.orderId),"길게 누름은 반복 호출하지 않음");
                    ApplyKeys(c,keyboard);c.player.position=c.doorstep.position+Vector3.right*(c.doorRadius*.8f);
                    ApplyKeys(c,keyboard,UnityEngine.InputSystem.Key.F);ApplyKeys(c,keyboard);yield return null;
                    Assert.IsTrue(c.CanReadRequests,"고객 등장 전후 요청은 항상 공개");
                    Assert.IsNull(v.actionArea.transform.Find("TalkToCustomer"));
                    ApplyKeys(c,keyboard,UnityEngine.InputSystem.Key.Digit3);Assert.IsFalse(v.bagArea.activeInHierarchy,"나온 뒤 3은 무효");
                    ApplyKeys(c,keyboard);yield return null;
                    ApplyKeys(c,keyboard,UnityEngine.InputSystem.Key.Digit2);Assert.IsFalse(v.bagArea.activeInHierarchy,"나온 뒤 2 문 앞 두기도 무효");
                    ApplyKeys(c,keyboard);yield return null;
                    Assert.IsFalse(v.actionButtons[2].gameObject.activeSelf);
                    ApplyKeys(c,keyboard,UnityEngine.InputSystem.Key.Digit1);Assert.IsTrue(v.bagArea.activeInHierarchy,"나온 뒤 1 직접 전달만 허용");
                    Assert.IsFalse(c.ActivateInteractionSlot(number==1?2:1),"같은 프레임 중복 전달 선택 거부");
                    Assert.That(c.SelectedPlan & DeliveryAction.Hand,Is.EqualTo(DeliveryAction.Hand));
                }
                ApplyKeys(c,keyboard);c.Close();yield return null;
                ApplyKeys(c,keyboard,UnityEngine.InputSystem.Key.Digit1);Assert.IsFalse(v.actionArea.activeSelf,"닫힌 메뉴 단축키 무효");
                ApplyKeys(c,keyboard);yield return null;
            }
        } finally {Time.timeScale=1;UnityEngine.InputSystem.InputSystem.RemoveDevice(keyboard);UnityEngine.InputSystem.InputSystem.settings=previousSettings;Object.Destroy(settings);}
        yield return new ExitPlayMode();
    }
    [UnityTest] public IEnumerator KeyboardAndPointerRoutingUseSavedUi()
    {
        yield return new EnterPlayMode();
        yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/Tutorial_delivery.unity",new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
        yield return null;
        var c=Object.FindFirstObjectByType<TutorialDeliveryController>();var v=c.view;
        c.playerMovement.enabled=false;c.playerBody.simulated=false;c.player.position=c.doorstep.position+Vector3.left*(c.doorRadius*.5f);
        var previousSettings=UnityEngine.InputSystem.InputSystem.settings;
        var inputSettings=Object.Instantiate(previousSettings);
        inputSettings.backgroundBehavior=UnityEngine.InputSystem.InputSettings.BackgroundBehavior.IgnoreFocus;
        inputSettings.editorInputBehaviorInPlayMode=UnityEngine.InputSystem.InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        UnityEngine.InputSystem.InputSystem.settings=inputSettings;
        var keyboard=UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Keyboard>();
        UnityEngine.InputSystem.InputSystem.EnableDevice(keyboard); keyboard.MakeCurrent();
        try {
            ApplyKeys(c,keyboard,UnityEngine.InputSystem.Key.F);
            Assert.IsTrue(v.actionArea.activeSelf,"합성 F 입력으로 저장된 메뉴 열기");
            ApplyKeys(c,keyboard);
            yield return null; // 진입 프레임에는 마우스도 실행하지 않는다.
            ClickSavedUi(v,(RectTransform)v.actionButtons[2].transform.Find("ActionIcon"));
            Assert.IsTrue(v.bagArea.activeInHierarchy,"아이콘 영역도 전달 버튼 전체로 연결");
            ClickSavedUi(v,(RectTransform)v.slots[2].transform); Assert.IsTrue(v.slots[2].selection.enabled);
            ClickSavedUi(v,(RectTransform)v.receiptButton.transform);Assert.IsTrue(v.IsReceiptOpen);Assert.IsFalse(v.window.activeSelf);
            ApplyKeys(c,keyboard,UnityEngine.InputSystem.Key.Escape);
            Assert.IsFalse(v.IsReceiptOpen);Assert.IsTrue(v.window.activeSelf,"첫 ESC는 영수증만 닫고 가방 복원");
            ApplyKeys(c,keyboard);
            ApplyKeys(c,keyboard,UnityEngine.InputSystem.Key.Escape);
            Assert.IsFalse(v.window.activeSelf);Assert.IsNull(c.LastResult);Assert.AreEqual(5,c.RemainingBags);
        } finally { UnityEngine.InputSystem.InputSystem.RemoveDevice(keyboard); UnityEngine.InputSystem.InputSystem.settings=previousSettings;Object.Destroy(inputSettings); }
        yield return new ExitPlayMode();
    }
    static void ApplyKeys(TutorialDeliveryController c,UnityEngine.InputSystem.Keyboard keyboard,params UnityEngine.InputSystem.Key[] keys)
    {
        // 배치 Test Runner의 코루틴/입력 갱신 순서와 무관하게 합성 입력을 처리한 같은 프레임의 Update를 검증한다.
        UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard,new UnityEngine.InputSystem.LowLevel.KeyboardState(keys));
        UnityEngine.InputSystem.InputSystem.Update();
        foreach(var key in keys) Assert.IsTrue(keyboard[key].wasPressedThisFrame,"합성 키 상태: "+key);
        c.SendMessage("Update");
    }
    static void ClickSavedUi(TutorialDeliveryView view,RectTransform rect)
    {
        Capture(view,"SyntheticRouting",1280,900,()=> { Camera.main.Render(); ClickAt(rect); });
    }
    static void ClickAt(RectTransform rect)
    {
        Canvas.ForceUpdateCanvases();
        var events=UnityEngine.EventSystems.EventSystem.current;
        var canvas=rect.GetComponentInParent<Canvas>().rootCanvas;
        var pointer=new UnityEngine.EventSystems.PointerEventData(events) { position=RectTransformUtility.WorldToScreenPoint(canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera,rect.position),button=UnityEngine.EventSystems.PointerEventData.InputButton.Left };
        var hits=new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>(); events.RaycastAll(pointer,hits);
        var graphic=rect.GetComponentInParent<UnityEngine.UI.Button>().targetGraphic;
        Assert.IsNotEmpty(hits,"저장된 UI의 포인터 입력 대상: "+rect.name+", point="+pointer.position+", canvas="+canvas.name+", raycaster="+canvas.GetComponent<UnityEngine.UI.GraphicRaycaster>()+", active="+graphic.isActiveAndEnabled+", cull="+graphic.canvasRenderer.cull+", raycast="+graphic.raycastTarget);
        Assert.NotNull(UnityEngine.EventSystems.ExecuteEvents.ExecuteHierarchy(hits[0].gameObject,pointer,UnityEngine.EventSystems.ExecuteEvents.pointerClickHandler),"최상위 레이캐스트 대상의 클릭 전달: "+hits[0].gameObject.name);
    }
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
            c.player.position = c.doorstep.position + Vector3.left * (c.doorRadius*.5f);
            yield return null;
            Assert.IsTrue(v.prompt.activeSelf);
            typeof(TutorialDeliveryController).GetMethod("OpenOrder", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(c, null);
            Assert.IsTrue(v.actionArea.activeSelf); Assert.IsFalse(c.npcRenderer.enabled);
            yield return null;
            v.actionButtons[2].onClick.Invoke(); Assert.IsTrue(v.bagArea.activeSelf);
            var bagId = attempt == 0 ? "봉투-03" : "봉투-01";
            c.SelectBag(bagId); v.ShowTooltip(c.data.practiceBags[attempt == 0 ? 2 : 0]);
            if (attempt == 0) { yield return null; Capture(v, "DeliveryBag"); }
            v.primary.onClick.Invoke();
            int events = 0; System.Action<DeliveryResult> handler = result => events++;
            c.DeliveryCompleted += handler;
            v.primary.onClick.Invoke(); c.Confirm();
            Assert.NotNull(c.LastResult); Assert.AreEqual(attempt == 0, c.LastResult.Success);
            Assert.AreEqual(4, c.RemainingBags); Assert.AreEqual(1, events);
            Assert.IsFalse(v.window.activeSelf);
            float deadline=Time.realtimeSinceStartup+8;
            while(!c.ReactionFinished && Time.realtimeSinceStartup<deadline) yield return null;
            Assert.IsTrue(c.ReactionFinished);
            Assert.IsFalse(c.npcRenderer.enabled, "고객을 부르지 않은 배달은 NPC 없이 완료");
            Assert.IsFalse(v.customerPortrait.gameObject.activeSelf);
            Assert.IsFalse(c.firstPerson.IsOpen);Assert.IsTrue(c.playerMovement.enabled);
            if (attempt == 0) { yield return null; Capture(v, "DeliveryResult"); }
            Assert.AreEqual(attempt==0?"가게에서 시작하기":"주방에서 다시 준비하기", c.firstPerson.returnButton.GetComponentInChildren<UnityEngine.UI.Text>().text);
            Assert.AreEqual(4, c.RemainingBags); Assert.AreEqual(1, events);
            c.DeliveryCompleted -= handler;
            if (attempt == 0)
            {
                c.shopScene = "missing-shop"; c.ReturnToShop(); StringAssert.Contains("빌드 목록", v.message.text);
                c.shopScene = "Stage1_Start";
            }
            else
            {
                c.ReturnToShop(); c.ReturnToShop();
                yield return null;
                // Wait for the real-time scene fade, independently of batch-mode frame rate.
                float retryDeadline = Time.realtimeSinceStartup + 15f;
                while ((c != null || CookAndRun.Progression.GameplayLoadingBridge.IsTransitionActive) && Time.realtimeSinceStartup < retryDeadline) yield return null;
                Assert.IsTrue(c==null,"실패한 튜토리얼을 새로 로드한다");
                Assert.AreEqual("Tutorial_delivery", UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
                var retried=Object.FindFirstObjectByType<TutorialDeliveryController>();
                Assert.IsNull(retried.LastResult);Assert.AreEqual(5,retried.RemainingBags);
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
            if(view.firstPerson!=null)typeof(DeliveryFirstPersonPresentation).GetMethod("LateUpdate",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(view.firstPerson,null);
            typeof(TutorialDeliveryView).GetMethod("LateUpdate", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(view,null);
            Canvas.ForceUpdateCanvases();
            var minimap = Object.FindFirstObjectByType<DeliveryMinimap>();
            if (minimap != null) minimap.Refresh();
            Canvas.ForceUpdateCanvases(); validate?.Invoke(); camera.Render();
            RenderTexture.active = target; image.ReadPixels(new Rect(0, 0, width, height), 0, 0); image.Apply();
            // Unity 종료 시 정리되는 Temp 대신 검증 자료 폴더에 보관한다.
            var directory = System.IO.Path.GetFullPath(Application.dataPath + "/../Documentation/DeliveryValidation");
            string captureRoot=System.Environment.GetEnvironmentVariable("CNR_DELIVERY_CAPTURE_ROOT");
            if(!string.IsNullOrEmpty(captureRoot) && !name.StartsWith("Closeup/") && !name.StartsWith("../AnimationPackV3/"))name=captureRoot+"/"+name;
            System.IO.Directory.CreateDirectory(directory);
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(System.IO.Path.Combine(directory,name+".png")));
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(directory, name + ".png"), image.EncodeToPNG());
        }
        finally
        {
            camera.targetTexture = oldTarget; RenderTexture.active = oldActive;
            canvas.renderMode = mode; canvas.worldCamera = oldCamera; canvas.planeDistance = oldDistance;
            canvas.scaleFactor = oldScale; scaler.enabled = scalerEnabled;
            if(Application.isPlaying) {Object.Destroy(image);Object.Destroy(target);}
            else {Object.DestroyImmediate(image);Object.DestroyImmediate(target);}
        }
    }
}

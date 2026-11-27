using System.Collections.Generic;
using CookAndRun.Cooking;
using CookAndRun.Delivery;
using CookAndRun.Opening;
using CookAndRun.Progression;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
namespace CookAndRun.Presentation
{
    /// <summary>공용 크림색 설명 칸과 키 눌림 이미지, 실제 상호작용 지점의 화살표로 안내한다. 상태 변경은 A에 요청한다.</summary>
    [DefaultExecutionOrder(22000)]
    public sealed class GuidedKitchenTutorial : MonoBehaviour
    {
        public GameObject panel;
        public Image card, targetArrow;
        public Text instruction, progress, targetLabel;
        public RectTransform targetLabelPanel, finishOutline;
        public GuidedTutorialArt art;
        readonly List<Sprite> owned = new List<Sprite>();
        Sprite patty, store, fries, drink, assembly, packing, deposit, moveCard, runCard;
        Material keyTint;
        Texture2D movementTexture;
        static GuidedKitchenTutorial instance;
        Transform trackedPlayer;
        Vector3 previousPosition;
        double walked, ran;
        TutorialGuideStep displayed = (TutorialGuideStep)(-1);
        float changedAt;
        float moveKeyHeldFor, runKeyHeldFor;
        bool moveKeySeen, runKeySeen;
        int runToken = -1;
        bool sawOrder, burnSpaceReleased;
        Vector3? worldTarget;
        RectTransform uiTarget;
        string targetText;
        BurgerAssemblyController assemblyController;
        SpriteRenderer promptToHide, hiddenPrompt, extraPromptToHide, hiddenExtra;
        bool previousPromptOff, previousExtraOff;
        bool deliveryGuide, showingRules, showingCookingLesson;
        CanvasGroup cardVisibility;
        string deliveryGuideKey;
        float deliveryGuideChangedAt, selectedBagSeenFor;
        string observedBag;
        TutorialDeliveryController guidedDelivery;
        bool doorVisible;
        enum FocusArea { Control, ReceiptButton, Ingredients }
        enum MarkerSide { Above, Below, Left, Right }
        FocusArea focusArea;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatic(){instance=null;}
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Bootstrap(){var prefab=Resources.Load<GuidedKitchenTutorial>("GuidedKitchenTutorial");if(prefab!=null)Instantiate(prefab);}
        void Awake()
        {
            if(instance!=null){Destroy(gameObject);return;}instance=this;DontDestroyOnLoad(gameObject);
            DeliveryUiLayout.GuideCard=panel.transform as RectTransform;
            cardVisibility=panel.GetComponent<CanvasGroup>();if(cardVisibility==null)cardVisibility=panel.AddComponent<CanvasGroup>();
            cardVisibility.blocksRaycasts=false;
            var movement=art.movementAtlas!=null?art.movementAtlas:art.move.texture;
            movementTexture=movement;
            moveCard=Sprite.Create(movement,new Rect(0,877,movement.width,435),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
            runCard=Sprite.Create(movement,new Rect(0,458,movement.width,419),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
            owned.Add(moveCard);owned.Add(runCard);
            BuildPressedKeys(movement);
            patty=Crop(0,747,753,247);fries=Crop(776,747,729,247);drink=Crop(28,492,726,249);assembly=Crop(780,491,726,253);
            packing=Crop(29,235,726,249);store=Crop(780,235,739,249);deposit=Crop(29,15,823,215);
            targetArrow.sprite=art.directionArrow!=null?art.directionArrow:Crop(1210,57,135,123);
            var darkBacking=panel.transform.Find("CardBacking");if(darkBacking!=null)darkBacking.gameObject.SetActive(false);
            DeliveryReadableStyle.FramePanel(panel);
            DeliveryReadableStyle.TextStyle(progress,24,true);
            DeliveryReadableStyle.TextStyle(instruction,22);
            var darkTarget=targetLabelPanel.Find("TargetLabelBacking");if(darkTarget!=null)darkTarget.gameObject.SetActive(false);
            DeliveryReadableStyle.FramePanel(targetLabelPanel.gameObject);
            DeliveryReadableStyle.TextStyle(targetLabel,20,true);
            // 안내는 조립(200), 공용 HUD(220)보다 앞인 전용 루트 Canvas(250)에 둔다.
            // 버튼의 마스크/잘라내기를 상속하지 않고 모든 안내 그래픽은 클릭을 통과시킨다.
            targetArrow.transform.SetParent(transform,false);targetLabelPanel.SetParent(transform,false);finishOutline.SetParent(transform,false);
            finishOutline.SetSiblingIndex(1);targetArrow.transform.SetAsLastSibling();targetLabelPanel.SetAsLastSibling();
            foreach(var graphic in GetComponentsInChildren<Graphic>(true))graphic.raycastTarget=false;
            foreach(var graphic in GetComponentsInChildren<MaskableGraphic>(true))graphic.maskable=false;
            var raycaster=GetComponent<GraphicRaycaster>();if(raycaster!=null)raycaster.enabled=false;
            panel.SetActive(false);HideTarget();
        }
        Sprite Crop(float x,float y,float w,float h)
        {
            var sprite=Sprite.Create(art.cookingAtlas,new Rect(x,y,w,h),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);owned.Add(sprite);return sprite;
        }
        void BuildPressedKeys(Texture2D texture)
        {
            var shader=Resources.Load<Shader>("TutorialKeyTint");
            if(shader!=null)keyTint=new Material(shader);
        }
        void UpdatePressedKeys(TutorialGuideStep step,bool arrowLeft,bool arrowRight,bool a,bool d,bool shift)
        {
            bool moving=step==TutorialGuideStep.Move, running=step==TutorialGuideStep.Run;
            card.material=moving||running?keyTint:null;
            if(keyTint==null)return;
            // 원본 아틀라스 좌표로 면 색만 바꾼다. 안내 이미지와 하이라이트가 동일한 UV와 비율을 사용한다.
            keyTint.SetVector("_Key0",new Vector4(208,142,350,284));
            keyTint.SetVector("_Key1",new Vector4(367,142,508,284));
            keyTint.SetVector("_Key2",moving?new Vector4(691,142,832,284):new Vector4(238,572,384,714));
            keyTint.SetVector("_Key3",moving?new Vector4(850,142,992,284):new Vector4(400,572,547,714));
            keyTint.SetVector("_Key4",new Vector4(657,577,962,714));
            keyTint.SetVector("_Pressed",new Vector4(moving&&arrowLeft?1:0,moving&&arrowRight?1:0,a||(running&&arrowLeft)?1:0,d||(running&&arrowRight)?1:0));
            keyTint.SetFloat("_Shift",running&&shift?1:0);
        }
        void Update()
        {
            cardVisibility.alpha=1;
            if(showingCookingLesson){panel.SetActive(false);HideTarget();return;}
            if(GameplayLoadingBridge.IsTutorialMode && GameplayLoadingBridge.GuideStep==TutorialGuideStep.StageRules && !GameplayLoadingBridge.IsSceneSwitching) {
                panel.SetActive(false);HideTarget();RestorePrompt();
                if(!showingRules){showingRules=true;StartCoroutine(ShowRules());}
                return;
            }
            var run=Stage1Run.Instance;var pack=Object.FindFirstObjectByType<PackingController>();
            bool ownedPacking=pack!=null&&pack.IsOpen;
            string scene=SceneManager.GetActiveScene().name;
            var delivery=Object.FindFirstObjectByType<TutorialDeliveryController>();
            deliveryGuide=GameplayLoadingBridge.IsTutorialMode && run!=null && delivery!=null && scene==run.DeliveryScene;
            if(deliveryGuide) {
                RestorePrompt();trackedPlayer=null;assemblyController=null;
                bool visible=delivery.CanShowGuide && !GameplayLoadingBridge.IsSceneSwitching && !GameplayLoadingBridge.IsTransitionActive &&
                    !GameplayLoadingBridge.IsSystemMenuOpen && delivery.InteractionStage!=6;
                panel.SetActive(visible);
                if(!visible){HideTarget();return;}
                RefreshDelivery(delivery,run);return;
            }
            // 주방 단계 관측이 남아 있어도 배달 맵에서는 냉장고/조리대 안내를 표시하지 않는다.
            bool show=GameplayLoadingBridge.IsTutorialMode&&run!=null&&!GameplayLoadingBridge.IsSceneSwitching&&!GameplayLoadingBridge.IsTransitionActive&&
                !GameplayLoadingBridge.IsSystemMenuOpen&&(GameplayLoadingBridge.CanGuideTutorial||ownedPacking)&&
                (scene=="Kitchen"||scene=="Making_Burger");
            panel.SetActive(show);
            if(!show){trackedPlayer=null;HideTarget();RestorePrompt();return;}
            if(runToken!=run.AttemptToken){runToken=run.AttemptToken;walked=ran=0;sawOrder=false;displayed=(TutorialGuideStep)(-1);moveKeySeen=runKeySeen=false;moveKeyHeldFor=runKeyHeldFor=0;}
            assemblyController=Object.FindFirstObjectByType<BurgerAssemblyController>();
            var state=GameplayLoadingBridge.GuideStep;
            var lessonGrill=Object.FindFirstObjectByType<GrillSystem>();var lessonFryer=Object.FindFirstObjectByType<FryerSystem>();
            bool needsBurnDialogue = state == TutorialGuideStep.CookPatty && lessonGrill != null &&
                lessonGrill.TutorialPattyState == PattyState.Burnt && !GameplayLoadingBridge.TutorialBurnExplained;
            if (needsBurnDialogue)
            {
                bool pressed = Keyboard.current?.spaceKey.isPressed == true;
                if (burnSpaceReleased && pressed) GameplayLoadingBridge.ConfirmTutorialBurn();
                burnSpaceReleased = !pressed;
            }
            else burnSpaceReleased = false;
            bool pattyLesson= state==TutorialGuideStep.CookPatty && !GameplayLoadingBridge.TutorialPattyLessonRead && lessonGrill!=null && GameplayLoadingBridge.TutorialBurnExplained &&
                (lessonGrill.TutorialPattyState==PattyState.Burnt || lessonGrill.TutorialPattyState==PattyState.Cooking);
            bool friesLesson=state==TutorialGuideStep.FryFries && !GameplayLoadingBridge.TutorialFriesLessonRead && lessonFryer!=null && lessonFryer.TutorialCookingState==PattyState.Cooking;
            if((pattyLesson || friesLesson) && !ownedPacking && GameplayLoadingBridge.CanGuideTutorial) {
                showingCookingLesson=true;panel.SetActive(false);HideTarget();
                promptToHide = friesLesson ? lessonFryer.TutorialPrompt : lessonGrill.TutorialPrompt;
                extraPromptToHide = null;
                HideDuplicatePrompt();
                StartCoroutine(ShowCookingLesson(friesLesson,friesLesson?lessonFryer.CookSeconds:lessonGrill.CookSeconds,friesLesson?lessonFryer.BurnAfterSeconds:lessonGrill.BurnAfterSeconds));return;
            }
            var visibleStep=assemblyController!=null?TutorialGuideStep.AssembleBurger:state;
            if(displayed!=visibleStep){displayed=visibleStep;changedAt=Time.unscaledTime;moveKeySeen=runKeySeen=false;moveKeyHeldFor=runKeyHeldFor=0;}
            var opening=Object.FindFirstObjectByType<KitchenOpening>();
            bool ordersOpen=run.hud!=null&&run.hud.ordersPanel.activeSelf;
            sawOrder|=ordersOpen||(opening!=null&&opening.IsOrderChecked);
            var order=run.Batch!=null&&run.Batch.OrderIds.Length>0?run.Batch.Delivery.ReadOrder(run.Batch.OrderIds[0]):null;
            Refresh(visibleStep,run,pack,opening,order,ordersOpen);

            var keyboard=Keyboard.current;
            bool a=keyboard!=null&&keyboard.aKey.isPressed,d=keyboard!=null&&keyboard.dKey.isPressed;
            bool arrowLeft=keyboard!=null&&keyboard.leftArrowKey.isPressed,arrowRight=keyboard!=null&&keyboard.rightArrowKey.isPressed;
            bool left=a||arrowLeft,right=d||arrowRight;
            bool shift=keyboard!=null&&keyboard.leftShiftKey.isPressed;
            UpdatePressedKeys(visibleStep,arrowLeft,arrowRight,a,d,shift);
            if(visibleStep==TutorialGuideStep.Move){if(left||right)moveKeySeen=true;if(moveKeySeen)moveKeyHeldFor+=Time.unscaledDeltaTime;}
            if(visibleStep==TutorialGuideStep.Run){if((left||right)&&shift)runKeySeen=true;if(runKeySeen)runKeyHeldFor+=Time.unscaledDeltaTime;}
            HideDuplicatePrompt();
            var player=Object.FindFirstObjectByType<PlayerMovement>();
            if(player!=null)
            {
                if(trackedPlayer==player.transform)
                {
                    double delta=Mathf.Abs(previousPosition.x-player.transform.position.x);var keys=Keyboard.current;
                    bool walking=left||right;
                    if(delta<1&&walking&&GameplayLoadingBridge.CanGuideTutorial){walked+=delta;if(keys.leftShiftKey.isPressed)ran+=delta;}
                }
                trackedPlayer=player.transform;previousPosition=trackedPlayer.position;
            }
            if(!GameplayLoadingBridge.CanGuideTutorial&&!ownedPacking)return;
            var inventory=Object.FindFirstObjectByType<KitchenPattyInventory>();
            bool atGrill = lessonGrill != null && lessonGrill.IsTutorialInRange;
            GameplayLoadingBridge.ObserveTutorialGuide(new TutorialGuideObservation{
                atGrill=atGrill,orderChecked=sawOrder&&!ordersOpen,walkedDistance=walked,ranDistance=ran,ownedPackingOverlay=ownedPacking,
                holdCurrentCard=Time.unscaledTime-changedAt<1.2f ||
                    (visibleStep==TutorialGuideStep.Move && !atGrill && (!moveKeySeen||moveKeyHeldFor<1f)) ||
                    (visibleStep==TutorialGuideStep.Run && !atGrill && (!runKeySeen||runKeyHeldFor<1f)),
                cookedPatties=inventory==null?0:inventory.CookedPattyCount,trayPatties=PattyTrayStock.Instance.Count,
                fries=inventory==null?0:inventory.CountOf(FoodItem.FrenchFries),drinks=inventory==null?0:inventory.CountOf(OrderedDrink(order)),
                burgers=inventory==null?0:inventory.CountOf(FoodItem.Burger),packingFoods=pack?.State==null?0:pack.State.Count,
                packedBags=pack==null?run.Batch?.Delivery.BagCount??0:pack.TotalBagCount,
                deliverySucceeded=run.Batch!=null&&run.Batch.OrderIds.Length>0&&run.Batch.Delivery.GetResult(run.Batch.OrderIds[0])?.Success==true
            });
        }
        System.Collections.IEnumerator ShowCookingLesson(bool fries,double cook,double burn)
        {
            var lesson=gameObject.AddComponent<TutorialCookingLesson>();
            yield return lesson.Present(transform,fries,cook,burn);
            showingCookingLesson=false;Destroy(lesson);
        }
        System.Collections.IEnumerator ShowRules()
        {
            var briefing=gameObject.AddComponent<TutorialBriefing>();
            yield return briefing.PresentRules(transform);
            showingRules=false;Destroy(briefing);
        }
        static FoodItem OrderedDrink(DeliveryOrder order)
        {
            if(order?.expected?.foods!=null)foreach(var food in order.expected.foods)
                switch(food.id){case "cola":return FoodItem.ColaCan;case "cola-bottle":return FoodItem.ColaBottle;case "zero-cola":return FoodItem.ZeroColaCan;case "zero-cola-bottle":return FoodItem.ZeroColaBottle;}
            return FoodItem.ZeroColaCan;
        }
        void RefreshDelivery(TutorialDeliveryController delivery,Stage1Run run)
        {
            var view=delivery.view;
            worldTarget=null;uiTarget=null;targetText="";focusArea=FocusArea.Control;
            card.gameObject.SetActive(false);
            card.material=null;
            progress.gameObject.SetActive(true);instruction.gameObject.SetActive(true);
            progress.text="배달 안내";
            ((RectTransform)panel.transform).sizeDelta=new Vector2(460,154);
            instruction.rectTransform.anchoredPosition=new Vector2(0,-48);
            instruction.rectTransform.sizeDelta=new Vector2(424,94);
            string text,hint,keyName;
            if(delivery.InteractionStage==6) {
                keyName="success";text=delivery.TutorialResultMessage;
                hint="스테이지 선택하기를 눌러 튜토리얼을 마무리하세요.";
                uiTarget=delivery.firstPerson!=null?delivery.firstPerson.returnButton.transform as RectTransform:view.primary.transform as RectTransform;
            } else if(delivery.InteractionStage==4) {
                keyName="confirm";text="주문과 봉투 내용을 비교하고 전달을 확인하세요.";
                hint="음식·재료·수량과 전달 방식을 확인한 뒤 전달 확정을 누르세요.";
                uiTarget=view.primary.transform as RectTransform;
            } else if(delivery.InteractionStage==2) {
                if(observedBag!=delivery.SelectedBagId){observedBag=delivery.SelectedBagId;selectedBagSeenFor=0;}
                if(observedBag!=null && view.tooltip.activeInHierarchy)selectedBagSeenFor+=Time.deltaTime;
                bool contents=observedBag!=null;
                keyName=contents?(selectedBagSeenFor<2?"bag-contents":"bag-review"):"bag";
                text=contents?"왼쪽 위 주문과 봉투의 변경 재료를 비교해요.":"포장한 봉투를 선택하세요.";
                hint=contents?"봉투에는 기본 버거에서 빼거나 추가한 재료만 표시돼요.":"봉투에 마우스를 올려 변경 재료를 보고 선택하세요.";
                uiTarget=contents?(selectedBagSeenFor<2?view.contents.scroll.viewport:view.primary.transform as RectTransform):null;
                if(contents && selectedBagSeenFor<2)focusArea=FocusArea.Ingredients;
                if(!contents)foreach(var slot in view.slots)if(slot.gameObject.activeInHierarchy && slot.BagId!=null){uiTarget=slot.button.transform as RectTransform;break;}
            } else if(delivery.InteractionStage==1) {
                bool available=delivery.CustomerState==DeliveryCustomerState.Available;
                if(!delivery.RequestsRead && !available && (run.hud==null || !run.hud.ordersPanel.activeInHierarchy)) {
                    keyName="read";text="손님이 어떻게 받아 달라고 했는지 확인해요.";
                    hint="왼쪽 위 주문 요청사항을 확인해 주세요.";uiTarget=run.hud!=null?run.hud.ordersPanel.transform as RectTransform:null;
                } else {
                    var action=TutorialDeliveryGuidePlan.NextAction(delivery.data.order,delivery.PerformedActions(delivery.data.order.orderId),available);
                    keyName="action-"+action;
                    text=action==DeliveryAction.Hand?"직접 전달을 선택하세요.":DeliveryJudge.ActionName(action)+"를 선택하세요.";
                    hint="왼쪽 위 주문 요청을 확인하고 전달 방법을 선택하세요.";
                    int index=action==DeliveryAction.Bell?0:action==DeliveryAction.Knock?1:action==DeliveryAction.Door?2:3;
                    uiTarget=view.actionButtons[index].transform as RectTransform;
                }
            } else {
                bool near=delivery.CanStartInteraction;
                keyName=near?"door":"destination";
                text=near?"F를 눌러 배달을 시작하세요.":"표시된 집으로 배달해 주세요.";
                hint=near?"문 가까이에서 F를 누르면 배달 메뉴가 열려요.":"화살표가 가리키는 집의 현관으로 이동하세요.";
                worldTarget=delivery.doorstep.position;
            }
            guidedDelivery=delivery;
            string identity=run.AttemptToken+":"+run.TutorialDeliveryGeneration+":"+keyName;
            if(deliveryGuideKey!=identity){deliveryGuideKey=identity;deliveryGuideChangedAt=Time.time;}
            instruction.text=Time.time-deliveryGuideChangedAt>=6?hint:text;
        }
        void Target(Vector3 point,string text){worldTarget=point;targetText=text;}
        void Target(Button button,string text){if(button!=null){uiTarget=button.transform as RectTransform;targetText=text;}}
        void Refresh(TutorialGuideStep step,Stage1Run run,PackingController pack,KitchenOpening opening,DeliveryOrder order,bool ordersOpen)
        {
            worldTarget=null;uiTarget=null;targetText="";focusArea=FocusArea.Control;promptToHide=null;extraPromptToHide=null;Sprite image=null;string title="",body="";
            switch(step)
            {
                case TutorialGuideStep.ReadOrder:
                    title="우선 주문 요청사항을 확인해볼까?";
                    body="주문대로 요리해서 직접 배달해 보자!\nE키 또는 왼쪽 위 주문 버튼을 눌러 확인하세요.";
                    if (!ordersOpen) Target(run.hud?.orders,"");
                    else if (run.hud.OrderLessonPage == 0) {
                        var change = order?.expected?.burgers?.Count > 0 ? TutorialBurgerConvention.Changes(order.expected.burgers[0]) : "기본 구성";
                        title = change == "기본 구성" ? "흐음… 기본 버거로 만들면 되겠네." : "흐음… 이렇게 바꾸면 되겠네.";
                        body = change + "\n특별한 요청이 없으면 각 속재료를 하나씩 넣어요.\nSpace · 다음";
                    } else if (run.hud.OrderLessonPage == 1) {
                        title="감자튀김이랑 콜라도 하나씩 준비하면 되겠다!";
                        body="햄버거와 함께 사이드와 음료도 준비해요.\nSpace · 다음";
                    } else {
                        title="주문 확인 끝!";body="E키 또는 X 버튼을 눌러 주문창을 닫으세요.";
                        Target(run.hud.ordersClose,"");
                    }
                    break;
                case TutorialGuideStep.Move:
                case TutorialGuideStep.Run:
                    image=step==TutorialGuideStep.Move?moveCard:runCard;
                    title="우선 패티를 구워볼까?";
                    body=step==TutorialGuideStep.Move?"A / D 또는 ← / → 로 화살표를 향해 걸어가세요.":"왼쪽 Shift를 누른 채 이동하면 달릴 수 있어요.";
                    var destination=Object.FindFirstObjectByType<GrillSystem>();
                    if(destination!=null) Target(destination.TutorialTargetPosition,"철판");
                    break;
                case TutorialGuideStep.CookPatty:
                    title="패티를 구워요";image=patty;var grill=Object.FindFirstObjectByType<GrillSystem>();
                    if(grill!=null)
                    {
                        if (grill.TutorialPattyState == PattyState.Burnt && !GameplayLoadingBridge.TutorialBurnExplained) {
                            title = "주인공"; image = null;
                            body = "앗!! 불이 너무 세서 패티가 바로 타버렸잖아ㅠㅠ 불 조절하고 다시 해야겠다\nSpace · 다음";
                            break;
                        }
                        body=!grill.IsTutorialInRange?"그릴로 이동하세요.":grill.TutorialPattyState==PattyState.Cooking?"패티를 굽고 있어요. 다 익을 때까지 기다려요.":
                            grill.TutorialPattyState==PattyState.Cooked?"다 익었어요! F를 눌러 패티를 챙기세요.":grill.TutorialPattyState==PattyState.Burnt?"패티가 탔어요. F로 치운 뒤 다시 구워요.":"F를 눌러 그릴에 패티를 올리세요.";
                        Target(grill.TutorialTargetPosition,body);promptToHide=grill.TutorialPrompt;
                    }break;
                case TutorialGuideStep.StorePatty:
                    title="구운 패티를 보관해요";image=store;var tray=Object.FindFirstObjectByType<PattyTrayStation>();
                    if(tray!=null){body=tray.IsTutorialInRange?"F를 눌러 패티를 트레이에 내려놓으세요.":"패티 트레이로 이동하세요.";Target(tray.TutorialTargetPosition,body);promptToHide=tray.TutorialPrompt;}break;
                case TutorialGuideStep.FryFries:
                    title="감자튀김을 만들어요";image=fries;var fryer=Object.FindFirstObjectByType<FryerSystem>();
                    if(fryer!=null)
                    {
                        body=!fryer.IsTutorialInRange?"튀김기로 이동하세요.":fryer.TutorialCookingState==PattyState.Cooking?"튀기는 중이에요. 다 익을 때까지 기다려요.":
                            fryer.TutorialCookingState==PattyState.Cooked?"다 익었어요! F를 눌러 챙기세요.":fryer.TutorialCookingState==PattyState.Burnt?"F로 탄 감자를 치우고 다시 튀겨요.":"F를 눌러 감자튀김을 튀기세요.";
                        Target(fryer.TutorialTargetPosition,body);promptToHide=fryer.TutorialPrompt;
                    }break;
                case TutorialGuideStep.TakeDrink:
                    title="주문한 음료를 챙겨요";image=drink;var fridge=Object.FindFirstObjectByType<RefrigeratorStation>();
                    if(fridge!=null)
                    {
                        var kind=OrderedDrink(order);int number=(int)kind-(int)FoodItem.ColaCan+1;
                        string name=kind==FoodItem.ZeroColaCan?"제로 콜라 캔":kind==FoodItem.ZeroColaBottle?"제로 콜라 페트":kind==FoodItem.ColaCan?"콜라 캔":"콜라 페트";
                        body=fridge.IsInRange?number+"번 키를 눌러 "+name+"을 챙기세요.":"냉장고로 이동하세요.";
                        Target(fridge.TutorialTargetPosition,body);
                    }break;
                case TutorialGuideStep.AssembleBurger:
                    title="주문에 맞게 햄버거를 만들어요";
                    if(order?.expected?.burgers!=null&&order.expected.burgers.Count>0)
                        title="기본 버거에서 빼고 더해요";
                    if(assemblyController!=null&&assemblyController.HasTutorialPlan)
                    {
                        if(assemblyController.TutorialExitReady) {
                            image=DeliveryArtAssetsInstanceBurger();title="햄버거 준비 완료!";
                            body="뒤로 가기 또는 ESC로 나가세요.";
                            Target(assemblyController.TutorialBackButton,"뒤로 가기를 눌러 주방으로 돌아가세요.");
                        } else if(!ordersOpen) {
                            title="먼저, 주문 요청사항을 확인해요";
                            body="기본 햄버거에는 모든 재료가 하나씩 들어가요.\n주문에 따라 재료를 빼거나 더해요.\n왼쪽 위 요청사항을 클릭하거나 E키로 펼쳐 주세요.";
                            Target(run.hud?.orders,"요청사항을 펼친 채 노란 하이라이트를 따라 만들어요.");
                        } else {
                            var next=assemblyController.NextTutorialIngredientIndex==9&&assemblyController.LayerCount==0?BurgerIngredient.BottomBun:(BurgerIngredient)assemblyController.NextTutorialIngredientIndex;
                            image=assemblyController.TutorialRecipeReady?DeliveryArtAssetsInstanceBurger():assemblyController.IngredientArtwork(next);
                            title=assemblyController.TutorialRecipeReady?"햄버거 완성!":TutorialBurgerPlan.IngredientObjectName(next)+" 올리기";
                            body=assemblyController.TutorialRecipeReady?"햄버거 완성하기 버튼을 눌러 주세요.":"요청사항과 노란 테두리를 확인해요.\nF · 올리기    Backspace · 되돌리기";
                            if(assemblyController.TutorialRecipeReady)Target(assemblyController.TutorialFinishButton,"햄버거 완성하기 버튼을 눌러 주세요.");
                            else Target(assemblyController.TutorialTargetPosition,TutorialBurgerPlan.IngredientObjectName(assemblyController.NextTutorialIngredientIndex==9&&assemblyController.LayerCount==0?BurgerIngredient.BottomBun:(BurgerIngredient)assemblyController.NextTutorialIngredientIndex)+" 올리세요.");
                        }
                    }
                    else
                    {
                        image=assembly;var station=Object.FindFirstObjectByType<BurgerCookingStation>();
                        if(station!=null){body=station.IsTutorialInRange?"기본 햄버거에는 모든 재료가 하나씩 들어가요.\n주문대로 빼고 더해요.\nF · 조립 시작":"햄버거 조립대로 이동하세요.";Target(station.TutorialTargetPosition,body);promptToHide=station.TutorialPrompt;}
                    }break;
                case TutorialGuideStep.DepositFoods:
                    title="음식을 포장대로 옮겨요";image=deposit;
                    if(pack!=null){body=pack.IsTutorialInRange?"F를 눌러 완성한 음식 3개를 포장대로 옮기세요.":"포장대로 이동하세요.";Target(pack.TutorialTargetPosition,body);promptToHide=pack.TutorialDepositPrompt;extraPromptToHide=pack.TutorialOpenPrompt;}break;
                case TutorialGuideStep.PackBag:
                    title="한 봉투에 포장해요";image=packing;
                    if(pack!=null){body=pack.IsOpen?"음식 3개를 선택하고 포장 버튼을 누르세요.":pack.IsTutorialInRange?"C를 눌러 포장 창을 여세요.":"포장대로 이동하세요.";if(pack.IsOpen)image=null;else Target(pack.TutorialTargetPosition,body);promptToHide=pack.TutorialDepositPrompt;extraPromptToHide=pack.TutorialOpenPrompt;}break;
                case TutorialGuideStep.Deliver:
                    title="이제 배달해 볼까요?";
                    var delivery=Object.FindFirstObjectByType<TutorialDeliveryController>();
                    if(delivery==null&&pack!=null&&pack.IsOpen){title="포장 창을 닫아요";body="포장을 마쳤어요. 먼저 포장 창의 X를 눌러 닫으세요. C 또는 ESC도 사용할 수 있어요.";Target(GameObject.Find("ClosePacking")?.GetComponent<Button>(),"포장 창을 닫아 주세요.");}
                    else if(delivery==null){body="포장 창을 닫았어요. 아래 배달 시작 버튼을 눌러 출발하세요.";Target(run.hud?.travel,"배달 시작을 눌러 주세요.");}
                    else{body="현관에서 F를 누르면 주문 요청사항이 펼쳐져요.";if(order!=null)body+="\n"+order.requestText;if(delivery.doorstep!=null)Target(delivery.doorstep.position,"배달할 현관으로 이동하세요.");}break;
                default:title="잘했어요!";body="고객 반응을 확인한 뒤 스테이지를 선택해 보세요.";break;
            }
            progress.text=title;instruction.text=body;
            card.gameObject.SetActive(image!=null);if(image!=null)card.sprite=image;
            bool duplicateCaption=image!=null&&!string.IsNullOrEmpty(targetText)&&body==targetText;
            progress.gameObject.SetActive(true);
            instruction.gameObject.SetActive(!duplicateCaption);
            progress.rectTransform.sizeDelta=new Vector2(484,progress.rectTransform.sizeDelta.y);
            card.rectTransform.sizeDelta=new Vector2(484,190);instruction.fontSize=22;
            card.rectTransform.anchoredPosition=new Vector2(0,-45);
            var rect=(RectTransform)panel.transform;rect.sizeDelta=new Vector2(520,image!=null?(duplicateCaption?244:340):188);
            instruction.rectTransform.anchoredPosition=new Vector2(0,image!=null?-236:-52);
            instruction.rectTransform.sizeDelta=new Vector2(484,image!=null?94:124);
            if(step==TutorialGuideStep.PackBag && pack!=null && pack.IsOpen) {
                rect.sizeDelta=new Vector2(520,160);instruction.rectTransform.sizeDelta=new Vector2(484,94);
            }
            if(assemblyController!=null && step==TutorialGuideStep.AssembleBurger) {
                rect.sizeDelta=new Vector2(450,image!=null?235:205);
                progress.rectTransform.sizeDelta=new Vector2(426,progress.rectTransform.sizeDelta.y);
                card.rectTransform.anchoredPosition=new Vector2(0,assemblyController.TutorialRecipeReady?-72:-102);card.rectTransform.sizeDelta=new Vector2(100,80);
                instruction.rectTransform.anchoredPosition=new Vector2(0,image!=null?-163:-52);instruction.rectTransform.sizeDelta=new Vector2(426,image!=null?64:145);instruction.fontSize=20;
            }
        }
        static Sprite DeliveryArtAssetsInstanceBurger(){var assets=Resources.Load<DeliveryArtAssets>("DeliveryUiArtwork");return assets!=null?assets.Food("burger"):null;}
        void LateUpdate()
        {
            if(!panel.activeSelf){HideTarget();return;}
            var canvas=(RectTransform)transform;var ownCanvas=GetComponent<Canvas>();
            var canvasCamera=ownCanvas.renderMode==RenderMode.ScreenSpaceOverlay?null:ownCanvas.worldCamera;
            Camera camera=Camera.main;
            if(assemblyController!=null)
            {
                var overlay=assemblyController.GetComponentInParent<BurgerAssemblyOverlay>();
                if(overlay!=null)camera=overlay.GetComponentInChildren<Camera>();
            }
            if(camera==null||!camera.isActiveAndEnabled)
                foreach(var candidate in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))if(candidate.isActiveAndEnabled&&candidate.targetTexture==null){camera=candidate;break;}
            Vector2 point=Vector2.zero;bool hasTarget=false;Rect focus=new Rect();
            if(uiTarget!=null)
            {
                var targetCanvas=uiTarget.GetComponentInParent<Canvas>(true);
                if(DeliveryUiLayout.Visible(uiTarget) && targetCanvas!=null) {
                    focus=FocusBounds(canvas);point=focus.center;hasTarget=true;
                }
            }
            else if(worldTarget.HasValue&&camera!=null)
                hasTarget=RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas,camera.WorldToScreenPoint(worldTarget.Value),canvasCamera,out point);
            if(uiTarget==null)focus=new Rect(point,Vector2.zero);
            if(deliveryGuide)DeliveryUiLayout.PositionDeliveryGuide();
            var obstacles=DeliveryUiLayout.HudObstacles(canvas,null,deliveryGuide);
            var packingView=Object.FindFirstObjectByType<PackingView>();
            float packingHeaderTop=float.NegativeInfinity;
            if(packingView!=null) {
                DeliveryUiLayout.Reserve(obstacles,packingView.InventoryRect,canvas);
                foreach(var text in packingView.GetComponentsInChildren<Text>()) {
                    if((text.name!="PackingMessage" && text.name!="PackingCounts") || string.IsNullOrEmpty(text.text) || !DeliveryUiLayout.Visible(text.rectTransform))continue;
                    var size=new Vector2(Mathf.Min(text.rectTransform.rect.width,text.preferredWidth),Mathf.Min(text.rectTransform.rect.height,text.preferredHeight));
                    var bounds=DeliveryUiLayout.Bounds(text.rectTransform,new Rect(text.rectTransform.rect.center-size*.5f,size),canvas);
                    if(text.name=="PackingCounts")packingHeaderTop=bounds.yMax;
                    bounds.min-=Vector2.one*10;bounds.max+=Vector2.one*10;obstacles.Add(bounds);
                }
            }
            var arrow=targetArrow.rectTransform;
            arrow.anchorMin=arrow.anchorMax=arrow.pivot=Vector2.one*.5f;
            float bob=Mathf.Sin(Time.unscaledTime*4)*5;
            bool destination=deliveryGuide && worldTarget.HasValue && guidedDelivery!=null;
            if(destination)arrow.sizeDelta=new Vector2(88,88);
            Vector2 arrowSize=new Vector2(arrow.rect.height,arrow.rect.width);
            if(destination && camera!=null) {
                var door=guidedDelivery.doorstep.position;
                // 가시성은 실제 현관 영역만 사용한다. UI 여백/미니맵 회피와 독립이며 가장자리의 일부 문도 포함한다.
                var a=camera.WorldToViewportPoint(door+new Vector3(-.3f,-.55f));
                var b=camera.WorldToViewportPoint(door+new Vector3(.3f,.55f));
                float margin=doorVisible?2f/Mathf.Max(1,camera.pixelWidth):0;
                doorVisible=a.z>0 && b.x>=-margin && a.x<=1+margin && b.y>=0 && a.y<=1;
                if(doorVisible) {
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas,camera.WorldToScreenPoint(door+guidedDelivery.destinationGuideRoofOffset),canvasCamera,out var roof);
                    point=DeliveryUiLayout.Place(canvas.rect,arrowSize+new Vector2(0,10),roof+Vector2.up*(arrowSize.y*.5f+14),obstacles,true);
                    arrow.localEulerAngles=new Vector3(0,0,-90);
                } else {
                    Vector2 direction=point-canvas.rect.center;
                    if(a.z<0)direction=-direction;
                    var half=canvas.rect.size*.5f-arrowSize*.5f-Vector2.one*20;
                    float t=Mathf.Min(half.x/Mathf.Max(.001f,Mathf.Abs(direction.x)),half.y/Mathf.Max(.001f,Mathf.Abs(direction.y)));
                    var edgePoint=canvas.rect.center+direction*t;
                    var actual=point;
                    point=DeliveryUiLayout.Place(canvas.rect,arrow.rect.size+Vector2.one*12,edgePoint,obstacles,Mathf.Abs(direction.x)>Mathf.Abs(direction.y));
                    direction=actual-point;arrow.localEulerAngles=new Vector3(0,0,Mathf.Atan2(direction.y,direction.x)*Mathf.Rad2Deg);
                }
                arrow.anchoredPosition=point+Vector2.up*bob;
                obstacles.Add(new Rect(point-arrowSize*.5f-Vector2.one*14,arrowSize+Vector2.one*28));
            }
            var cardRect=(RectTransform)panel.transform;
            if(!deliveryGuide) {
                cardRect.anchorMin=cardRect.anchorMax=cardRect.pivot=Vector2.one*.5f;
                // 안내는 화면 상단을 우선 사용하고 실제 버튼/주문/포장 영역을 피해 배치한다.
                foreach(var button in Object.FindObjectsByType<Button>(FindObjectsSortMode.None))
                    if(!button.transform.IsChildOf(transform) && (packingView==null || !button.transform.IsChildOf(packingView.transform)))
                        DeliveryUiLayout.Reserve(obstacles,button.transform as RectTransform,canvas,12);
                var preferred=new Vector2(canvas.rect.center.x,canvas.rect.yMax-cardRect.rect.height*.5f-20);
                var topArea=canvas.rect;topArea.yMin=Mathf.Max(Mathf.Max(topArea.yMin,canvas.rect.center.y),packingHeaderTop+12);
                var topRow=topArea;topRow.yMin=Mathf.Max(topArea.yMin,topArea.yMax-cardRect.rect.height-36);
                var upper=DeliveryUiLayout.Place(topRow,cardRect.rect.size,preferred,obstacles);
                var upperBounds=new Rect(upper-cardRect.rect.size*.5f,cardRect.rect.size);
                bool blocked=false;foreach(var obstacle in obstacles)if(Overlap(upperBounds,obstacle)>0){blocked=true;break;}
                cardRect.anchoredPosition=blocked?DeliveryUiLayout.Place(topArea,cardRect.rect.size,preferred,obstacles):upper;
            }
            if(!hasTarget){HideTarget();return;}
            targetArrow.gameObject.SetActive(true);targetLabelPanel.gameObject.SetActive(!deliveryGuide && uiTarget==null && !string.IsNullOrEmpty(targetText));targetLabel.text=targetText;
            targetArrow.color=Color.white;
            targetLabelPanel.sizeDelta=new Vector2(Mathf.Clamp(targetLabel.preferredWidth+64,180,420),Mathf.Max(64,targetLabel.preferredHeight+32));
            targetLabel.rectTransform.anchorMin=Vector2.zero;targetLabel.rectTransform.anchorMax=Vector2.one;
            targetLabel.rectTransform.offsetMin=new Vector2(32,16);targetLabel.rectTransform.offsetMax=new Vector2(-32,-16);
            bool offscreen=worldTarget.HasValue && uiTarget==null && camera!=null && !canvas.rect.Contains(point);
            if(destination && !doorVisible)offscreen=true;
            if(offscreen) {
                float direction=camera.WorldToViewportPoint(worldTarget.Value).x<.5f?-1:1;
                arrow.sizeDelta=new Vector2(76,76*targetArrow.sprite.rect.height/targetArrow.sprite.rect.width);
                arrow.anchoredPosition=new Vector2(direction*(canvas.rect.width*.5f-54),canvas.rect.center.y);
                arrow.localEulerAngles=new Vector3(0,0,direction<0?180:0);
                targetArrow.color=new Color(1,1,1,.3f+.7f*(.5f+.5f*Mathf.Sin(Time.unscaledTime*5)));
                targetLabelPanel.gameObject.SetActive(false);finishOutline.gameObject.SetActive(false);return;
            }
            if(!destination) {
                PositionTargetMarker(canvas,focus,cardRect);
            }
            bool finish=uiTarget!=null && (deliveryGuide || (assemblyController!=null&&assemblyController.TutorialRecipeReady));
            finishOutline.gameObject.SetActive(finish);
            if(finish)
            {
                finishOutline.anchorMin=finishOutline.anchorMax=finishOutline.pivot=Vector2.one*.5f;
                finishOutline.anchoredPosition=focus.center;finishOutline.sizeDelta=focus.size+Vector2.one*12;
            }
        }
        Rect FocusBounds(RectTransform root)
        {
            if(focusArea==FocusArea.Ingredients)return guidedDelivery.view.contents.IngredientsGuideBounds(root);
            var image=uiTarget.GetComponent<Image>();
            var bounds=image!=null?DeliveryUiLayout.ImageBounds(image,root):DeliveryUiLayout.Bounds(uiTarget,root);
            if(focusArea==FocusArea.ReceiptButton) {
                var badge=guidedDelivery.view.receiptOrderBadge;
                if(badge!=null && DeliveryUiLayout.Visible(badge.rectTransform)) {
                    var extra=DeliveryUiLayout.Bounds(badge.rectTransform,root);
                    bounds=Rect.MinMaxRect(Mathf.Min(bounds.xMin,extra.xMin),Mathf.Min(bounds.yMin,extra.yMin),Mathf.Max(bounds.xMax,extra.xMax),Mathf.Max(bounds.yMax,extra.yMax));
                }
            }
            return bounds;
        }
        static Vector2 Outside(MarkerSide side) => side==MarkerSide.Above?Vector2.up:side==MarkerSide.Below?Vector2.down:side==MarkerSide.Left?Vector2.left:Vector2.right;
        static float Overlap(Rect a,Rect b) => Mathf.Max(0,Mathf.Min(a.xMax,b.xMax)-Mathf.Max(a.xMin,b.xMin))*Mathf.Max(0,Mathf.Min(a.yMax,b.yMax)-Mathf.Max(a.yMin,b.yMin));
        void PositionTargetMarker(RectTransform root,Rect focus,RectTransform cardRect)
        {
            bool ingredient=assemblyController!=null && uiTarget==null;
            var preferred=ingredient?MarkerSide.Above:focusArea==FocusArea.ReceiptButton?MarkerSide.Below:
                focusArea==FocusArea.Ingredients?(focus.center.x>0?MarkerSide.Left:MarkerSide.Right):
                focus.center.y>root.rect.yMax-200?MarkerSide.Below:MarkerSide.Above;
            float length=ingredient?72:deliveryGuide && guidedDelivery.NeedsReceiptCloseGuide?40:56;
            var arrow=targetArrow.rectTransform;
            var sprite=targetArrow.sprite;
            arrow.sizeDelta=new Vector2(length,length*sprite.rect.height/sprite.rect.width);
            var obstacles=DeliveryUiLayout.HudObstacles(root);
            if(assemblyController!=null) {
                DeliveryUiLayout.Reserve(obstacles,assemblyController.DraftControls,root,8);
                DeliveryUiLayout.Reserve(obstacles,assemblyController.TutorialFinishButton.transform as RectTransform,root,8);
                DeliveryUiLayout.Reserve(obstacles,GameObject.Find("Go_To_Back_UI")?.transform as RectTransform,root,8);
            }
            // 정보 구역을 포함하는 부모 창은 제외하되 실제 대상 외곽과 다른 버튼은 계속 피한다.
            obstacles.RemoveAll(r=>r.Contains(focus.center));
            DeliveryUiLayout.Reserve(obstacles,cardRect,root,10);
            var targetObstacle=focus;targetObstacle.min-=Vector2.one*6;targetObstacle.max+=Vector2.one*6;obstacles.Add(targetObstacle);
            var sides=new[]{preferred,MarkerSide.Above,MarkerSide.Below,MarkerSide.Left,MarkerSide.Right};
            Vector2 best=focus.center;MarkerSide selected=preferred;float bestScore=float.PositiveInfinity;
            foreach(var side in sides) {
                // 재료는 높이/회피 결과로 방향을 뒤집지 않는다. 영수증 버튼도 항상 바로 아래에서 가리킨다.
                if((ingredient || focusArea==FocusArea.ReceiptButton) && side!=preferred)continue;
                var outward=Outside(side);bool vertical=outward.y!=0;
                var size=vertical?new Vector2(arrow.rect.height,arrow.rect.width):arrow.rect.size;
                var edge=focus.center+Vector2.Scale(outward,focus.size*.5f);
                var position=edge+Vector2.Scale(outward,size*.5f+Vector2.one*10);
                var envelope=new Rect(position-size*.5f-Vector2.one*4,size+Vector2.one*8);
                float overlap=0;foreach(var obstacle in obstacles)overlap+=Overlap(envelope,obstacle);
                float outside=envelope.width*envelope.height-Overlap(envelope,root.rect);
                float score=outside*100000+overlap*10000+(side==preferred?0:100);
                if(score<bestScore){bestScore=score;best=position;selected=side;}
            }
            var normal=Outside(selected);
            // 원본 Sprite는 오른쪽 방향이다. 대상 방향으로만 회전하며 실제 대상 좌표는 여백 보정으로 바꾸지 않는다.
            arrow.localEulerAngles=new Vector3(0,0,Mathf.Atan2(-normal.y,-normal.x)*Mathf.Rad2Deg);
            arrow.anchoredPosition=best+normal*((Mathf.Sin(Time.unscaledTime*4)+1)*2);
            if(deliveryGuide)return;
            var arrowBounds=DeliveryUiLayout.Bounds(arrow,root);obstacles.Add(arrowBounds);
            foreach(var button in Object.FindObjectsByType<Button>(FindObjectsSortMode.None))
                if(!button.transform.IsChildOf(transform) && button.transform!=uiTarget)DeliveryUiLayout.Reserve(obstacles,button.transform as RectTransform,root,8);
            var labelArea=root.rect;labelArea.yMin=Mathf.Max(labelArea.yMin,root.rect.center.y);
            if(ingredient)labelArea.yMin=Mathf.Max(labelArea.yMin,arrowBounds.yMax+8);
            float labelY=selected==MarkerSide.Below?arrowBounds.yMin-10-targetLabelPanel.rect.height*.5f:arrowBounds.yMax+10+targetLabelPanel.rect.height*.5f;
            targetLabelPanel.anchorMin=targetLabelPanel.anchorMax=targetLabelPanel.pivot=Vector2.one*.5f;
            targetLabelPanel.anchoredPosition=DeliveryUiLayout.Place(labelArea,targetLabelPanel.rect.size,new Vector2(best.x,labelY),obstacles);
        }
        void HideDuplicatePrompt()
        {
            if(hiddenPrompt==promptToHide&&hiddenExtra==extraPromptToHide)return;
            RestorePrompt();hiddenPrompt=promptToHide;hiddenExtra=extraPromptToHide;
            if(hiddenPrompt!=null){previousPromptOff=hiddenPrompt.forceRenderingOff;hiddenPrompt.forceRenderingOff=true;}
            if(hiddenExtra!=null){previousExtraOff=hiddenExtra.forceRenderingOff;hiddenExtra.forceRenderingOff=true;}
        }
        void RestorePrompt(){if(hiddenPrompt!=null)hiddenPrompt.forceRenderingOff=previousPromptOff;if(hiddenExtra!=null)hiddenExtra.forceRenderingOff=previousExtraOff;hiddenPrompt=null;hiddenExtra=null;}
        void HideTarget(){targetArrow.gameObject.SetActive(false);targetLabelPanel.gameObject.SetActive(false);finishOutline.gameObject.SetActive(false);}
        void OnDestroy(){if(keyTint!=null)Destroy(keyTint);RestorePrompt();foreach(var sprite in owned)if(sprite!=null)Destroy(sprite);if(instance==this){instance=null;DeliveryUiLayout.GuideCard=null;}}
    }
}

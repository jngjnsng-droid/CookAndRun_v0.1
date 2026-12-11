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
        RectTransform instructionPanel;
        TutorialPortraitDialogue dialoguePanel;
        Text nextHint, shortcutHint;
        readonly HashSet<string> readLines = new HashSet<string>();
        const string BurnDialogue = "앗... 불조절 좀 해야겠다. 패티가 타버렸네...";
        const string FirstFriesDialogue = "패티는 됐고… 이제 감자튀김을 만들어보자!";
        const string DrinkDialogue = "감자튀김을 기다리는 동안 음료수를 챙겨볼까?";
        const string FriesBurnDialogue = "앗… 너무 오래 튀겨버렸네… 다음에는 그냥 앞에서 기다리거나 좀 더 빠르게 음료수를 가져와야겠다!";
        const string AssemblyDialogue = "이제 햄버거를 만들어볼까?";
        string currentLine;
        bool dialogueSpaceReleased;
        bool focusOrderRow;
        const float ArrowTravel = 20f;
        const float StandardArrowLength = 61f;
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
        bool sawOrder;
        bool arrowFromAbove;
        Vector3? worldTarget;
        RectTransform uiTarget;
        string targetText, shortcutText;
        BurgerAssemblyController assemblyController;
        bool deliveryGuide, showingCookingLesson;
        CanvasGroup cardVisibility;
        string deliveryGuideKey;
        float deliveryGuideChangedAt, selectedBagSeenFor;
        string observedBag;
        TutorialDeliveryController guidedDelivery;
        bool doorVisible;
        enum DeliveryLesson { Opening, OpenRequests, ReadDestination, DestinationDialogue, Travel }
        DeliveryLesson deliveryLesson;
        System.Action finishDeliveryDialogue;
        enum FocusArea { Control, ReceiptButton, Ingredients, PackingNote }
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
            instructionPanel = CreatePanel("InstructionPanel");
            progress.transform.SetParent(instructionPanel, false);
            card.transform.SetParent(instructionPanel, false);
            instruction.transform.SetParent(instructionPanel, false);
            DeliveryReadableStyle.TextStyle(progress,32,true);
            DeliveryReadableStyle.TextStyle(instruction,28);
            instruction.lineSpacing = 1.16f;
            nextHint = Instantiate(instruction, instructionPanel);
            nextHint.name = "NextHint";
            nextHint.text = "스페이스바 · 다음으로";
            nextHint.fontSize = 20;
            nextHint.fontStyle = FontStyle.Bold;
            nextHint.verticalOverflow = VerticalWrapMode.Overflow;
            nextHint.alignment = TextAnchor.MiddleRight;
            nextHint.gameObject.SetActive(false);
            shortcutHint = Instantiate(instruction, transform);
            shortcutHint.name = "TutorialButtonShortcut";
            shortcutHint.fontSize = 24;
            shortcutHint.fontStyle = FontStyle.Bold;
            shortcutHint.alignment = TextAnchor.MiddleCenter;
            shortcutHint.color = Color.white;
            var shortcutOutline = shortcutHint.gameObject.AddComponent<Outline>();
            shortcutOutline.effectColor = Color.black;
            shortcutOutline.effectDistance = new Vector2(2, -2);
            shortcutHint.gameObject.SetActive(false);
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
            dialoguePanel = TutorialPortraitDialogue.Create(transform, "KitchenDialogueCard", FinishDialogue);
            Stage1HUD.ChefDialogue = dialoguePanel.gameObject;
            panel.SetActive(false);HideTarget();
        }

        void FinishDialogue()
        {
            if (currentLine == null || !dialoguePanel.isActiveAndEnabled || GameplayLoadingBridge.IsSystemMenuOpen) return;
            if (deliveryGuide)
            {
                var finish = finishDeliveryDialogue;
                if (finish == null) return;
                HideDialogue();
                finish();
                return;
            }
            if (currentLine == BurnDialogue && !GameplayLoadingBridge.ConfirmTutorialBurn()) return;
            readLines.Add(currentLine);
            currentLine = null;
            dialoguePanel.gameObject.SetActive(false);
            changedAt = Time.unscaledTime;
        }

        void UpdateBurnDialogue()
        {
            var grill = Object.FindFirstObjectByType<GrillSystem>();
            if (!GameplayLoadingBridge.CanGuideTutorial || GameplayLoadingBridge.IsSystemMenuOpen ||
                GameplayLoadingBridge.TutorialBurnExplained || grill == null || grill.TutorialPattyState != PattyState.Burnt)
            {
                HideDialogue();
                return;
            }
            if (currentLine != BurnDialogue)
            {
                currentLine = BurnDialogue;
                dialogueSpaceReleased = false;
                dialoguePanel.Show(BurnDialogue, art.surprised);
            }
            bool pressed = Keyboard.current?.spaceKey.isPressed == true;
            if (dialogueSpaceReleased && pressed) FinishDialogue();
            dialogueSpaceReleased = !pressed;
        }

        void HideDialogue()
        {
            currentLine = null;
            finishDeliveryDialogue = null;
            dialoguePanel.gameObject.SetActive(false);
        }

        RectTransform CreatePanel(string name)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(panel.transform, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, 1);
            DeliveryReadableStyle.FramePanel(rect.gameObject);
            return rect;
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
            if(showingCookingLesson){UpdateBurnDialogue();panel.SetActive(false);return;}
            var run=Stage1Run.Instance;var pack=Object.FindFirstObjectByType<PackingController>();
            bool ownedPacking=pack!=null&&pack.IsOpen;
            string scene=SceneManager.GetActiveScene().name;
            var delivery=Object.FindFirstObjectByType<TutorialDeliveryController>();
            bool wasDeliveryGuide = deliveryGuide;
            deliveryGuide=GameplayLoadingBridge.IsTutorialMode && run!=null && delivery!=null && scene==run.DeliveryScene;
            if (wasDeliveryGuide && !deliveryGuide)
            {
                guidedDelivery = null;
            }
            if(deliveryGuide) {
                trackedPlayer=null;assemblyController=null;
                UpdateDeliveryGuide(delivery,run);return;
            }
            // 주방 단계 관측이 남아 있어도 배달 맵에서는 냉장고/조리대 안내를 표시하지 않는다.
            bool show=GameplayLoadingBridge.IsTutorialMode&&run!=null&&!GameplayLoadingBridge.IsSceneSwitching&&!GameplayLoadingBridge.IsTransitionActive&&
                !GameplayLoadingBridge.IsSystemMenuOpen&&(GameplayLoadingBridge.CanGuideTutorial||ownedPacking)&&
                (scene=="Kitchen"||scene=="Making_Burger");
            if(!show){panel.SetActive(false);HideDialogue();trackedPlayer=null;HideTarget();return;}
            if(runToken!=run.AttemptToken){readLines.Clear();HideDialogue();runToken=run.AttemptToken;walked=ran=0;sawOrder=false;displayed=(TutorialGuideStep)(-1);moveKeySeen=runKeySeen=false;moveKeyHeldFor=runKeyHeldFor=0;}
            assemblyController=Object.FindFirstObjectByType<BurgerAssemblyController>();
            var state=GameplayLoadingBridge.GuideStep;
            var lessonGrill=Object.FindFirstObjectByType<GrillSystem>();var lessonFryer=Object.FindFirstObjectByType<FryerSystem>();
            bool pattyLesson= state==TutorialGuideStep.CookPatty && !GameplayLoadingBridge.TutorialPattyLessonRead && lessonGrill!=null &&
                (lessonGrill.TutorialPattyState==PattyState.Burnt ||
                 GameplayLoadingBridge.TutorialBurnExplained && lessonGrill.TutorialPattyState==PattyState.Cooking);
            var fryState = lessonFryer == null ? PattyState.Empty : lessonFryer.TutorialCookingState;
            bool friesLesson=state==TutorialGuideStep.RetryFries && !GameplayLoadingBridge.TutorialFriesLessonRead && fryState==PattyState.Cooking;
            if((pattyLesson || friesLesson) && !ownedPacking && GameplayLoadingBridge.CanGuideTutorial) {
                showingCookingLesson=true;UpdateBurnDialogue();panel.SetActive(false);HideTarget();
                uiTarget = null;
                arrowFromAbove = true;
                Target(friesLesson ? lessonFryer.TutorialTargetPosition : lessonGrill.TutorialTargetPosition, "");
                StartCoroutine(ShowCookingLesson(friesLesson,friesLesson?lessonFryer.CookSeconds:lessonGrill.CookSeconds,friesLesson?lessonFryer.BurnAfterSeconds:lessonGrill.BurnAfterSeconds));return;
            }
            var visibleStep=assemblyController!=null?TutorialGuideStep.AssembleBurger:state;
            if (displayed != visibleStep)
            {
                displayed=visibleStep;changedAt=Time.unscaledTime;moveKeySeen=runKeySeen=false;moveKeyHeldFor=runKeyHeldFor=0;
                if (visibleStep == TutorialGuideStep.CookPatty)
                {
                    readLines.Remove(FirstFriesDialogue);
                    readLines.Remove(DrinkDialogue);
                    readLines.Remove(FriesBurnDialogue);
                    readLines.Remove(AssemblyDialogue);
                }
            }
            var opening=Object.FindFirstObjectByType<KitchenOpening>();
            bool ordersOpen=run.hud!=null&&run.hud.ordersPanel.activeSelf;
            sawOrder|=ordersOpen||(opening!=null&&opening.IsOrderChecked);
            var order=run.Batch!=null&&run.Batch.OrderIds.Length>0?run.Batch.Delivery.ReadOrder(run.Batch.OrderIds[0]):null;
            Refresh(visibleStep,run,pack,order,ordersOpen);

            if (currentLine != null)
            {
                bool pressed = Keyboard.current?.spaceKey.isPressed == true;
                if (dialogueSpaceReleased && pressed) FinishDialogue();
                dialogueSpaceReleased = !pressed;
                return;
            }

            var keyboard=Keyboard.current;
            bool a=keyboard!=null&&keyboard.aKey.isPressed,d=keyboard!=null&&keyboard.dKey.isPressed;
            bool arrowLeft=keyboard!=null&&keyboard.leftArrowKey.isPressed,arrowRight=keyboard!=null&&keyboard.rightArrowKey.isPressed;
            bool left=a||arrowLeft,right=d||arrowRight;
            bool shift=keyboard!=null&&keyboard.leftShiftKey.isPressed;
            UpdatePressedKeys(visibleStep,arrowLeft,arrowRight,a,d,shift);
            if(visibleStep==TutorialGuideStep.Move){if(left||right)moveKeySeen=true;if(moveKeySeen)moveKeyHeldFor+=Time.unscaledDeltaTime;}
            if(visibleStep==TutorialGuideStep.Run){if((left||right)&&shift)runKeySeen=true;if(runKeySeen)runKeyHeldFor+=Time.unscaledDeltaTime;}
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
            bool holdCard = visibleStep != TutorialGuideStep.FryFries && visibleStep != TutorialGuideStep.TakeDrink &&
                visibleStep != TutorialGuideStep.ReturnToFryer && visibleStep != TutorialGuideStep.RetryFries;
            GameplayLoadingBridge.ObserveTutorialGuide(new TutorialGuideObservation{
                atGrill=atGrill,orderChecked=sawOrder&&!ordersOpen&&run.hud?.FirstOrderTemporarilyFolded!=true,walkedDistance=walked,ranDistance=ran,ownedPackingOverlay=ownedPacking,
                holdCurrentCard=(holdCard && Time.unscaledTime-changedAt<1.2f) ||
                    (visibleStep==TutorialGuideStep.Move && !atGrill && (!moveKeySeen||moveKeyHeldFor<1f)) ||
                    (visibleStep==TutorialGuideStep.Run && !atGrill && (!runKeySeen||runKeyHeldFor<1f)),
                cookedPatties=inventory==null?0:inventory.CookedPattyCount,trayPatties=PattyTrayStock.Instance.Count,
                friesStarted=fryState==PattyState.Cooking || fryState==PattyState.Cooked,
                friesBurnt=fryState==PattyState.Burnt,atFryer=lessonFryer!=null && lessonFryer.IsTutorialInRange,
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
        static FoodItem OrderedDrink(DeliveryOrder order)
        {
            if(order?.expected?.foods!=null)foreach(var food in order.expected.foods)
                switch(food.id){case "cola":return FoodItem.ColaCan;case "cola-bottle":return FoodItem.ColaBottle;case "zero-cola":return FoodItem.ZeroColaCan;case "zero-cola-bottle":return FoodItem.ZeroColaBottle;}
            return FoodItem.ZeroColaCan;
        }
        void UpdateDeliveryGuide(TutorialDeliveryController delivery, Stage1Run run)
        {
            if (guidedDelivery != delivery)
            {
                guidedDelivery = delivery;
                deliveryLesson = DeliveryLesson.Opening;
                doorVisible = false;
                deliveryGuideKey = observedBag = null;
                HideDialogue();
            }
            bool visible = !GameplayLoadingBridge.IsSceneSwitching && !GameplayLoadingBridge.IsTransitionActive &&
                !GameplayLoadingBridge.IsSystemMenuOpen && GameplayLoadingBridge.CanGuideTutorial;
            if (visible && delivery.IsShowingDoorstepCompletion)
            {
                panel.SetActive(false);
                ShowDeliveryDialogue("맛있게 드세요!!", art.confident);
                return;
            }
            if (!visible || !delivery.CanShowGuide || delivery.InteractionStage == 6)
            {
                panel.SetActive(false);
                HideDialogue();
                HideTarget();
                return;
            }

            if (delivery.InteractionStage != 0)
            {
                deliveryLesson = DeliveryLesson.Travel;
            }
            else
            {
                bool ordersOpen = run.hud != null && run.hud.ordersPanel.activeInHierarchy;
                if (deliveryLesson == DeliveryLesson.OpenRequests && ordersOpen) deliveryLesson = DeliveryLesson.ReadDestination;
                if (deliveryLesson == DeliveryLesson.ReadDestination && !ordersOpen) deliveryLesson = DeliveryLesson.DestinationDialogue;
                if (deliveryLesson == DeliveryLesson.Opening || deliveryLesson == DeliveryLesson.DestinationDialogue)
                {
                    panel.SetActive(false);
                    focusOrderRow = false;
                    if (deliveryLesson == DeliveryLesson.Opening)
                        ShowDeliveryDialogue("어디로 가야 했더라?", art.studying, () => deliveryLesson = DeliveryLesson.OpenRequests);
                    else
                        ShowDeliveryDialogue("튜토리얼 주택이구나?", art.realization, () => deliveryLesson = DeliveryLesson.Travel);
                    return;
                }
            }

            delivery.GuidedTravelReady = deliveryLesson == DeliveryLesson.Travel;
            if (delivery.GuidedDoorDialoguePending)
            {
                panel.SetActive(false);
                focusOrderRow = false;
                ShowDeliveryDialogue("벨 금지… 문 앞에 놓기… 오케이!", art.confident, delivery.ConfirmGuidedDoorDialogue);
                return;
            }
            panel.SetActive(true);
            RefreshDelivery(delivery, run);
            HideDialogue();
        }

        void ShowDeliveryDialogue(string line, Texture2D expression, System.Action finish = null)
        {
            if (currentLine != line)
            {
                currentLine = line;
                finishDeliveryDialogue = finish;
                dialogueSpaceReleased = false;
                dialoguePanel.Show(line, expression, finish != null);
            }
            if (finish == null) return;
            bool pressed = Keyboard.current?.spaceKey.isPressed == true;
            if (dialogueSpaceReleased && pressed) FinishDialogue();
            dialogueSpaceReleased = !pressed;
        }

        void RefreshDelivery(TutorialDeliveryController delivery,Stage1Run run)
        {
            arrowFromAbove = false;
            var view=delivery.view;
            worldTarget=null;uiTarget=null;targetText="";shortcutText=null;focusArea=FocusArea.Control;
            card.gameObject.SetActive(false);
            card.material=null;
            progress.gameObject.SetActive(true);instruction.gameObject.SetActive(true);
            progress.text="배달 안내";
            focusOrderRow = false;
            string text,hint,keyName;
            if (delivery.InteractionStage == 0 && deliveryLesson == DeliveryLesson.OpenRequests)
            {
                keyName = "orders";
                text = hint = "왼쪽 위 주문 요청사항을 클릭하거나\nR 키를 눌러 확인하세요.";
                Target(run.hud?.orders, "");
            }
            else if (delivery.InteractionStage == 0 && deliveryLesson == DeliveryLesson.ReadDestination)
            {
                keyName = "read-destination";
                progress.text = "배달지: " + delivery.data.DestinationLabel;
                text = hint = "배달지를 확인하세요.\n확인했으면 R 키나 X 버튼으로 주문창을 닫으세요.";
                Target(run.hud?.ordersClose, "");
            } else if(delivery.InteractionStage==4) {
                keyName="confirm";text="주문과 봉투 내용을 비교하고 전달을 확인하세요.";
                hint="음식·재료·수량과 전달 방식을 확인한 뒤 전달 확정을 누르세요.";
                uiTarget=view.primary.transform as RectTransform;
            } else if(delivery.InteractionStage==2) {
                if(observedBag!=delivery.SelectedBagId){observedBag=delivery.SelectedBagId;selectedBagSeenFor=0;}
                if(observedBag!=null && view.tooltip.activeInHierarchy)selectedBagSeenFor+=Time.deltaTime;
                bool contents=observedBag!=null;
                keyName=contents?(selectedBagSeenFor<2?"bag-contents":"bag-review"):"bag";
                text=contents?(selectedBagSeenFor<2?(view.contents.RequiresIngredientScroll ?
                    "봉투 내용 아래의 이전·다음 버튼으로\n햄버거 재료를 확인하세요." :
                    "오른쪽 봉투 내용에서\n햄버거 재료를 주문과 비교하세요.") :"전달 확인 버튼을 클릭하거나\n방향키로 가리킨 뒤 F 키를 누르세요."):"봉투를 클릭하거나 방향키로 이동하면\n오른쪽에 내용이 바로 표시돼요.";
                hint=contents?text:"봉투를 선택한 뒤 오른쪽에서 재료를 확인하세요.";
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
                    int key = action == DeliveryAction.Bell ? 2 : action == DeliveryAction.Door ? (available ? 2 : 3) : 1;
                    int index=action==DeliveryAction.Bell?0:action==DeliveryAction.Knock?1:action==DeliveryAction.Door?2:3;
                    // 버튼 원화에 새겨진 이름(저장된 버튼 라벨)으로 안내해 화면의 버튼과 문구가 어긋나지 않게 한다.
                    var buttonLabel = view.actionLabels != null && index < view.actionLabels.Length && view.actionLabels[index] != null ? view.actionLabels[index].text : null;
                    text = (string.IsNullOrWhiteSpace(buttonLabel) ? DeliveryJudge.ActionName(action) : buttonLabel) + " 버튼을 클릭하거나 " + key + "번 키를 누르세요.";
                    hint="왼쪽 위 주문 요청을 확인하세요.\n" + text;
                    uiTarget=view.actionButtons[index].transform as RectTransform;
                }
            } else {
                bool near=delivery.CanStartInteraction;
                keyName=near?"door":"destination";
                text=hint=near?"F 키를 눌러 배달을 시작하세요.":"화살표를 따라 이동하세요.";
                worldTarget=delivery.doorstep.position;
            }
            guidedDelivery=delivery;
            string identity=run.AttemptToken+":"+run.TutorialDeliveryGeneration+":"+keyName;
            if(deliveryGuideKey!=identity){deliveryGuideKey=identity;deliveryGuideChangedAt=Time.time;}
            instruction.text=Time.time-deliveryGuideChangedAt>=6?hint:text;
            LayoutCard(null, false);
        }
        void Target(Vector3 point,string text){worldTarget=point;targetText=text;}
        void Target(Button button,string text){if(button!=null){uiTarget=button.transform as RectTransform;targetText=text;}}
        void Refresh(TutorialGuideStep step,Stage1Run run,PackingController pack,DeliveryOrder order,bool ordersOpen)
        {
            worldTarget=null;uiTarget=null;targetText="";shortcutText=null;focusArea=FocusArea.Control;Sprite image=null;string title="",body="";
            arrowFromAbove = step == TutorialGuideStep.CookPatty || step == TutorialGuideStep.Move || step == TutorialGuideStep.Run;
            string line = null;
            Texture2D face = art.speaking;
            bool hasNext = false;
            focusOrderRow = false;
            if (step == TutorialGuideStep.ReadOrder && FirstOrderGuideFinished(run, ordersOpen))
            {
                HideFirstOrderGuide();
                return;
            }
            switch(step)
            {
                case TutorialGuideStep.ReadOrder:
                    title = "첫 주문 확인";
                    body = "왼쪽 위 주문 요청사항을 클릭하거나\nR 키를 눌러 여세요.";
                    if (!ordersOpen) {
                        if (!sawOrder) line = "우선 주문 요청사항을 확인해 볼까?";
                        Target(run.hud?.orders, "");
                    } else if (run.hud.OrderLessonPage < 2) {
                        var board = run.hud.ordersPanel.GetComponent<SchoolOrderBoard>();
                        hasNext = true;
                        focusOrderRow = true;
                        if (run.hud.OrderLessonPage == 0) {
                            var change = order?.expected?.burgers?.Count > 0 ? TutorialBurgerConvention.Changes(order.expected.burgers[0]) : "기본 구성";
                            title = "버거 재료 확인";
                            body = "왼쪽 주문서의 변경 내역을 보세요.\n" + change;
                            line = change == "기본 구성" ? "기본 버거로 만들면 되겠네." : change.Replace(" · ", ", ") + "… 이렇게 만들면 되겠네.";
                            face = art.studying;
                            uiTarget = board?.TutorialChangesRow;
                        } else {
                            title = "사이드와 음료 확인";
                            body = "왼쪽 주문서에서 사이드와 음료의\n종류와 수량을 확인하세요.";
                            line = "감자튀김과 콜라도 챙겨야겠다!";
                            face = art.realization;
                            uiTarget = board?.TutorialFoodsHeading;
                        }
                    } else {
                        title = "주문서 닫기"; body = "R 키나 X 버튼으로 주문서를 닫으세요.";
                        Target(run.hud.ordersClose, "");
                    }
                    break;
                case TutorialGuideStep.Move:
                case TutorialGuideStep.Run:
                    image=step==TutorialGuideStep.Move?moveCard:runCard;
                    title=step==TutorialGuideStep.Move?"걷기":"달리기";
                    if (step == TutorialGuideStep.Move) { line = "우선 패티를 구워 볼까?"; face = art.confident; }
                    body="화살표를 따라가세요.";
                    var destination=Object.FindFirstObjectByType<GrillSystem>();
                    if(destination!=null) Target(destination.TutorialTargetPosition,"");
                    break;
                case TutorialGuideStep.CookPatty:
                    title="패티를 구워요";image=patty;var grill=Object.FindFirstObjectByType<GrillSystem>();
                    if(grill!=null)
                    {
                        body=!grill.IsTutorialInRange?"화살표를 따라 그릴로 이동하세요.":grill.TutorialPattyState==PattyState.Cooking?"패티를 굽고 있어요. 다 익을 때까지 기다려요.":
                            grill.TutorialPattyState==PattyState.Cooked?"다 익었어요! F 키를 눌러 패티를 챙기세요.":grill.TutorialPattyState==PattyState.Burnt?"F 키를 누르세요.":"F 키를 눌러 그릴에 패티를 올리세요.";
                        Target(grill.TutorialTargetPosition,body);
                    }break;
                case TutorialGuideStep.StorePatty:
                    title="구운 패티를 보관해요";image=store;var tray=Object.FindFirstObjectByType<PattyTrayStation>();
                    if(tray!=null){body=tray.IsTutorialInRange?"F 키를 눌러 패티를 트레이에 내려놓으세요.":"화살표를 따라 패티 트레이로 이동하세요.";Target(tray.TutorialTargetPosition,body);}break;
                case TutorialGuideStep.FryFries:
                case TutorialGuideStep.ReturnToFryer:
                case TutorialGuideStep.RetryFries:
                    title="감자튀김을 만들어요";image=fries;var fryer=Object.FindFirstObjectByType<FryerSystem>();
                    if (step == TutorialGuideStep.FryFries) { line = FirstFriesDialogue; face = art.confident; }
                    if(fryer!=null)
                    {
                        if (step == TutorialGuideStep.ReturnToFryer)
                        {
                            title = "튀김기로 돌아가요";
                            body = "화살표를 따라 감자튀김을 확인하러 가세요.";
                            if (fryer.IsTutorialInRange && fryer.TutorialCookingState == PattyState.Burnt)
                            {
                                line = FriesBurnDialogue;
                                face = art.surprised;
                            }
                        }
                        else body = !fryer.IsTutorialInRange ? "화살표를 따라 튀김기로 이동하세요." : fryer.TutorialCookingState switch
                        {
                            PattyState.Cooking => "튀기는 중이에요. 다 익을 때까지 기다려요.",
                            PattyState.Cooked => "다 익었어요! F 키를 눌러 챙기세요.",
                            PattyState.Burnt => "F 키로 탄 감자를 치우고 다시 튀겨요.",
                            _ => step == TutorialGuideStep.RetryFries ? "F 키를 눌러 새 감자튀김을 넣으세요." : "F 키를 눌러 감자튀김을 튀기세요."
                        };
                        Target(fryer.TutorialTargetPosition,body);
                    }break;
                case TutorialGuideStep.TakeDrink:
                    line = DrinkDialogue; face = art.realization;
                    title="주문한 음료를 챙겨요";image=drink;var fridge=Object.FindFirstObjectByType<RefrigeratorStation>();
                    if(fridge!=null)
                    {
                        var kind=OrderedDrink(order);int number=(int)kind-(int)FoodItem.ColaCan+1;
                        string name=kind==FoodItem.ZeroColaCan?"제로 콜라 캔":kind==FoodItem.ZeroColaBottle?"제로 콜라 페트":kind==FoodItem.ColaCan?"콜라 캔":"콜라 페트";
                        body=fridge.IsInRange?number+"번 키를 눌러 "+name+"을 챙기세요.":"화살표를 따라 냉장고로 이동하세요.";
                        Target(fridge.TutorialTargetPosition,body);
                    }break;
                case TutorialGuideStep.AssembleBurger:
                    title="주문에 맞게 햄버거를 만들어요";
                    if(order?.expected?.burgers!=null&&order.expected.burgers.Count>0)
                        title="기본 버거에서 빼고 더해요";
                    if(assemblyController!=null&&assemblyController.HasTutorialPlan)
                    {
                        line = assemblyController.IngredientReminder;
                        face = assemblyController.NeedsOnionUndo ? art.surprised : art.realization;
                        if (assemblyController.NeedsOnionUndo)
                        {
                            image = assemblyController.IngredientArtwork(BurgerIngredient.Onion);
                            title = "양파 빼기";
                            body = "Backspace 키로 방금 올린 양파를 빼세요.";
                        } else if(assemblyController.TutorialExitReady) {
                            image=DeliveryArtAssetsInstanceBurger();title="햄버거 준비 완료!";
                            body = "뒤로 가기 또는 Esc 키로 나가세요.";
                            Target(assemblyController.TutorialBackButton,"뒤로 가기를 눌러 주방으로 돌아가세요.");
                        } else if(!ordersOpen && !assemblyController.TutorialRecipeReady) {
                            title="주문 요청사항 확인";
                            body="R 키로 주문서를 열고\n뺄 재료와 더할 재료를 확인하세요.";
                            Target(run.hud?.orders,"요청사항을 펼친 채 노란 하이라이트를 따라 만들어요.");
                        } else {
                            var next = assemblyController.NextTutorialLayer;
                            if (next.HasValue)
                            {
                                image = assemblyController.IngredientArtwork(next.Value);
                                title = BurgerRecipe.GetIngredientName(next.Value) + " 올리기";
                                body = "마우스로 클릭해 올리세요.\n← / → 또는 A / D로 고르고\nF로 올릴 수도 있어요.";
                                Target(assemblyController.TutorialTargetPosition, title);
                            }
                            else
                            {
                                image = DeliveryArtAssetsInstanceBurger();
                                title = "햄버거 완성!";
                                body = "햄버거 완성하기 버튼을 눌러 주세요.";
                                Target(assemblyController.TutorialFinishButton, "");
                                shortcutText = TutorialControls.Label(TutorialControl.AssemblyFinish) + "로 완성하기";
                            }
                        }
                    }
                    else
                    {
                        line = AssemblyDialogue; face = art.confident;
                        image=assembly;var station=Object.FindFirstObjectByType<BurgerCookingStation>();
                        if(station!=null){body=station.IsTutorialInRange?"F 키를 눌러 조립을 시작하세요.":"화살표를 따라 햄버거 조립대로 이동하세요.";Target(station.TutorialTargetPosition,body);}
                    }break;
                case TutorialGuideStep.DepositFoods:
                    title="음식을 포장대로 옮겨요";image=deposit;
                    if(pack!=null){body=pack.IsTutorialInRange?"F 키를 눌러 완성한 음식 3개를 포장대로 옮기세요.":"화살표를 따라 포장대로 이동하세요.";Target(pack.TutorialTargetPosition,body);}break;
                case TutorialGuideStep.PackBag:
                    title="한 봉투에 포장해요";image=packing;
                    if (pack != null && pack.IsOpen)
                    {
                        image = null;
                        var packingView = pack.GetComponent<PackingView>();
                        if (pack.BagNoteRoom == 0 && packingView.TutorialHomeNote != null)
                        {
                            title = "‘주택’ 메모지를 골라요";
                            body = "어디로 배달할지 쉽게 확인할 수 있도록 봉투에 메모지를 붙이세요.\n" +
                                "‘주택’을 클릭하거나 방향키로 이동한 뒤 " +
                                TutorialControls.Label(TutorialControl.PackingSelect) + " 키를 누르세요.";
                            Target(packingView.TutorialHomeNote, "");
                            focusArea = FocusArea.PackingNote;
                        }
                        else
                        {
                            var slot = packingView.NextTutorialFood(out var food);
                            if (slot != null)
                            {
                                string item = food == FoodItem.Burger ? "햄버거" : food == FoodItem.FrenchFries ? "감자튀김" : "음료";
                                body = "화살표가 가리키는 " + item + " 칸을 클릭하거나 방향키로 칸을 가리킨 뒤 " +
                                    TutorialControls.Label(TutorialControl.PackingSelect) + " 키를 눌러 선택하세요.";
                                Target(slot, "");
                            }
                            else
                            {
                                body = "포장 버튼을 클릭해 음식을 담으세요.";
                                uiTarget = packingView.PackButtonRect;
                                shortcutText = TutorialControls.Label(TutorialControl.PackingFinish) + "를 눌러 포장을 할 수 있어요!";
                            }
                        }
                    }
                    else if (pack != null)
                    {
                        body = pack.IsTutorialInRange ? "포장대 앞에서 C 키를 눌러 포장 창을 여세요." : "화살표를 따라 포장대로 이동하세요.";
                        Target(pack.TutorialTargetPosition, body);
                    }
                    break;
                case TutorialGuideStep.Deliver:
                    title="이제 배달해 볼까요?";
                    var delivery=Object.FindFirstObjectByType<TutorialDeliveryController>();
                    if(delivery==null&&pack!=null&&pack.IsOpen)
                    {
                        title="봉투에 ‘주택’ 메모를 붙였어요";
                        body="배달가방의 새 봉투에서 메모를 확인하세요.\nC 키나 Esc 키로 포장 창을 닫을 수 있어요.";
                        Target(pack.GetComponent<PackingView>().TutorialPackedBag, "");
                    }
                    else if (delivery == null && !GlobalPauseMenu.TutorialControlsViewed)
                    {
                        title = "출발 전에 조작법을 확인해 볼까요?";
                        body = "Esc를 눌러 환경설정의 조작법을 확인하세요.\n돌아와 배달 시작 버튼을 누르거나 스페이스바를 누르세요.";
                        arrowFromAbove = true;
                        Target(run.hud?.travel, "");
                    }
                    else if (delivery == null)
                    {
                        body = "인벤토리 오른쪽의 배달 시작 버튼을 누르거나\n스페이스바를 눌러 출발하세요.";
                        arrowFromAbove = true;
                        Target(run.hud?.travel, "");
                    }
                    else{body="현관에서 F 키를 누르면 주문 요청사항이 펼쳐져요.";if(order!=null)body+="\n"+order.requestText;if(delivery.doorstep!=null)Target(delivery.doorstep.position,"배달할 현관으로 이동하세요.");}break;
                default:title="잘했어요!";body="고객 반응을 확인한 뒤 스테이지를 선택해 보세요.";break;
            }
            progress.text = title;
            instruction.text = body;
            card.gameObject.SetActive(image!=null);if(image!=null)card.sprite=image;
            if (body == targetText) targetText = "";
            if (line != null && !readLines.Contains(line))
            {
                panel.SetActive(false);
                if (currentLine != line)
                {
                    currentLine = line;
                    dialogueSpaceReleased = false;
                    dialoguePanel.Show(line, face);
                }
                return;
            }
            HideDialogue();
            panel.SetActive(true);
            LayoutCard(image, hasNext);
        }

        void LayoutCard(Sprite image, bool hasNext)
        {
            var rect = (RectTransform)panel.transform;
            var root = (RectTransform)transform;
            if (assemblyController != null) return; // 최종 주문창·버튼 배치는 LateUpdate에서 읽는다.
            float width = Mathf.Min(560, root.rect.width - 48);
            progress.fontSize = 32;
            // 한 줄 제목은 줄인 글자 크기에서 반올림 오차로 잘리지 않도록 세로 넘침을 허용한다.
            progress.verticalOverflow = VerticalWrapMode.Overflow;
            instruction.fontSize = 28;
            float inner = Mathf.Max(1, width - 48);
            float y = 18;
            PlaceText(progress, inner, ref y);
            if (image != null)
            {
                float h = Mathf.Min(155, inner * image.rect.height / image.rect.width);
                card.rectTransform.anchoredPosition = new Vector2(0, -y);
                card.rectTransform.sizeDelta = new Vector2(inner, h);
                y += h + 8;
            }
            instruction.gameObject.SetActive(true);
            PlaceText(instruction, inner, ref y);
            nextHint.gameObject.SetActive(hasNext);
            if (hasNext)
            {
                PlaceText(nextHint, inner, ref y);
                // 다음 안내의 투명도만 천천히 바꿔 카드와 본문의 위치는 고정한다.
                float phase = Time.unscaledTime * (2 * Mathf.PI / 1.6f);
                nextHint.canvasRenderer.SetAlpha(.65f + .35f * Mathf.Cos(phase));
            }
            instructionPanel.sizeDelta = new Vector2(width, y + 10);
            rect.sizeDelta = instructionPanel.sizeDelta;
            if (!deliveryGuide) PositionKitchenCard(rect);
        }

        void PositionKitchenCard(RectTransform rect)
        {
            var root = (RectTransform)transform;
            rect.localScale = Vector3.one;
            var run = Stage1Run.Instance;
            bool ordersOpen = run != null && run.IsTutorial && run.hud != null && DeliveryUiLayout.Visible(run.hud.ordersPanel.transform as RectTransform);
            if (ordersOpen)
            {
                rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
                var bounds = DeliveryUiLayout.Bounds((RectTransform)run.hud.ordersPanel.transform, root);
                float available = root.rect.xMax - bounds.xMax - 28;
                if (available >= rect.rect.width * .45f)
                {
                    rect.anchoredPosition = new Vector2(-16, -24);
                    rect.localScale = Vector3.one * Mathf.Min(1f, available / rect.rect.width);
                }
                else
                {
                    rect.anchoredPosition = new Vector2(-16, -Mathf.Max(24, root.rect.yMax - bounds.yMin + 12));
                }
            }
            else DeliveryUiLayout.AlignTutorialCard(rect);
        }

        void LayoutAssemblyCard(RectTransform root, RectTransform rect)
        {
            var hud = Stage1Run.Instance?.hud;
            var orders = hud?.ordersPanel.transform as RectTransform;
            bool ordersOpen = DeliveryUiLayout.Visible(orders);
            if (!ordersOpen) orders = hud?.orders.transform as RectTransform;
            var assemblyHud = BurgerAssemblyHud.Active;
            var finish = assemblyHud?.FinishButton;
            var button = finish != null ? DeliveryUiLayout.Bounds(finish, root) :
                new Rect(root.rect.xMax - 200, root.rect.yMax - 110, 180, 40);
            Rect request = DeliveryUiLayout.Bounds(orders, root);
            float right = button.xMin - 12;
            float left = DeliveryUiLayout.Visible(orders) ? request.xMax + 12 : root.rect.xMin + 16;
            float top = ordersOpen ? request.yMax : button.yMax;
            float trayTop = assemblyHud != null ? assemblyHud.IngredientTopIn(root) : root.rect.height * .43f;
            float bottom = ordersOpen ? request.yMin : root.rect.yMax - trayTop + 78 + ArrowTravel + 18;
            float width = Mathf.Max(1, right - left);
            if (!ordersOpen) width = Mathf.Min(280,width);
            float height = Mathf.Max(1,top-bottom);
            rect.anchorMin = rect.anchorMax = Vector2.one * .5f;
            rect.pivot = Vector2.one;
            rect.localScale = Vector3.one;
            rect.anchoredPosition = new Vector2(right,top) - root.rect.center;
            rect.sizeDelta = instructionPanel.sizeDelta = new Vector2(width,height);

            const float padding = 12;
            float inner = Mathf.Max(1,width - padding*2);
            bool hasImage = card.gameObject.activeSelf;
            bool hasShortcut = !string.IsNullOrEmpty(shortcutText);
            shortcutHint.transform.SetParent(hasShortcut ? instructionPanel : transform,false);
            shortcutHint.rectTransform.localScale = Vector3.one;
            nextHint.gameObject.SetActive(false);
            shortcutHint.text = shortcutText;
            progress.verticalOverflow = VerticalWrapMode.Overflow;
            instruction.gameObject.SetActive(true);
            if (hasShortcut)
            {
                var shortcutRect = shortcutHint.rectTransform;
                shortcutRect.anchorMin = shortcutRect.anchorMax = new Vector2(.5f,1);
                shortcutRect.pivot = new Vector2(.5f,1);
                shortcutHint.color = DeliveryReadableStyle.Ink;
                shortcutHint.GetComponent<Outline>().enabled = false;
            }

            float textHeight;
            int font = 24;
            do
            {
                progress.fontSize = font+2;
                instruction.fontSize = font;
                shortcutHint.fontSize = font-2;
                textHeight = TextBlockHeight(progress,inner) + TextBlockHeight(instruction,inner);
                if (hasShortcut) textHeight += TextBlockHeight(shortcutHint,inner);
            } while (--font >= 14 && textHeight + padding*2 + (hasImage ? 40 : 0) > height);

            float y = padding;
            PlaceText(progress,inner,ref y);
            if (hasImage)
            {
                float imageHeight = Mathf.Clamp(height - textHeight - padding*2 - 8, 0, 112);
                card.rectTransform.anchoredPosition = new Vector2(0,-y);
                card.rectTransform.sizeDelta = new Vector2(inner,imageHeight);
                y += imageHeight + 8;
            }
            PlaceText(instruction,inner,ref y);
            if (hasShortcut) PlaceText(shortcutHint,inner,ref y);
        }

        static float TextBlockHeight(Text label, float width)
        {
            label.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,width);
            return Mathf.Ceil(label.preferredHeight) + 10;
        }

        static void PlaceText(Text label, float width, ref float top)
        {
            var rect = label.rectTransform;
            rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
            float height = Mathf.Ceil(label.preferredHeight) + 2;
            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = new Vector2(0, -top);
            top += height + 8;
        }

        static Sprite DeliveryArtAssetsInstanceBurger(){var assets=Resources.Load<DeliveryArtAssets>("DeliveryUiArtwork");return assets!=null?assets.Food("burger"):null;}
        bool FirstOrderGuideFinished(Stage1Run run, bool ordersOpen) =>
            sawOrder && !ordersOpen && run?.hud?.FirstOrderTemporarilyFolded == false;

        void HideFirstOrderGuide()
        {
            panel.SetActive(false);
            HideDialogue();
            HideTarget();
        }

        void LateUpdate()
        {
            if (deliveryGuide && guidedDelivery != null && guidedDelivery.LastResult != null && !guidedDelivery.IsShowingDoorstepCompletion)
                HideDialogue();
            var run = Stage1Run.Instance;
            if (!deliveryGuide && displayed == TutorialGuideStep.ReadOrder &&
                FirstOrderGuideFinished(run, run?.hud?.ordersPanel.activeSelf == true))
            {
                HideFirstOrderGuide();
                return;
            }
            bool cookingMarker = showingCookingLesson && GameplayLoadingBridge.CanGuideTutorial && !BurgerAssemblyOverlay.BlocksKitchenInput;
            if(!panel.activeSelf && !cookingMarker && !(dialoguePanel.isActiveAndEnabled && focusOrderRow)){HideTarget();return;}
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
            if(deliveryGuide)DeliveryUiLayout.PositionDeliveryGuide(true);
            else if(panel.activeSelf)
            {
                if (assemblyController != null) LayoutAssemblyCard(canvas,(RectTransform)panel.transform);
                else PositionKitchenCard((RectTransform)panel.transform);
            }
            var arrow=targetArrow.rectTransform;
            arrow.anchorMin=arrow.anchorMax=arrow.pivot=Vector2.one*.5f;
            float bob=Mathf.Sin(Time.unscaledTime*4)*ArrowTravel*.5f;
            bool destination=deliveryGuide && worldTarget.HasValue && guidedDelivery!=null;
            if(destination)arrow.sizeDelta = new Vector2(StandardArrowLength,
                StandardArrowLength * targetArrow.sprite.rect.height / targetArrow.sprite.rect.width);
            Vector2 arrowSize=new Vector2(arrow.rect.height,arrow.rect.width);
            if(destination && camera!=null) {
                var obstacles = DeliveryUiLayout.HudObstacles(canvas, null, true);
                var door=guidedDelivery.doorstep.position;
                // 가시성은 실제 현관 영역만 사용한다. UI 여백/미니맵 회피와 독립이며 가장자리의 일부 문도 포함한다.
                var a=camera.WorldToViewportPoint(door+new Vector3(-.3f,-.55f));
                var b=camera.WorldToViewportPoint(door+new Vector3(.3f,.55f));
                float margin=doorVisible?2f/Mathf.Max(1,camera.pixelWidth):0;
                doorVisible=a.z>0 && b.x>=-margin && a.x<=1+margin && b.y>=0 && a.y<=1;
                if(doorVisible) {
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas,camera.WorldToScreenPoint(door+guidedDelivery.destinationGuideRoofOffset),canvasCamera,out var roof);
                    point=DeliveryUiLayout.Place(canvas.rect,arrowSize+new Vector2(0,ArrowTravel),roof+Vector2.up*(arrowSize.y*.5f+14),obstacles,true);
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
            }
            var cardRect=(RectTransform)panel.transform;
            if(!hasTarget){HideTarget();return;}
            shortcutHint.gameObject.SetActive(!deliveryGuide && uiTarget != null && !string.IsNullOrEmpty(shortcutText));
            targetArrow.gameObject.SetActive(true);// 조립 재료는 안내 카드 제목에 같은 이름이 있으므로 화살표만 남겨 Stage형 주문창과 겹치지 않게 한다.
            targetLabelPanel.gameObject.SetActive(!deliveryGuide && uiTarget==null && assemblyController==null && !string.IsNullOrEmpty(targetText));targetLabel.text=targetText;
            targetArrow.color=Color.white;
            targetLabelPanel.sizeDelta=new Vector2(Mathf.Clamp(targetLabel.preferredWidth+64,180,420),Mathf.Max(64,targetLabel.preferredHeight+32));
            targetLabel.rectTransform.anchorMin=Vector2.zero;targetLabel.rectTransform.anchorMax=Vector2.one;
            targetLabel.rectTransform.offsetMin=new Vector2(32,16);targetLabel.rectTransform.offsetMax=new Vector2(-32,-16);
            bool offscreen=worldTarget.HasValue && uiTarget==null && camera!=null && !canvas.rect.Contains(point);
            if(destination && !doorVisible)offscreen=true;
            if(offscreen) {
                float direction=camera.WorldToViewportPoint(worldTarget.Value).x<.5f?-1:1;
                float width = deliveryGuide ? StandardArrowLength : 82;
                arrow.sizeDelta=new Vector2(width,width*targetArrow.sprite.rect.height/targetArrow.sprite.rect.width);
                arrow.anchoredPosition = new Vector2(direction * (canvas.rect.width * .5f - width*.5f - 18 + bob), 0);
                arrow.localEulerAngles=new Vector3(0,0,direction<0?180:0);
                float minAlpha = deliveryGuide ? .78f : .3f;
                targetArrow.color=new Color(1,1,1,Mathf.Lerp(minAlpha,1,.5f+.5f*Mathf.Sin(Time.unscaledTime*5)));
                targetLabelPanel.gameObject.SetActive(false);finishOutline.gameObject.SetActive(false);return;
            }
            if (!destination) PositionTargetMarker(canvas, focus, cardRect);
            bool finish=uiTarget!=null && (focusOrderRow ||
                (deliveryGuide && guidedDelivery != null && uiTarget != guidedDelivery.view.primary.transform) ||
                (assemblyController!=null&&assemblyController.TutorialRecipeReady));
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
            if (focusOrderRow && uiTarget.TryGetComponent<Text>(out var label))
            {
                var textBounds = uiTarget.rect;
                textBounds.width = Mathf.Min(textBounds.width, label.preferredWidth);
                return DeliveryUiLayout.Bounds(uiTarget, textBounds, root);
            }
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
            var preferred=focusOrderRow || focusArea==FocusArea.PackingNote?MarkerSide.Right:(ingredient || arrowFromAbove)?MarkerSide.Above:focusArea==FocusArea.ReceiptButton?MarkerSide.Below:
                focusArea==FocusArea.Ingredients?(focus.center.x>0?MarkerSide.Left:MarkerSide.Right):
                focus.center.y>root.rect.yMax-200?MarkerSide.Below:MarkerSide.Above;
            float length=ingredient?78:StandardArrowLength;
            var arrow=targetArrow.rectTransform;
            var sprite=targetArrow.sprite;
            arrow.sizeDelta=new Vector2(length,length*sprite.rect.height/sprite.rect.width);
            var obstacles=DeliveryUiLayout.HudObstacles(root);
            if (focusArea == FocusArea.PackingNote)
                DeliveryUiLayout.Reserve(obstacles, Object.FindFirstObjectByType<PackingView>()?.PackingOrdersRect, root, 8);
            if(assemblyController!=null) {
                DeliveryUiLayout.Reserve(obstacles,assemblyController.TutorialFinishButton.transform as RectTransform,root,8);
                DeliveryUiLayout.Reserve(obstacles,GameObject.Find("Go_To_Back_UI")?.transform as RectTransform,root,8);
            }
            // 정보 구역을 포함하는 부모 창은 제외하되 실제 대상 외곽과 다른 버튼은 계속 피한다.
            obstacles.RemoveAll(r=>r.Contains(focus.center));
            DeliveryUiLayout.Reserve(obstacles,cardRect,root,10);
            bool assemblyShortcut = assemblyController != null && shortcutHint.gameObject.activeSelf;
            var targetObstacle=focus;targetObstacle.min-=Vector2.one*6;targetObstacle.max+=Vector2.one*6;obstacles.Add(targetObstacle);
            var sides=new[]{preferred,MarkerSide.Above,MarkerSide.Below,MarkerSide.Left,MarkerSide.Right};
            Vector2 best=focus.center;MarkerSide selected=preferred;float bestScore=float.PositiveInfinity;
            foreach(var side in sides) {
                // 재료는 높이/회피 결과로 방향을 뒤집지 않는다. 영수증 버튼도 항상 바로 아래에서 가리킨다.
                if((ingredient || arrowFromAbove || focusArea==FocusArea.ReceiptButton) && side!=preferred)continue;
                var outward=Outside(side);bool vertical=outward.y!=0;
                var size=vertical?new Vector2(arrow.rect.height,arrow.rect.width):arrow.rect.size;
                var edge=focus.center+Vector2.Scale(outward,focus.size*.5f);
                var position=edge+Vector2.Scale(outward,size*.5f+Vector2.one*10);
                var travel = outward * ArrowTravel;
                var envelope=new Rect(position-size*.5f+Vector2.Min(travel, Vector2.zero),size+new Vector2(Mathf.Abs(travel.x), Mathf.Abs(travel.y)));
                float overlap=0;foreach(var obstacle in obstacles)overlap+=Overlap(envelope,obstacle);
                float outside=envelope.width*envelope.height-Overlap(envelope,root.rect);
                float score=outside*100000+overlap*10000+(side==preferred?0:100);
                if(score<bestScore){bestScore=score;best=position;selected=side;}
            }
            var normal=Outside(selected);
            // 원본 Sprite는 오른쪽 방향이다. 대상 방향으로만 회전하며 실제 대상 좌표는 여백 보정으로 바꾸지 않는다.
            arrow.localEulerAngles=new Vector3(0,0,Mathf.Atan2(-normal.y,-normal.x)*Mathf.Rad2Deg);
            float offset = (Mathf.Sin(Time.unscaledTime * 4) + 1) * ArrowTravel * .5f;
            arrow.anchoredPosition = best + normal * offset;
            if (assemblyShortcut || (!targetLabelPanel.gameObject.activeSelf && !shortcutHint.gameObject.activeSelf)) return;
            // 문구는 화살표의 왕복 범위 바깥에 고정한다.
            var arrowBounds = DeliveryUiLayout.Bounds(arrow, root);
            arrowBounds.center += normal * (ArrowTravel * .5f - offset);
            arrowBounds.size += new Vector2(Mathf.Abs(normal.x), Mathf.Abs(normal.y)) * ArrowTravel;
            obstacles.Add(arrowBounds);
            foreach(var button in Object.FindObjectsByType<Button>(FindObjectsSortMode.None))
                if(!button.transform.IsChildOf(transform) && button.transform!=uiTarget)DeliveryUiLayout.Reserve(obstacles,button.transform as RectTransform,root,8);
            if (shortcutHint.gameObject.activeSelf)
            {
                PlaceShortcutHint(root, arrowBounds, normal, obstacles);
                return;
            }
            var labelArea=root.rect;labelArea.yMin=Mathf.Max(labelArea.yMin,root.rect.center.y);
            if(ingredient)labelArea.yMin=Mathf.Max(labelArea.yMin,arrowBounds.yMax+8);
            float labelY=selected==MarkerSide.Below?arrowBounds.yMin-10-targetLabelPanel.rect.height*.5f:arrowBounds.yMax+10+targetLabelPanel.rect.height*.5f;
            targetLabelPanel.anchorMin=targetLabelPanel.anchorMax=targetLabelPanel.pivot=Vector2.one*.5f;
            targetLabelPanel.anchoredPosition=DeliveryUiLayout.Place(labelArea,targetLabelPanel.rect.size,new Vector2(best.x,labelY),obstacles);
        }
        void PlaceShortcutHint(RectTransform root, Rect arrow, Vector2 outward, List<Rect> obstacles)
        {
            const float gap = 8;
            shortcutHint.text = shortcutText;
            var label = shortcutHint.rectTransform;
            label.SetParent(transform,false);
            shortcutHint.fontSize = 24;
            shortcutHint.color = Color.white;
            shortcutHint.GetComponent<Outline>().enabled = true;
            label.localScale = Vector3.one;
            float width = Mathf.Min(shortcutHint.preferredWidth + 12, root.rect.width * .48f);
            label.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
            label.sizeDelta = new Vector2(width, Mathf.Ceil(shortcutHint.preferredHeight) + 6);
            var size = label.sizeDelta;
            var side = arrow.center.x > root.rect.center.x ? Vector2.left : Vector2.right;
            // 화살표의 바깥을 먼저 쓰고, 위쪽이 좁으면 가까운 옆 공간을 사용한다.
            var preferred = outward.y < 0 ? side : Vector2.up;
            Vector2 best = arrow.center;
            float bestScore = float.PositiveInfinity;
            foreach (var direction in new[] { preferred, Vector2.up, side, -side, Vector2.down })
            {
                var area = root.rect;
                // 배치 도우미의 16px 여백을 감안해 화살표와 문구 사이의 간격을 보존한다.
                if (direction.x > 0) area.xMin = arrow.xMax + gap - 16;
                if (direction.x < 0) area.xMax = arrow.xMin - gap + 16;
                if (direction.y > 0) area.yMin = arrow.yMax + gap - 16;
                if (direction.y < 0) area.yMax = arrow.yMin - gap + 16;
                if (area.width < size.x + 32 || area.height < size.y + 32) continue;

                var candidate = arrow.center + Vector2.Scale(direction, (arrow.size + size) * .5f + Vector2.one * gap);
                var placed = DeliveryUiLayout.Place(area, size, candidate, obstacles);
                var bounds = new Rect(placed - size * .5f, size);
                float overlap = 0;
                foreach (var obstacle in obstacles) overlap += Overlap(bounds, obstacle);
                float score = overlap * 10000 + (placed - candidate).sqrMagnitude + (direction == preferred ? 0 : 12);
                if (score >= bestScore) continue;
                best = placed;
                bestScore = score;
            }
            label.anchorMin = label.anchorMax = label.pivot = Vector2.one * .5f;
            label.anchoredPosition = best - root.rect.center;
        }

        void HideTarget(){shortcutHint.gameObject.SetActive(false);targetArrow.gameObject.SetActive(false);targetLabelPanel.gameObject.SetActive(false);finishOutline.gameObject.SetActive(false);}
        void OnDestroy(){if(keyTint!=null)Destroy(keyTint);foreach(var sprite in owned)if(sprite!=null)Destroy(sprite);if(instance==this){instance=null;DeliveryUiLayout.GuideCard=null;Stage1HUD.ChefDialogue=null;}}
    }
}

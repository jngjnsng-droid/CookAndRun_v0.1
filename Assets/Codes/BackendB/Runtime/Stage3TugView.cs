using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using CookAndRun.Progression;
using CookAndRun.Audio;
using Flow=CookAndRun.Progression.GameFlowController;
namespace CookAndRun.Delivery
{
    /// <summary>B 월드 표현: 기존 배달 컨트롤러가 3번 씬에서 연결한다. 판정/회차/입력 수락은 A 관리자 소유.</summary>
    [DefaultExecutionOrder(-500)]
    public sealed class Stage3TugView : MonoBehaviour
    {
        Stage1DeliveryController delivery;
        Stage1Run run;
        SpriteRenderer thief,boy,bag;
        SpriteRenderer[] originals;
        bool[] originalEnabled;
        Sprite[] poses;
        Sprite[] chasePoses;
        Sprite[] thiefMotion;
        Sprite[] encounterPoses;
        Sprite[] fallPoses;
        Sprite[] revealPoses,revealedMotion,courierUnmask;
        SpriteRenderer disguiseCap;
        GameObject surpriseBubble;
        Text surpriseText;
        Sprite surpriseBubbleSprite;
        string dialogue;
        SpriteRenderer dialogueSpeaker;
        float dialogueAge,dialogueSeconds;
        bool surpriseVoiced;
        float strideDistance,lastThiefX;
        GameObject panel;
        Image fill;
        Text instruction;
        bool showing,movementEnabled;
        float previousX,plazaX,groundY;
        float grabAge;
        float benchX,characterHeight,courierFallHeight;
        bool tugVisual;
        int token,startedFrame;
        Material material;
        Material courierMaterial;
        const float CourierReferenceHeight=245;
        Material playerBaglessMaterial,originalPlayerMaterial;
        SpriteRenderer playerSprite;
        float seatY;
        Coroutine ending;
        /// <summary>B 배달 입력 담당 읽기: 잡기/당기기/마무리 동안 기존 조작을 잠근다. 회차 판정은 Session.Stage3Tug를 읽는다.</summary>
        public bool IsShowing => showing;
        void OnEnable(){Canvas.willRenderCanvases+=LayoutSurpriseBubble;}
        void Start()
        {
            delivery=GetComponent<Stage1DeliveryController>();run=Stage1Run.Instance;token=run.AttemptToken;
            // 씬에 놓인 12번지와 12-2번지 사이의 중앙 광장. 주소/주문 추첨과 무관하다.
            plazaX=Mathf.Lerp(delivery.doors[1].position.x,delivery.doors[2].position.x,.52f);
            previousX=delivery.player.position.x;
            var body=delivery.player.GetComponent<SpriteRenderer>();playerSprite=body;originalPlayerMaterial=body.sharedMaterial;
            playerBaglessMaterial=new Material(Shader.Find("CookAndRun/DeliveryBagless"));
            // 기존 300px 배달원 셀의 발 아래 투명 여백 36px을 제외한 실제 신발 높이.
            groundY=body.bounds.min.y+body.bounds.size.y*.12f;
            characterHeight=body.bounds.size.y*.88f;
            // 물리 루트 배율 대신 기존 표시용 배달원의 실제 보정 키를 사용한다.
            // TutorialDelivery_00 원본 불투명 높이는 247px이며 전체 셀의 투명 여백은 제외한다.
            courierFallHeight=characterHeight;
            var presentation=delivery.player.GetComponent<DeliveryCharacterPresentation>();
            if(presentation!=null && presentation.calibratedFrames!=null && presentation.calibratedScales!=null)
                for(int i=0;i<presentation.calibratedFrames.Length && i<presentation.calibratedScales.Length;i++) {
                    var frame=presentation.calibratedFrames[i];
                    if(frame!=null && frame.name=="TutorialDelivery_00") {courierFallHeight=CourierReferenceHeight/frame.pixelsPerUnit*presentation.calibratedScales[i];break;}
                }
            characterHeight=courierFallHeight;
            // 원본 맵 벤치 중심 x≈1037, 12/12-2 문 x=656/1313. 앉는 면 y≈486, 보도 발 y=555.
            benchX=Mathf.Lerp(delivery.doors[1].position.x,delivery.doors[2].position.x,.58f);
            var atlas=Resources.Load<Texture2D>("Stage3Tug/TugAtlas");
            atlas.filterMode=FilterMode.Point;poses=new Sprite[24];
            for(int i=0;i<24;i++)poses[i]=Sprite.Create(atlas,new Rect(i%6*256,(3-i/6)*256,256,256),new Vector2(.5f,11f/256),140,0,SpriteMeshType.FullRect);
            var chaseAtlas=Resources.Load<Texture2D>("Stage3Tug/ChaseAtlas");chaseAtlas.filterMode=FilterMode.Point;
            chasePoses=new Sprite[12];
            for(int i=0;i<12;i++)chasePoses[i]=Sprite.Create(chaseAtlas,new Rect(i%6*256,1024-(i/6+1)*320,256,320),new Vector2(.5f,(i<6?31f:65f)/320),140,0,SpriteMeshType.FullRect);
            var motion=Resources.Load<Texture2D>("Stage3Tug/ThiefMotionV3");motion.filterMode=FilterMode.Point;thiefMotion=new Sprite[12];
            for(int i=0;i<12;i++)thiefMotion[i]=Sprite.Create(motion,new Rect(i%6*256,1024-(i/6+1)*300,256,300),new Vector2(.5f,(i<6?14f:32f)/300),140,0,SpriteMeshType.FullRect);
            var encounter=Resources.Load<Texture2D>("Stage3Tug/EncounterV4");encounter.filterMode=FilterMode.Point;encounterPoses=new Sprite[12];
            for(int i=0;i<12;i++)encounterPoses[i]=Sprite.Create(encounter,new Rect(i%6*256,i<6?684:324,256,i<6?340:350),new Vector2(.5f,i<6?30f/340:14f/350),140,0,SpriteMeshType.FullRect);
            var fall=Resources.Load<Texture2D>("Stage3Tug/CourierFallV7");fall.filterMode=FilterMode.Point;fallPoses=new Sprite[16];
            // 포즈별 실제 바닥 픽셀을 맞춘다. 몸 전체 배율은 고정하며 팔다리/키를 프레임마다 늘리지 않는다.
            float[] fallFeet={279,279,277,280,598,596,596,596,898,899,896,896,1212,1212,1213,1214};
            float cell=fall.width/4f;
            for(int i=0;i<16;i++)fallPoses[i]=Sprite.Create(fall,new Rect(i%4*cell,fall.height-(i/4+1)*cell,cell,cell),new Vector2(.5f,((i/4+1)*cell-fallFeet[i])/cell),140,0,SpriteMeshType.FullRect);
            var reveal=Resources.Load<Texture2D>("Stage3Tug/SpyRevealV2");reveal.filterMode=FilterMode.Point;revealPoses=new Sprite[12];
            for(int i=0;i<12;i++)revealPoses[i]=Sprite.Create(reveal,new Rect(i%6*256,i<6?512:0,256,512),new Vector2(.5f,(i==4 || i==5)? .5f:i<6?79f/512:46f/512),140,0,SpriteMeshType.FullRect);
            var unmask=Resources.Load<Texture2D>("Stage3Tug/CourierUnmaskV1");unmask.filterMode=FilterMode.Point;courierUnmask=new Sprite[4];
            for(int i=0;i<4;i++)courierUnmask[i]=Sprite.Create(unmask,new Rect(i*unmask.width/4f,unmask.height/2f,unmask.width/4f,unmask.height/2f),new Vector2(.5f,(unmask.height/2f-422)/(unmask.height/2f)),140,0,SpriteMeshType.FullRect);
            var revealedRun=Resources.Load<Texture2D>("Stage3Tug/ThiefRevealedMotionV1");revealedRun.filterMode=FilterMode.Point;revealedMotion=new Sprite[6];
            for(int i=0;i<6;i++)revealedMotion[i]=Sprite.Create(revealedRun,new Rect(i*256,724,256,300),new Vector2(.5f,14f/300),140,0,SpriteMeshType.FullRect);
            material=new Material(Shader.Find("CookAndRun/TugSprite"));
            courierMaterial=new Material(Shader.Find("CookAndRun/ConsistentCourier"));
            foreach(int index in new[]{0,2})PrepareCourierMesh(poses[index],index==2?151:143,248);
            foreach(var frame in courierUnmask)PrepareCourierMesh(frame,278,422);
            thief=Actor("광장 도둑",poses[11]);boy=Actor("가방을 지키는 배달원",poses[0]);bag=Actor("공유 배달 가방",poses[23]);
            bag.sortingOrder=61;
            disguiseCap=Actor("벗겨진 검은 비니",revealPoses[4]);disguiseCap.sortingOrder=62;disguiseCap.enabled=false;
            var map=Camera.main.GetComponent<Stage1CameraFollow>().map;
            float MapX(float pixel)=>map.bounds.min.x+map.bounds.size.x*pixel/2172;
            float MapHeight(float pixel)=>map.bounds.max.y-map.bounds.size.y*pixel/724-groundY;
            // 전봇대 원기둥(x813)과 실제 낮은 담벽 기둥 상단 중앙(x1105/y433). 임의 건물 표면에는 오르지 않는다.
            Flow.Instance.ConfigureStage3Climbs(token,new[]{new ThiefClimbSpot(MapX(813),MapHeight(395),ThiefClimbKind.Pole),new ThiefClimbSpot(MapX(1105),MapHeight(433),ThiefClimbKind.Wall)});
            seatY=map.bounds.max.y-map.bounds.size.y*(486f/724);
            thief.transform.position=new Vector3(benchX,seatY-characterHeight*65/235,0);boy.enabled=bag.enabled=false;
            thief.enabled=!run.Tug.Encountered || run.Tug.InProgress;
            thief.transform.localScale=Vector3.one*(characterHeight*140/235);
            thief.sprite=chasePoses[0];
            lastThiefX=thief.transform.position.x;
            BuildPanel();
            if(run.Tug.InProgress)BeginEncounterVisual();
            else if(run.Tug.Won && !run.Tug.IdentityRevealed){BeginEncounterVisual();ending=StartCoroutine(Win());}
            else if(run.Tug.IsExiting)DrawThiefRun(run.Tug.ExitDirection,0,false);
        }
        SpriteRenderer Actor(string label,Sprite sprite)
        {
            var go=new GameObject(label);go.transform.SetParent(transform,false);
            var r=go.AddComponent<SpriteRenderer>();r.sprite=sprite;r.sortingOrder=60;r.sharedMaterial=material;return r;
        }
        void PrepareCourierMesh(Sprite sprite,float neck,float feet)
        {
            float[] rows={0,neck-2,neck,neck+2,feet,sprite.rect.height};
            var vertices=new Vector2[rows.Length*2];
            var triangles=new ushort[(rows.Length-1)*6];
            for(int i=0;i<rows.Length;i++) {
                for(int x=0;x<2;x++) {
                    float pixelX=Mathf.Clamp(x*sprite.rect.width,.01f,sprite.rect.width-.01f);
                    float pixelY=Mathf.Clamp(rows[i],.01f,sprite.rect.height-.01f);
                    // OverrideGeometry는 Rect 픽셀 좌표를 받아 피벗/PPU를 내부 적용한다.
                    vertices[i*2+x]=new Vector2(pixelX,sprite.rect.height-pixelY);
                }
            }
            for(int i=0;i<rows.Length-1;i++) {
                int triangle=i*6;
                ushort vertex=(ushort)(i*2);
                triangles[triangle]=vertex;
                triangles[triangle+1]=(ushort)(vertex+2);
                triangles[triangle+2]=(ushort)(vertex+1);
                triangles[triangle+3]=(ushort)(vertex+1);
                triangles[triangle+4]=(ushort)(vertex+2);
                triangles[triangle+5]=(ushort)(vertex+3);
            }
            sprite.OverrideGeometry(vertices,triangles);
        }
        void SetCourierFrame(Sprite sprite,Vector4 metrics)
        {
            boy.sprite=sprite;
            boy.sharedMaterial=courierMaterial;
            boy.transform.localScale=Vector3.one*(courierFallHeight*140/CourierReferenceHeight);
            var rect=sprite.rect;
            courierMaterial.SetVector("_Frame",new Vector4(rect.x,rect.y,rect.width,rect.height));
            courierMaterial.SetVector("_Metrics",metrics);
            courierMaterial.SetFloat("_Facing",boy.flipX?-1:1);
        }
        void BuildPanel()
        {
            panel=new GameObject("배달 가방 쟁탈 안내",typeof(RectTransform),typeof(Image));panel.transform.SetParent(run.hud.transform,false);
            var rect=(RectTransform)panel.transform;rect.anchorMin=rect.anchorMax=new Vector2(.5f,.78f);rect.sizeDelta=new Vector2(550,110);
            DeliveryReadableStyle.FramePanel(panel);
            var label=new GameObject("F 안내",typeof(RectTransform),typeof(Text));label.transform.SetParent(panel.transform,false);
            instruction=label.GetComponent<Text>();instruction.font=DeliveryReadableStyle.GameFont;
            instruction.fontSize=23;instruction.alignment=TextAnchor.MiddleCenter;instruction.color=DeliveryReadableStyle.Ink;
            var lr=(RectTransform)label.transform;lr.anchorMin=Vector2.zero;lr.anchorMax=Vector2.one;lr.offsetMin=new Vector2(10,40);lr.offsetMax=new Vector2(-10,-5);
            var back=new GameObject("게이지 배경",typeof(RectTransform),typeof(Image));back.transform.SetParent(panel.transform,false);
            back.GetComponent<Image>().color=new Color(.45f,.14f,.1f);var br=(RectTransform)back.transform;br.sizeDelta=new Vector2(480,24);br.anchoredPosition=new Vector2(0,-28);
            var bar=new GameObject("쟁탈 게이지",typeof(RectTransform),typeof(Image));bar.transform.SetParent(back.transform,false);fill=bar.GetComponent<Image>();fill.color=new Color(.98f,.65f,.13f);
            var fr=fill.rectTransform;fr.anchorMin=Vector2.zero;fr.anchorMax=Vector2.one;fr.offsetMin=fr.offsetMax=Vector2.zero;
            foreach(var image in panel.GetComponentsInChildren<Image>())image.raycastTarget=false;
            instruction.raycastTarget=false;
            instruction.horizontalOverflow=HorizontalWrapMode.Wrap;instruction.verticalOverflow=VerticalWrapMode.Truncate;
            instruction.resizeTextForBestFit=true;instruction.resizeTextMinSize=18;instruction.resizeTextMaxSize=25;
            panel.SetActive(false);LayoutInstruction(false);
            surpriseBubble=new GameObject("가방 탈취 말풍선",typeof(RectTransform),typeof(Image));surpriseBubble.transform.SetParent(run.hud.transform,false);
            var bubbleGraphic=surpriseBubble.GetComponent<Image>();var bubbleTexture=delivery.firstPerson!=null && delivery.firstPerson.stage3Art!=null?delivery.firstPerson.stage3Art.tugSpeechBubble:null;
            if(bubbleTexture!=null)surpriseBubbleSprite=Sprite.Create(bubbleTexture,new Rect(0,0,bubbleTexture.width,bubbleTexture.height),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
            bubbleGraphic.sprite=surpriseBubbleSprite;bubbleGraphic.raycastTarget=false;
            var sr=(RectTransform)surpriseBubble.transform;sr.sizeDelta=new Vector2(240,110);
            var words=new GameObject("놀람 대사",typeof(RectTransform),typeof(Text));words.transform.SetParent(sr,false);surpriseText=words.GetComponent<Text>();
            DeliveryReadableStyle.TextStyle(surpriseText,20);surpriseText.text="앗, 내 배달 가방!";surpriseText.alignment=TextAnchor.MiddleCenter;surpriseText.raycastTarget=false;
            surpriseText.resizeTextForBestFit=true;surpriseText.resizeTextMinSize=16;surpriseText.resizeTextMaxSize=20;
            var wr=(RectTransform)words.transform;wr.anchorMin=Vector2.zero;wr.anchorMax=Vector2.one;wr.offsetMin=new Vector2(18,34);wr.offsetMax=new Vector2(-18,-22);
            surpriseBubble.SetActive(false);
        }
        void LayoutInstruction(bool tug)
        {
            var rect=(RectTransform)panel.transform;var label=instruction.rectTransform;
            rect.anchorMin=rect.anchorMax=new Vector2(.5f,1);rect.pivot=new Vector2(.5f,1);
            rect.anchoredPosition=new Vector2(0,-82);
            rect.sizeDelta=tug?new Vector2(550,110):new Vector2(340,56);
            label.offsetMin=tug?new Vector2(16,48):new Vector2(14,10);label.offsetMax=tug?new Vector2(-16,-12):new Vector2(-14,-10);
            instruction.fontSize=tug?25:23;instruction.resizeTextMaxSize=instruction.fontSize;
        }
        void LayoutSurpriseBubble()
        {
            if(surpriseBubble==null || run==null)return;
            bool speaking=dialogue!=null;
            bool visible=showing && (speaking || run.Tug.Phase==ThiefEncounterPhase.Surprised || (run.Tug.Phase==ThiefEncounterPhase.Chasing && run.Tug.PhaseSeconds<1.1));
            surpriseBubble.SetActive(visible);if(!visible)return;
            var canvas=run.hud.GetComponent<Canvas>();var root=(RectTransform)run.hud.transform;
            if(!speaking) {
                ((RectTransform)surpriseBubble.transform).sizeDelta=new Vector2(240,110);
                surpriseText.rectTransform.offsetMin=new Vector2(18,34);surpriseText.rectTransform.offsetMax=new Vector2(-18,-22);
                surpriseText.resizeTextMaxSize=20;surpriseText.text="앗, 내 배달 가방!";
            }
            float x=speaking && dialogueSpeaker!=null?dialogueSpeaker.transform.position.x:delivery.player.position.x;
            var point=Camera.main.WorldToScreenPoint(new Vector3(x+characterHeight*.46f,groundY+characterHeight*1.38f,0));
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root,point,canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera,out var local);
            var size=((RectTransform)surpriseBubble.transform).sizeDelta;
            local.x=Mathf.Clamp(local.x,root.rect.xMin+size.x*.5f+10,root.rect.xMax-size.x*.5f-10);local.y=Mathf.Clamp(local.y,root.rect.yMin+size.y*.5f,root.rect.yMax-size.y*.5f-80);
            ((RectTransform)surpriseBubble.transform).anchoredPosition=local;
        }
        float Say(string words,SpriteRenderer speaker,string voice,bool hideControls=true,float seconds=0)
        {
            dialogue=words;dialogueSpeaker=speaker;dialogueAge=0;
            var clip=Resources.Load<AudioClip>("Audio/CookAndRun/"+voice);
            float length=GameAudio.PlayVoice(clip,this);
            dialogueSeconds=seconds>0?seconds:Mathf.Max(2.2f,length+.8f,words.Length*.075f);
            if(hideControls){instruction.text=words;panel.SetActive(false);}
            bool longLine=words.Length>24;
            ((RectTransform)surpriseBubble.transform).sizeDelta=longLine?new Vector2(520,190):new Vector2(320,145);
            surpriseText.rectTransform.offsetMin=new Vector2(30,longLine?58:44);surpriseText.rectTransform.offsetMax=new Vector2(-30,longLine?-42:-30);
            surpriseText.resizeTextMinSize=18;surpriseText.resizeTextMaxSize=25;surpriseText.text=words;
            surpriseBubble.SetActive(true);return length;
        }
        void Update()
        {
            if(run==null)return;
            if(run.Ended){thief.enabled=false;Cleanup();return;}
            var flow=Flow.Instance;bool held=Keyboard.current!=null && Keyboard.current.fKey.isPressed;
            if(run.Tug.IsExiting) {
                flow.TickStage3Exit(token,Time.deltaTime);
                DrawThiefRun(run.Tug.ExitDirection,0,false);thief.enabled=run.Tug.IsExiting;
            }
            if(!showing && !run.Tug.Encountered && flow.CanAcceptActions && !delivery.IsModalOpen) {
                float x=delivery.player.position.x;
                bool passed=Mathf.Min(previousX,x)<=plazaX+.75f && Mathf.Max(previousX,x)>=plazaX-.75f;
                previousX=x;
                thief.sprite=chasePoses[(int)(Time.time*.6f)%2];
                var map=Camera.main.GetComponent<Stage1CameraFollow>().map;
                if(passed && flow.TryBeginStage3Encounter(token,benchX,x,map.bounds.min.x+.5f,map.bounds.max.x-.5f))BeginEncounterVisual();
            }
            // 현관 1인칭 배경 위에 바깥 도둑이 겹치지 않게 표시만 숨긴다. 퇴장 이동은 계속 진행한다.
            if(!showing)thief.enabled=(!run.Tug.Encountered || run.Tug.IsExiting) && !(delivery.firstPerson!=null && delivery.firstPerson.IsOpen);
            if(!showing || ending!=null)return;
            if(!run.Tug.Active && run.Tug.InProgress) {
                flow.TickStage3Encounter(token,Time.deltaTime,delivery.player.position.x,held);
                if(run.Tug.Active)BeginVisual();else DrawEncounter();
                return;
            }
            if(Time.frameCount<=startedFrame)return;
            if(grabAge<.22f) {
                if(flow.Session.IsPaused || flow.IsSystemMenuOpen)return;
                grabAge+=Time.deltaTime;
                if(grabAge>=.22f){panel.SetActive(true);startedFrame=Time.frameCount;}
                return;
            }
            flow.TickStage3Tug(token,Time.deltaTime,held);
            if(run.Ended){Cleanup();return;}
            Pose();
            if(!run.Tug.Active && run.Tug.Won)ending=StartCoroutine(Win());
        }
        void BeginEncounterVisual()
        {
            showing=true;movementEnabled=delivery.playerMovement.enabled;
            originals=delivery.player.GetComponentsInChildren<SpriteRenderer>();originalEnabled=new bool[originals.Length];
            for(int i=0;i<originals.Length;i++){originalEnabled[i]=originals[i].enabled;originals[i].enabled=false;}
            run.hud.CloseOrders();Flow.Instance.SetBusinessClockSuspended(this,true);
            boy.enabled=thief.enabled=true;fill.transform.parent.gameObject.SetActive(false);
            if(run.Tug.Active)BeginVisual();else DrawEncounter();
        }
        void DrawEncounter()
        {
            var phase=run.Tug.Phase;bool chasing=phase==ThiefEncounterPhase.Chasing;
            if(phase==ThiefEncounterPhase.Surprised && !surpriseVoiced){surpriseVoiced=true;GameAudio.PlayVoice(Resources.Load<AudioClip>("Audio/CookAndRun/stage3-question"),this);}
            LayoutInstruction(false);
            bool stolen=phase!=ThiefEncounterPhase.Snatching;int direction=run.Tug.EscapeDirection;
            delivery.playerMovement.enabled=chasing && movementEnabled;
            if(!chasing){delivery.playerBody.linearVelocity=Vector2.zero;delivery.playerAnimator.SetBool("isWalking",false);}
            int step=(int)(Time.time*11)%2;
            thief.sprite=chasePoses[stolen?3+step:2];thief.flipX=direction<0;
            if(phase==ThiefEncounterPhase.Snatching && run.Tug.PhaseSeconds>=.6)thief.sprite=chasePoses[3];
            thief.transform.localScale=Vector3.one*(characterHeight*140/235);
            float jump=(float)run.Tug.JumpHeight;
            thief.transform.position=new Vector3((float)run.Tug.ThiefX,groundY+jump,0);
            thief.transform.localRotation=Quaternion.Euler(0,0,run.Tug.IsJumping?-direction*12:0);
            if(phase==ThiefEncounterPhase.Snatching && run.Tug.PhaseSeconds<.16) {
                thief.sprite=chasePoses[1];float t=(float)run.Tug.PhaseSeconds/.16f;
                thief.transform.position=Vector3.Lerp(new Vector3(benchX,seatY-characterHeight*65/235,0),thief.transform.position,t*t*(3-2*t));
            }
            // 추격에는 원래 Renderer/Animator/발 보정을 그대로 쓴다. 새 2프레임 달리기는 사용하지 않는다.
            UpdatePlayerVisibility();
            float surprise=Mathf.Clamp01((float)run.Tug.PhaseSeconds/(float)NeighborhoodTugState.SurpriseSeconds);
            float[] poseTimes={0,.08f,.16f,.24f,.32f,.40f,.48f,.62f,.82f,.96f,1.10f,1.24f,1.38f,1.52f,1.64f,1.74f};
            int reactionFrame=0;while(reactionFrame<15 && run.Tug.PhaseSeconds>=poseTimes[reactionFrame+1])reactionFrame++;
            // 착지~충격을 버티는 0.32~0.62초는 기존 눈 감은 5번 포즈를 유지하고, 이후 다시 눈을 뜬다.
            if(reactionFrame>=4 && reactionFrame<=6)reactionFrame=5;
            boy.sprite=fallPoses[reactionFrame];boy.flipX=direction<0;
            boy.transform.localScale=Vector3.one*(courierFallHeight*140/249);
            float recoil=Mathf.SmoothStep(0,1,Mathf.Clamp01(surprise/.35f))*(1-Mathf.SmoothStep(0,1,Mathf.Clamp01((surprise-.8f)/.2f)));
            boy.transform.position=new Vector3(delivery.player.position.x-direction*recoil*courierFallHeight*.08f,groundY,0);
            boy.transform.localRotation=Quaternion.identity;
            bag.enabled=stolen || run.Tug.PhaseSeconds>=.5;bag.transform.localScale=Vector3.one*(characterHeight*.42f);
            var carried=new Vector3(thief.transform.position.x+direction*characterHeight*.35f,groundY+jump+characterHeight*.02f,0);
            if(!stolen) {
                var grasp=new Vector3(thief.transform.position.x-direction*characterHeight*.30f,groundY+characterHeight*.10f,0);
                float turn=Mathf.Clamp01(((float)run.Tug.PhaseSeconds-.6f)/.12f);turn=turn*turn*(3-2*turn);
                carried=Vector3.Lerp(grasp,carried,turn);
            }
            var onBack=new Vector3(delivery.player.position.x-direction*characterHeight*.26f,groundY+characterHeight*.10f,0);
            float pull=Mathf.Clamp01(((float)run.Tug.PhaseSeconds-.5f)/.22f);pull=pull*pull*(3-2*pull);
            bag.transform.position=stolen?carried:Vector3.Lerp(onBack,carried,pull);
            panel.SetActive(stolen);instruction.text="도둑을 따라가요!";
            if(stolen) {
                if(run.Tug.ClimbPhase!=ThiefClimbPhase.None)DrawClimb();
                else DrawThiefRun(direction,jump,true);
            }
        }
        void DrawThiefRun(int direction,float height,bool carryBag)
        {
            float x=(float)run.Tug.ThiefX;
            strideDistance+=Mathf.Abs(x-lastThiefX);lastThiefX=x;
            int frame=(int)(strideDistance/.55f)%6;
            thief.sprite=run.Tug.IdentityRevealed?revealedMotion[frame]:thiefMotion[frame];thief.flipX=direction<0;
            float scale=characterHeight*140/245;thief.transform.localScale=Vector3.one*scale;
            thief.transform.position=new Vector3(x,groundY+height,0);
            thief.transform.localRotation=Quaternion.Euler(0,0,run.Tug.IsJumping?-direction*12:0);
            if(!carryBag)return;
            float[] handX={204,192,189,200,190,218},handY={187,185,166,193,188,153};
            float bagScale=characterHeight*.42f;
            bag.transform.localScale=Vector3.one*bagScale;
            bag.transform.position=new Vector3(x+direction*((handX[frame]-128)/140*scale+characterHeight*.16f),groundY+height+(286-handY[frame])/140*scale-(245-140)/140f*bagScale,0);
        }
        void DrawClimb()
        {
            bool holding=run.Tug.ClimbPhase==ThiefClimbPhase.Holding;
            bool pole=run.Tug.ClimbKind==ThiefClimbKind.Pole;
            if(!pole && run.Tug.ClimbPhase==ThiefClimbPhase.Descending){DrawThiefRun(run.Tug.EscapeDirection,(float)run.Tug.JumpHeight,true);return;}
            int climbStep=holding?4:Mathf.Clamp((int)(run.Tug.ClimbSeconds/.65*4),0,3);
            if(pole && run.Tug.ClimbPhase==ThiefClimbPhase.Descending)climbStep=3-Mathf.Clamp((int)(run.Tug.ClimbSeconds/.55*4),0,3);
            float scale=characterHeight*140/(pole?300:245);
            thief.sprite=pole?encounterPoses[6+climbStep]:thiefMotion[holding?10:9];thief.flipX=!pole && run.Tug.EscapeDirection<0;
            thief.transform.localRotation=Quaternion.identity;thief.transform.localScale=Vector3.one*scale;
            // 새 Pole 셀의 장갑 접점 x≈200을 실제 전봇대에 붙인다. Wall은 발을 담벽 상단에 둔다.
            float x=(float)run.Tug.ClimbX-(pole?(200-128)/140f*scale:0);
            thief.transform.position=new Vector3(x,groundY+(float)run.Tug.JumpHeight,0);
            bag.transform.position=thief.transform.position+new Vector3(pole?-characterHeight*.18f:characterHeight*.28f,characterHeight*.02f,0);
            instruction.text="도둑을 따라가요!";
        }
        void UpdatePlayerVisibility()
        {
            bool original=!tugVisual && (run.Tug.Phase==ThiefEncounterPhase.Snatching || run.Tug.Phase==ThiefEncounterPhase.Chasing);
            if(originals!=null)for(int i=0;i<originals.Length;i++)if(originals[i]!=null)originals[i].enabled=original && originalEnabled[i];
            boy.enabled=!original;
            bool bagless=original && (run.Tug.Phase==ThiefEncounterPhase.Chasing || run.Tug.PhaseSeconds>=.5);
            playerSprite.sharedMaterial=bagless?playerBaglessMaterial:originalPlayerMaterial;
            if(bagless && playerSprite.sprite!=null) {
                var rect=playerSprite.sprite.textureRect;var texture=playerSprite.sprite.texture;
                playerBaglessMaterial.SetVector("_FrameRect",new Vector4(rect.x/texture.width,rect.y/texture.height,rect.width/texture.width,rect.height/texture.height));
            }
        }
        void BeginVisual()
        {
            tugVisual=true;showing=true;startedFrame=Time.frameCount;
            LayoutInstruction(true);surpriseBubble.SetActive(false);
            boy.transform.localRotation=thief.transform.localRotation=Quaternion.identity;
            disguiseCap.transform.localRotation=Quaternion.identity;
            delivery.playerMovement.enabled=false;
            delivery.playerBody.linearVelocity=Vector2.zero;delivery.playerAnimator.SetBool("isWalking",false);
            // 카메라는 기존 플레이어를 계속 추적한다. 두 접근 방향에서 같은 광장 구도를 사용한다.
            plazaX=(float)run.Tug.ThiefX;
            delivery.player.position=new Vector3(plazaX-run.Tug.EscapeDirection*characterHeight*.55f,delivery.player.position.y,delivery.player.position.z);
            boy.flipX=thief.flipX=run.Tug.EscapeDirection<0;fill.transform.parent.gameObject.SetActive(true);
            boy.enabled=thief.enabled=bag.enabled=true;panel.SetActive(false);grabAge=0;
            run.hud.CloseOrders();Flow.Instance.SetBusinessClockSuspended(this,true);
            instruction.text="F 연타! 배달 가방을 지켜요";Pose();
            Register(boy,0,204,168,plazaX-run.Tug.EscapeDirection*characterHeight*.14f);Register(thief,6,53,173,plazaX+run.Tug.EscapeDirection*characterHeight*.18f);
            Say("놔! 가방은 못 줘!",thief,"stage3-resistance",false,2.4f);
        }
        void Pose()
        {
            float gauge=(float)run.Tug.Gauge;
            // 줄다리기 내내 양쪽 모두 이를 악물고 버티는 표정. 우세/열세에도 웃는 프레임으로 전환하지 않는다.
            const int p=2,t=2;
            int direction=run.Tug.EscapeDirection;
            float bagX=plazaX+(50-gauge)*characterHeight*.003f*direction;
            // 각 포즈의 실제 손 접점을 가방 양쪽 손잡이에 등록한다. 팔/몸 스케일을 따로 늘리지 않는다.
            float[] px={204,205,203,202,194,211},py={168,173,170,168,178,167};
            float[] tx={53,65,69,69,62,66},ty={173,176,175,173,175,172};
            float courierGrip=Register(boy,p,px[p],py[p],bagX-direction*characterHeight*.14f);
            float thiefGrip=Register(thief,6+t,tx[t],ty[t],bagX+direction*characterHeight*.18f);
            float bagScale=characterHeight*.42f;bag.transform.localScale=Vector3.one*bagScale;
            // 가방 셀의 불투명 중심 y=116(상단 기준), pivot은 발 기준이다.
            float angle=Mathf.Atan2((thiefGrip-courierGrip)*direction,characterHeight*.32f)*Mathf.Rad2Deg;
            bag.transform.localRotation=Quaternion.Euler(0,0,angle);
            bag.transform.position=new Vector3(bagX,groundY+(courierGrip+thiefGrip)*.5f,0)+bag.transform.localRotation*(Vector3.down*((245-140)/140f*bagScale));
            fill.rectTransform.anchorMax=new Vector2(gauge/100,1);
        }
        float Register(SpriteRenderer actor,int index,float handX,float handY,float contactX)
        {
            if(actor==boy) {
                var metrics=index==2?new Vector4(125,151,248,30):new Vector4(124,143,248,23);
                SetCourierFrame(poses[index],metrics);
                float bodyScale=108/(metrics.z-metrics.y);
                float pixelScale=courierFallHeight/CourierReferenceHeight;
                actor.transform.position=new Vector3(contactX-(handX-metrics.x)*bodyScale*pixelScale*run.Tug.EscapeDirection,groundY,0);
                return (108+(metrics.y-handY)*bodyScale)*pixelScale;
            }
            const float thiefReference=232;
            actor.sprite=poses[index];float scale=characterHeight*140/thiefReference;actor.transform.localScale=Vector3.one*scale;
            actor.transform.position=new Vector3(contactX-(handX-128)/140*scale*run.Tug.EscapeDirection,groundY+3*characterHeight/thiefReference,0);
            return (248-handY)*characterHeight/thiefReference;
        }
        IEnumerator Win()
        {
            tugVisual=true;LayoutInstruction(true);fill.transform.parent.gameObject.SetActive(false);panel.SetActive(true);
            instruction.rectTransform.offsetMin=new Vector2(16,14);instruction.text="너, 누구야?";
            int direction=run.Tug.EscapeDirection;
            float h=courierFallHeight,boyX=boy.transform.position.x,thiefX=thief.transform.position.x;
            boy.transform.localRotation=thief.transform.localRotation=Quaternion.identity;
            // 원본 머리 폭/키 비율을 가진 별도 배달원 시트. 가로 늘리기 없이 균일 배율만 적용한다.
            SetCourierFrame(courierUnmask[0],new Vector4(251,278,422,70));
            thief.transform.localScale=Vector3.one*(h*140/348);
            boy.transform.position=new Vector3(boyX,groundY,0);thief.transform.position=new Vector3(thiefX,groundY,0);
            boy.flipX=thief.flipX=direction<0;
            float questionLength=Say("너, 누구야?",boy,"stage3-question",true,10);
            float questionSeconds=Mathf.Max(2f,questionLength+.8f);
            const float resistanceSeconds=1.5f,liftSeconds=1.15f;
            float liftStart=questionSeconds+resistanceSeconds;
            float revealSpeechAt=liftStart+liftSeconds;
            var revealVoice=Resources.Load<AudioClip>("Audio/CookAndRun/stage3-reveal");
            float revealReadingSeconds=Mathf.Max(3.8f,(revealVoice!=null?revealVoice.length:0)+1);
            float endAt=revealSpeechAt+revealReadingSeconds;
            bool revealSpoken=false,resistanceSpoken=false;
            float age=0;
            while(age<endAt && !run.Ended) {
                if(Flow.Instance.Session.IsPaused || Flow.Instance.IsSystemMenuOpen){yield return null;continue;}
                age+=Time.deltaTime;
                int courierPose=0,thiefPose=6;
                if(age>=questionSeconds && age<liftStart) {
                    courierPose=age-questionSeconds<.18f?1:2;thiefPose=7;
                    float resistanceAge=age-questionSeconds;
                    float approach=Mathf.SmoothStep(0,1,Mathf.Clamp01(resistanceAge/.4f));
                    float settle=Mathf.SmoothStep(0,1,Mathf.Clamp01((liftStart-age)/.25f));
                    float sway=Mathf.Sin(resistanceAge*Mathf.PI*2/.7f)*.009f*approach*settle;
                    thief.transform.position=new Vector3(thiefX-direction*h*(.12f*approach+sway),groundY,0);
                    // 기존 팔 길이를 유지한 채 발로 다가간다. 들린 손과 비니 가장자리의 거리를 맞춘다.
                    float gripX=thief.transform.position.x-direction*h*.36f;
                    boy.transform.position=new Vector3(Mathf.Lerp(boyX,gripX,approach),groundY,0);
                    if(!resistanceSpoken){resistanceSpoken=true;Say("놔! 모자 건드리지 마!",thief,"stage3-resistance",true,resistanceSeconds+liftSeconds+.2f);}
                } else if(age>=liftStart) {
                    courierPose=age<revealSpeechAt+.25f?2:3;
                    thiefPose=age<liftStart+.18f?7:age<revealSpeechAt?8:9;
                    float stepBack=Mathf.SmoothStep(0,1,Mathf.Clamp01((age-revealSpeechAt)/.6f));
                    boy.transform.position=new Vector3(Mathf.Lerp(thiefX-direction*h*.48f,boyX,stepBack),groundY,0);
                    thief.transform.position=new Vector3(thiefX-direction*h*.12f*(1-stepBack),groundY,0);
                }
                SetCourierFrame(courierUnmask[courierPose],new Vector4(251,278,422,70));
                thief.sprite=revealPoses[thiefPose];
                bag.enabled=false;
                bag.transform.position=new Vector3(boyX-direction*h*.22f,groundY+h*.16f,0);
                if(age>=liftStart) {
                    if(age>=liftStart+.18f)Flow.Instance.TryRevealStage3Spy(token);
                    if(age>=revealSpeechAt && !revealSpoken){revealSpoken=true;Say("경쟁사 햄버거 모자잖아!\n수상한 주문도 너희 짓이었구나!",boy,"stage3-reveal",true,revealReadingSeconds+.1f);}
                    // 비니가 그려진 원본 포즈에서 벗겨진 비니로 같은 순간에 전환한다.
                    // 처음 0.18초는 잡은 상태를 유지하고 이후 완만한 호로 손까지 이동한다.
                    disguiseCap.enabled=age>=liftStart+.18f;disguiseCap.transform.localScale=Vector3.one*(h*140/348);
                    float t=Mathf.SmoothStep(0,1,Mathf.Clamp01((age-liftStart-.18f)/(liftSeconds-.18f)));
                    var head=thief.transform.position+new Vector3(-direction*h*.03f,h*.70f,0);
                    var hand=boy.transform.position+new Vector3(direction*h*.22f,h*.54f,0);
                    disguiseCap.transform.position=Vector3.Lerp(head,hand,t)+Vector3.up*Mathf.Sin(t*Mathf.PI)*h*.14f;
                    if(age>revealSpeechAt+.25f) {
                        float drop=Mathf.SmoothStep(0,1,Mathf.Clamp01((age-revealSpeechAt-.25f)/.65f));
                        disguiseCap.transform.position=Vector3.Lerp(hand,new Vector3(hand.x,groundY+h*.30f,0),drop);
                        disguiseCap.transform.localRotation=Quaternion.Euler(0,0,direction*drop*70);
                    }
                }
                yield return null;
            }
            disguiseCap.enabled=false;
            Flow.Instance.BeginStage3Exit(token,thief.transform.position.x);lastThiefX=thief.transform.position.x;
            // 정체 공개 후 기존 봉투/주문 그대로 복귀한다. 도둑은 드러난 경쟁사 모자로 달려 퇴장한다.
            Cleanup();ending=null;
        }
        void LateUpdate()
        {
            if(!showing)return;
            if(dialogue!=null && !Flow.Instance.Session.IsPaused && !Flow.Instance.IsSystemMenuOpen) {
                dialogueAge+=Time.deltaTime;if(dialogueAge>=dialogueSeconds){dialogue=null;dialogueSpeaker=null;}
            }
            if(tugVisual || run.Tug.Phase!=ThiefEncounterPhase.Chasing){delivery.playerMovement.enabled=false;delivery.playerBody.linearVelocity=Vector2.zero;}
            UpdatePlayerVisibility();
            if(run.hud.navigation!=null)run.hud.navigation.SetActive(false);run.hud.orders.gameObject.SetActive(false);
        }
        void Cleanup()
        {
            dialogue=null;dialogueSpeaker=null;GameAudio.StopVoice(this);
            if(Flow.Instance!=null)Flow.Instance.SetBusinessClockSuspended(this,false);
            if(!showing)return;showing=false;tugVisual=false;
            if(panel!=null)panel.SetActive(false);if(boy!=null)boy.enabled=false;if(bag!=null)bag.enabled=false;
            if(surpriseBubble!=null)surpriseBubble.SetActive(false);
            if(disguiseCap!=null)disguiseCap.enabled=false;
            if(originals!=null)for(int i=0;i<originals.Length;i++)if(originals[i]!=null)originals[i].enabled=originalEnabled[i];
            if(delivery!=null && delivery.playerMovement!=null)delivery.playerMovement.enabled=movementEnabled;
            if(playerSprite!=null)playerSprite.sharedMaterial=originalPlayerMaterial;
        }
        void OnDisable(){Canvas.willRenderCanvases-=LayoutSurpriseBubble;StopAllCoroutines();ending=null;Cleanup();}
        void OnDestroy(){if(panel!=null)Destroy(panel);if(surpriseBubble!=null)Destroy(surpriseBubble);if(surpriseBubbleSprite!=null)Destroy(surpriseBubbleSprite);if(material!=null)Destroy(material);if(courierMaterial!=null)Destroy(courierMaterial);if(playerBaglessMaterial!=null)Destroy(playerBaglessMaterial);if(poses!=null)foreach(var sprite in poses)Destroy(sprite);if(chasePoses!=null)foreach(var sprite in chasePoses)Destroy(sprite);if(thiefMotion!=null)foreach(var sprite in thiefMotion)Destroy(sprite);if(encounterPoses!=null)foreach(var sprite in encounterPoses)Destroy(sprite);if(fallPoses!=null)foreach(var sprite in fallPoses)Destroy(sprite);if(revealPoses!=null)foreach(var sprite in revealPoses)Destroy(sprite);if(revealedMotion!=null)foreach(var sprite in revealedMotion)Destroy(sprite);if(courierUnmask!=null)foreach(var sprite in courierUnmask)Destroy(sprite);}
    }
}

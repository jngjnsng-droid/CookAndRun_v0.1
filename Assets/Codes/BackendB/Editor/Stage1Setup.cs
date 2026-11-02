using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using Object=UnityEngine.Object;

namespace CookAndRun.Delivery.Editor
{
    /// <summary>STAGE1 전용 저장 씬/프리팹 생성. 기존 튜토리얼/Kitchen은 저장하지 않는다.</summary>
    public static class Stage1Setup
    {
        static Font font;
        static readonly Color Ink=new Color(.2f,.1f,.05f),Cream=new Color(1,.96f,.84f);
        static Sprite SpriteAt(string path) => AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().First();
        static Sprite blank;
        [MenuItem("CookAndRun/Stage1/Create Apartment Scenes")]
        public static void Build()
        {
            if(File.Exists("Assets/Scenes/Stage1_Delivery.unity"))throw new InvalidOperationException("STAGE1 씬이 이미 있습니다. 기존 Inspector 편집을 보존합니다.");
            AssetDatabase.Refresh();
            font=AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/Common/neodgm.ttf");
            blank=AssetDatabase.LoadAllAssetsAtPath("Assets/Sprites/Common/Delivery/Interaction/interaction_blank_buttons.png").OfType<Sprite>().First();
            Directory.CreateDirectory("Assets/Prefabs/Stage1");Directory.CreateDirectory("Assets/Sprites/stage1/Map");AssetDatabase.Refresh();
            string mapPath="Assets/Sprites/stage1/Map/apartment_corridor.png";
            if(!File.Exists(mapPath))File.Copy("C:/Users/user/OneDrive/바탕 화면/KakaoTalk_20261027_172334039.png",mapPath);
            AssetDatabase.ImportAsset(mapPath);
            var imp=(TextureImporter)AssetImporter.GetAtPath(mapPath);imp.textureType=TextureImporterType.Sprite;
            imp.spriteImportMode=SpriteImportMode.Single;imp.spritePixelsPerUnit=100;imp.filterMode=FilterMode.Point;imp.textureCompression=TextureImporterCompression.Uncompressed;imp.mipmapEnabled=false;imp.maxTextureSize=4096;imp.SaveAndReimport();
            EditorSceneManager.OpenScene("Assets/Scenes/Tutorial_delivery.unity");
            var tutorial=Object.FindFirstObjectByType<TutorialDeliveryController>();
            PrefabUtility.SaveAsPrefabAsset(tutorial.player.gameObject,"Assets/Prefabs/Stage1/Stage1Player.prefab");
            // 튜토리얼 음료 원본과 본편의 기존 일반 캔 레시피를 분리한다.
            var recipe=AssetDatabase.LoadAssetAtPath<TutorialDeliveryData>("Assets/Codes/BackendB/TutorialPractice.asset");
            var tutorialRecipe=tutorial.data;
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var map=Renderer("Apartment",SpriteAt(mapPath),Vector3.zero,0);
            var player=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Stage1/Stage1Player.prefab"));
            player.name="Player";player.transform.position=new Vector3(-8.8f,-.55f,0);
            var body=player.GetComponent<Rigidbody2D>();body.linearVelocity=Vector2.zero;
            var ground=new GameObject("Floor",typeof(BoxCollider2D));ground.transform.position=new Vector3(0,-1.35f,0);ground.GetComponent<BoxCollider2D>().size=new Vector2(24,.3f);
            foreach(int side in new[]{-1,1}) {var wall=new GameObject("Boundary",typeof(BoxCollider2D));wall.transform.position=new Vector3(side*10.8f,0,0);wall.GetComponent<BoxCollider2D>().size=new Vector2(.2f,10);}
            var camera=new GameObject("Main Camera",typeof(Camera),typeof(AudioListener),typeof(Stage1CameraFollow));camera.tag="MainCamera";
            var cam=camera.GetComponent<Camera>();cam.orthographic=true;cam.orthographicSize=3;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Color.black;
            camera.transform.position=new Vector3(-5,0,-10);var follow=camera.GetComponent<Stage1CameraFollow>();follow.target=player.transform;follow.map=map;
            var runtime=new GameObject("Stage1Session").AddComponent<Stage1Run>();runtime.recipeSource=recipe;runtime.tutorialSource=tutorialRecipe;
            BuildHUD(runtime);
            var world=new GameObject("Stage1Delivery").AddComponent<Stage1DeliveryController>();
            world.player=player.transform;world.playerBody=body;world.playerAnimator=player.GetComponent<Animator>();
            world.playerMovement=player.GetComponents<Behaviour>().First(b=>b.GetType().Name=="PlayerMovement");world.plainButton=blank;
            world.doors=new Transform[5];world.customers=new SpriteRenderer[3];world.doorBags=new SpriteRenderer[5];
            var signs=AssetDatabase.LoadAllAssetsAtPath("Assets/Sprites/stage1/Signs/room_numbers_101_105_v1.png").OfType<Sprite>().OrderBy(s=>s.name).ToArray();
            var bells=SpriteAt("Assets/Sprites/stage1/Doorbells/doorbell_states_v1.png");
            float[] xs={107,540,973,1407,1840};
            for(int i=0;i<5;i++) {
                float x=xs[i]/100-10.86f;
                world.doors[i]=new GameObject((101+i)+"호 현관").transform;world.doors[i].position=new Vector3(x,-.55f,0);
                var sign=Renderer((101+i)+"호 표시",signs[i],new Vector3(x,1.34f,0),4);Fit(sign,.22f);
                var bell=Renderer("초인종",bells,new Vector3(x+.78f,-.05f,0),4);Fit(bell,.21f);
                world.doorBags[i]=Renderer("문 앞 봉투",SpriteAt("Assets/Sprites/stage1/Props/food_bag_at_door_v1.png"),new Vector3(x+.52f,-1.05f,0),6);Fit(world.doorBags[i],.35f);world.doorBags[i].enabled=false;
            }
            string[] names={"grandmother","man","woman"};
            for(int i=0;i<3;i++) {
                var n=Renderer("Customer "+i,SpriteAt("Assets/Sprites/stage1/NPCs/customer_"+names[i]+"_idle_v2.png"),new Vector3(0,-.55f,0),5);
                // 기존 Sprite 피벗을 보존하고 발이 바닥에 닿도록 시각 높이를 맞춘다.
                Fit(n,1.14f);n.transform.position=new Vector3(0,-1.2f+n.sprite.pivot.y/n.sprite.pixelsPerUnit*n.transform.localScale.y,0);
                world.customers[i]=n;n.enabled=false;
            }
            var ui=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Common/Delivery/DeliveryPresentation.prefab"));
            world.view=ui.GetComponent<TutorialDeliveryView>();world.view.minimapHud=null;
            var v=world.view;v.Hide();world.receiptEntries=new Button[3];world.receiptLabels=new Text[3];
            for(int i=0;i<3;i++) {
                var entry=i==0?v.receiptEntry:Object.Instantiate(v.receiptEntry,v.receiptEntry.transform.parent);
                entry.name="OrderReceipt"+(i+1);Place((RectTransform)entry.transform,0,135-i*90,340,66);
                var text=entry.GetComponentInChildren<Text>(true);text.gameObject.SetActive(true);text.fontSize=20;text.color=Ink;
                world.receiptEntries[i]=entry;world.receiptLabels[i]=text;
            }
            world.selectedReceiptLabel=Label(ui.transform,"선택한 영수증",0,260,560,28,"",18);
            var es=new GameObject("EventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule));
            EditorSceneManager.SaveScene(scene,"Assets/Scenes/Stage1_Delivery.unity");
            runtime.practiceMode=true;
            EditorSceneManager.SaveScene(scene,"Assets/Scenes/Stage1_Delivery_Practice.unity",true);
            var scenes=EditorBuildSettings.scenes.ToList();
            foreach(var path in new[]{"Assets/Scenes/Stage1_Delivery.unity","Assets/Scenes/Stage1_Delivery_Practice.unity","Assets/Scenes/Tutorial_delivery.unity"})
                if(!scenes.Any(s=>s.path==path))scenes.Add(new EditorBuildSettingsScene(path,true));
            EditorBuildSettings.scenes=scenes.ToArray();
            AssetDatabase.SaveAssets();Debug.Log("STAGE1_SCENES_READY");RefineSaved();
        }
        /// <summary>기존 STAGE1 씬만 다듬는다. 생성 도구 재실행 없이 배치/기존 에셋 연결을 보존한다.</summary>
        public static void RefineSaved()
        {
            foreach(string path in new[]{"Assets/Scenes/Stage1_Delivery.unity","Assets/Scenes/Stage1_Delivery_Practice.unity"}) {
                var scene=EditorSceneManager.OpenScene(path);
                var h=Object.FindFirstObjectByType<Stage1HUD>();
                h.GetComponent<Canvas>().pixelPerfect=true;
                h.status.fontSize=26;h.modeLabel.fontSize=18;
                h.targetValue.rectTransform.anchoredPosition=new Vector2(130,84);
                h.revenueValue.rectTransform.anchoredPosition=new Vector2(130,15);
                h.completedValue.rectTransform.anchoredPosition=new Vector2(130,-55);
                h.resultText.rectTransform.anchoredPosition=new Vector2(0,-137);h.resultText.fontSize=18;
                h.resultText.rectTransform.sizeDelta=new Vector2(490,64);
                var cover=(RectTransform)h.resultPanel.transform.Find("원화 버튼 덮개");cover.sizeDelta=new Vector2(540,150);
                var c=Object.FindFirstObjectByType<Stage1DeliveryController>();c.view.GetComponent<Canvas>().pixelPerfect=true;
                c.player.position=new Vector3(c.player.position.x,-.65f,0);
                foreach(var door in c.doors)door.position=new Vector3(door.position.x,-.65f,0);
                foreach(var npc in c.customers)CalibrateNpc(npc);
                c.view.receiptButton.GetComponent<RectTransform>().anchoredPosition=new Vector2(18,-100);
                c.selectedReceiptLabel.rectTransform.anchoredPosition=new Vector2(0,340);
                if(c.view.transform.Find("선택 주문 배경")==null) {
                    var bg=Box(c.view.transform,"선택 주문 배경",0,340,560,36,Cream);bg.GetComponent<Image>().raycastTarget=false;
                    bg.transform.SetSiblingIndex(0);c.selectedReceiptLabel.transform.SetAsLastSibling();
                }
                cover.anchoredPosition=new Vector2(0,-220);cover.sizeDelta=new Vector2(500,95);
                Place((RectTransform)h.retry.transform,-125,-220,225,55);Place((RectTransform)h.menu.transform,125,-220,225,55);
                if(h.navigation==null) {
                    h.navigation=new GameObject("하단 이동 버튼",typeof(RectTransform));h.navigation.transform.SetParent(h.transform,false);
                    h.travel.transform.SetParent(h.navigation.transform,false);h.orders.transform.SetParent(h.navigation.transform,false);h.clear.transform.SetParent(h.navigation.transform,false);
                }
                foreach(var text in h.GetComponentsInChildren<Text>(true)) {text.resizeTextForBestFit=false;text.raycastTarget=false;}
                EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            }
            AssetDatabase.SaveAssets();Debug.Log("STAGE1_LAYOUT_REFINED");
            if(!File.Exists("Assets/Scenes/Stage1_Start.unity")) {
                EditorSceneManager.OpenScene("Assets/Scenes/Stage1_Delivery.unity");
                var run=Object.FindFirstObjectByType<Stage1Run>();
                var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
                var entry=Object.Instantiate(run.gameObject);entry.name="Stage1Session";UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(entry,scene);
                entry.AddComponent<Stage1Entry>();EditorSceneManager.SaveScene(scene,"Assets/Scenes/Stage1_Start.unity");
                var scenes=EditorBuildSettings.scenes.ToList();scenes.Add(new EditorBuildSettingsScene("Assets/Scenes/Stage1_Start.unity",true));EditorBuildSettings.scenes=scenes.ToArray();
            }
        }
        static void CalibrateNpc(SpriteRenderer npc)
        {
            var texture=new Texture2D(2,2);ImageConversion.LoadImage(texture,File.ReadAllBytes(AssetDatabase.GetAssetPath(npc.sprite.texture)));
            var pixels=texture.GetPixels32();int min=texture.height,max=0;
            for(int y=0;y<texture.height;y++)for(int x=0;x<texture.width;x++)if(pixels[y*texture.width+x].a>=64) {min=Mathf.Min(min,y);max=Mathf.Max(max,y);}
            float scale=1.143f*npc.sprite.pixelsPerUnit/(max-min+1);npc.transform.localScale=Vector3.one*scale;
            npc.transform.position=new Vector3(npc.transform.position.x,-1.2f+(npc.sprite.pivot.y-min)/npc.sprite.pixelsPerUnit*scale,0);
            Object.DestroyImmediate(texture);
        }
        static void BuildHUD(Stage1Run run)
        {
            var go=new GameObject("Stage1 Global HUD",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster),typeof(Stage1HUD));
            go.transform.SetParent(run.transform,false);go.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;go.GetComponent<Canvas>().sortingOrder=60;
            var scaler=go.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1280,900);scaler.matchWidthOrHeight=.5f;
            var h=go.GetComponent<Stage1HUD>();run.hud=h;
            var top=Box(go.transform,"영업 상태",0,404,1200,72,new Color(1,.96f,.84f,.96f));h.status=Label(top.transform,"수치",0,10,1170,30,"",23);
            h.modeLabel=Label(top.transform,"모드",0,-20,1170,22,"",16);
            h.travel=Button(go.transform,"가게/아파트",-390,-400,260,52,"가게로 돌아가기",out h.travelLabel);
            h.orders=Button(go.transform,"전체 주문",-80,-400,240,52,"전체 주문 확인",out _);
            h.clear=Button(go.transform,"클리어",220,-400,220,52,"스테이지 클리어",out _);
            h.ordersPanel=Box(go.transform,"주문 묶음",0,0,760,610,Cream);
            h.ordersText=Label(h.ordersPanel.transform,"주문 내용",0,10,710,550,"",19);h.ordersText.alignment=TextAnchor.UpperLeft;
            h.ordersClose=Button(h.ordersPanel.transform,"닫기",320,270,80,40,"닫기",out _);
            h.ordersPanel.SetActive(false);
            h.pausePanel=Box(go.transform,"일시정지",0,0,440,220,Cream);
            Label(h.pausePanel.transform,"제목",0,45,400,60,"일시정지",32);
            h.resume=Button(h.pausePanel.transform,"재개",0,-40,230,55,"계속하기",out _);h.pausePanel.SetActive(false);
            h.resultPanel=Box(go.transform,"스테이지 결과",0,0,610,620,Color.white);h.resultImage=h.resultPanel.GetComponent<Image>();h.resultImage.preserveAspect=true;
            h.passed=SpriteAt("Assets/Sprites/stage1/UI/StageResults/stage_result_pass_v1.png");h.failed=SpriteAt("Assets/Sprites/stage1/UI/StageResults/stage_result_fail_v1.png");h.resultImage.sprite=h.passed;
            h.targetValue=Label(h.resultPanel.transform,"목표 값",130,63,280,44,"",26);
            h.revenueValue=Label(h.resultPanel.transform,"수익 값",130,-5,280,44,"",26);
            h.completedValue=Label(h.resultPanel.transform,"완료 값",130,-76,280,44,"",26);
            h.resultText=Label(h.resultPanel.transform,"결과 설명",0,-158,500,72,"",19);
            Box(h.resultPanel.transform,"원화 버튼 덮개",0,-250,540,90,Cream);
            h.retry=Button(h.resultPanel.transform,"재도전",-135,-250,245,60,"재도전",out _);
            var menu=Button(h.resultPanel.transform,"메뉴",135,-250,245,60,"메뉴로",out _);
            // 저장된 UnityEvent 대신 런타임 Flow 연결은 HUD가 담당한다.
            h.menu=menu;h.resultPanel.SetActive(false);
        }
        static SpriteRenderer Renderer(string name,Sprite sprite,Vector3 position,int order)
        {var g=new GameObject(name,typeof(SpriteRenderer));g.transform.position=position;var r=g.GetComponent<SpriteRenderer>();r.sprite=sprite;r.sortingOrder=order;return r;}
        static void Fit(SpriteRenderer r,float height) {r.transform.localScale=Vector3.one*(height/r.sprite.bounds.size.y);}
        static GameObject Box(Transform parent,string name,float x,float y,float w,float h,Color color)
        {var g=new GameObject(name,typeof(RectTransform),typeof(Image));g.transform.SetParent(parent,false);Place((RectTransform)g.transform,x,y,w,h);g.GetComponent<Image>().color=color;return g;}
        static void Place(RectTransform r,float x,float y,float w,float h) {r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(w,h);}
        static Text Label(Transform p,string name,float x,float y,float w,float h,string text,int size)
        {var g=new GameObject(name,typeof(RectTransform),typeof(Text));g.transform.SetParent(p,false);Place((RectTransform)g.transform,x,y,w,h);var t=g.GetComponent<Text>();t.font=font;t.text=text;t.fontSize=size;t.alignment=TextAnchor.MiddleCenter;t.color=Ink;t.raycastTarget=false;return t;}
        static Button Button(Transform p,string name,float x,float y,float w,float h,string text,out Text label)
        {var g=Box(p,name,x,y,w,h,Color.white);var image=g.GetComponent<Image>();image.sprite=blank;image.preserveAspect=false;var b=g.AddComponent<Button>();b.targetGraphic=image;label=Label(g.transform,"글자",0,0,w-16,h-8,text,22);return b;}
    }
}

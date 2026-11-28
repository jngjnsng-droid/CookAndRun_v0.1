using System;
using System.IO;
using System.Linq;
using CookAndRun.Presentation;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>요청된 선택 씬/전역 메뉴/안내 프리팹을 저장한다. 기존 주방/배달 씬과 원본 이미지 임포트는 보존한다.</summary>
public static class StageSelectionSetup
{
    static Sprite[] atlas, movement;
    static Font font;
    static readonly Color Ink = new Color(.22f,.11f,.05f), Cream = new Color(1,.94f,.77f);
    static Sprite Part(int i) => atlas.Single(s=>s.name.EndsWith("_"+i,StringComparison.Ordinal));
    static Sprite MovePart(int i) => movement.Single(s=>s.name.EndsWith("_"+i,StringComparison.Ordinal));

    [MenuItem("CookAndRun/Stage Selection/Rebuild Requested Presentation")]
    public static void Build() { BuildInternal(false); }
    [MenuItem("CookAndRun/Tutorial/Rebuild Guidance")]
    public static void RebuildTutorial() { BuildInternal(true); }
    static void BuildInternal(bool tutorialOnly)
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Play 종료 후 실행하세요.");
        if(Enumerable.Range(0,SceneManager.sceneCount).Any(i=>SceneManager.GetSceneAt(i).isDirty)) throw new InvalidOperationException("열린 씬의 미저장 변경을 먼저 저장하세요.");
        var previous=EditorSceneManager.GetSceneManagerSetup();
        try
        {
            var paths=AssetDatabase.FindAssets("t:Texture2D",new[]{"Assets/Sprites/Stage_Select"}).Select(AssetDatabase.GUIDToAssetPath).ToArray();
            string atlasPath=paths.Single(p=>AssetDatabase.LoadAllAssetsAtPath(p).OfType<Sprite>().Count()>1);
            atlas=AssetDatabase.LoadAllAssetsAtPath(atlasPath).OfType<Sprite>().ToArray();
            var map=AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath("4232df3f09acd487497352de2af0876f")).OfType<Sprite>().Single();
            var tutorials=AssetDatabase.FindAssets("t:Texture2D",new[]{"Assets/Sprites/Tutorial"}).Select(AssetDatabase.GUIDToAssetPath).ToArray();
            string movePath=tutorials.Single(p=>p.Normalize().Contains("이동"));
            string cookPath=tutorials.Single(p=>p.Normalize().Contains("아틀라스"));
            movement=AssetDatabase.LoadAllAssetsAtPath(movePath).OfType<Sprite>().ToArray();
            font=AssetDatabase.LoadAssetAtPath<Font>("Assets/Resources/Fonts/Cafe24Ssurround-v2.0.ttf");
            if(font==null)throw new InvalidOperationException("안내 폰트가 없습니다.");
            Directory.CreateDirectory("Assets/Resources");AssetDatabase.Refresh();
            if(!tutorialOnly){BuildMap(map);BuildPause();}
            BuildTutorial(cookPath,movePath);
            AssetDatabase.SaveAssets();
        }
        finally{EditorSceneManager.RestoreSceneManagerSetup(previous);}
    }
    static void BuildMap(Sprite sprite)
    {
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var camera=new GameObject("Main Camera",typeof(Camera),typeof(AudioListener));camera.tag="MainCamera";camera.transform.position=new Vector3(0,0,-10);
        var root=CanvasRoot("StageSelectionCanvas",0);
        var selection=root.gameObject.AddComponent<StageSelectionScreen>();
        var viewport=Rect(root,"MapViewport",0,0,0,0);Stretch(viewport);viewport.gameObject.AddComponent<RectMask2D>();
        var map=Rect(viewport,"MapContent",0,0,3240,1080);map.anchorMin=map.anchorMax=map.pivot=Vector2.zero;
        var background=Picture(map,"StageMap",sprite,0,0,0,0);Stretch(background.rectTransform);background.preserveAspect=false;
        float[] xs={.078f,.25115f,.419f,.585f,.757f,.9215f};int[] parts={0,1,2,3,5,6};int[] labels={12,13,15,14,16,18};
        for(int i=0;i<=5;i++)
        {
            var badge=Picture(map,"Stage"+i+"Button",Part(parts[i]),0,0,154,154);Anchor(badge.rectTransform,new Vector2(xs[i],.41f));
            var button=badge.gameObject.AddComponent<Button>();badge.raycastTarget=true;button.targetGraphic=badge;
            UnityEventTools.AddIntPersistentListener(button.onClick,selection.SelectStage,i);
            var label=Picture(map,"Stage"+i+"Label",Part(labels[i]),0,0,240,110);Anchor(label.rectTransform,new Vector2(xs[i],.29f));
        }
        InstallTutorialClearBadge(selection,Part(27));
        var question=Picture(map,"FinalStageQuestion",Part(29),0,0,100,126);Anchor(question.rectTransform,new Vector2(.918f,.65f));
        var title=Picture(root,"StageSelectionTitle",Part(22),0,-24,390,144);Anchor(title.rectTransform,new Vector2(.5f,1));title.rectTransform.pivot=new Vector2(.5f,1);
        var shopArt=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Store/ShopMarquee.png");
        var shop=Picture(root,"ShopButton",shopArt,-30,-24,330,124);Anchor(shop.rectTransform,Vector2.one);shop.rectTransform.pivot=Vector2.one;
        var shopButton=shop.gameObject.AddComponent<Button>();shopButton.targetGraphic=shop;shop.raycastTarget=true;
        UnityEventTools.AddPersistentListener(shopButton.onClick,selection.OpenStore);
        var colors=shopButton.colors;colors.disabledColor=Color.white;shopButton.colors=colors;
        var left=Picture(root,"PanLeft",MovePart(5),28,0,90,90);Anchor(left.rectTransform,new Vector2(0,.5f));left.rectTransform.pivot=new Vector2(0,.5f);
        var right=Picture(root,"PanRight",MovePart(6),-28,0,90,90);Anchor(right.rectTransform,new Vector2(1,.5f));right.rectTransform.pivot=new Vector2(1,.5f);
        left.gameObject.SetActive(false);
        var leftButton=left.gameObject.AddComponent<Button>();leftButton.targetGraphic=left;left.raycastTarget=true;
        var rightButton=right.gameObject.AddComponent<Button>();rightButton.targetGraphic=right;right.raycastTarget=true;
        var scroll=root.gameObject.AddComponent<StageMapScroller>();scroll.viewport=viewport;scroll.map=map;scroll.left=leftButton;scroll.right=rightButton;
        UnityEventTools.AddPersistentListener(leftButton.onClick,scroll.MoveLeft);UnityEventTools.AddPersistentListener(rightButton.onClick,scroll.MoveRight);
        new GameObject("EventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule));
        EditorSceneManager.SaveScene(scene,"Assets/Scenes/Stage_Select.unity");
        StageSelectionRefinement.Configure();
    }
    // 사용자 요청 클리어 표시는 기존 아틀라스 리본을 재사용한다. 저장된 다른 배치/버튼은 보존한다.
    static void InstallTutorialClearBadge(StageSelectionScreen selection,Sprite ribbon)
    {
        var map=selection.transform.Find("MapViewport/MapContent");
        var badge=map.Find("TutorialClearBadge")?.GetComponent<Image>();
        if(badge==null)badge=Picture(map,"TutorialClearBadge",ribbon,0,0,220,84);
        badge.sprite=ribbon;badge.raycastTarget=false;
        Anchor(badge.rectTransform,new Vector2(.078f,.41f));
        badge.rectTransform.anchoredPosition=new Vector2(0,70);
        badge.rectTransform.sizeDelta=new Vector2(252,96);
        badge.rectTransform.localRotation=Quaternion.Euler(0,0,-8);
        selection.tutorialClearBadge=badge.gameObject;badge.gameObject.SetActive(false);
    }
    /// <summary>편집 담당: 기존 선택 씬에 클리어 리본 연결만 추가한다. 전체 선택 화면을 재생성하지 않는다.</summary>
    public static void AddTutorialClearBadge()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Play 종료 후 실행하세요.");
        if(Enumerable.Range(0,SceneManager.sceneCount).Any(i=>SceneManager.GetSceneAt(i).isDirty))throw new InvalidOperationException("씬을 먼저 저장하세요.");
        var previous=EditorSceneManager.GetSceneManagerSetup();
        try {
            var scene=EditorSceneManager.OpenScene("Assets/Scenes/Stage_Select.unity");
            var path=AssetDatabase.FindAssets("t:Texture2D",new[]{"Assets/Sprites/Stage_Select"}).Select(AssetDatabase.GUIDToAssetPath)
                .Single(p=>AssetDatabase.LoadAllAssetsAtPath(p).OfType<Sprite>().Count()>1);
            var ribbon=AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().Single(s=>s.name.EndsWith("_27",StringComparison.Ordinal));
            InstallTutorialClearBadge(Object.FindFirstObjectByType<StageSelectionScreen>(),ribbon);
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        } finally {
            if(previous.Any(s=>s.isLoaded && s.isActive))EditorSceneManager.RestoreSceneManagerSetup(previous);
            else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        }
    }
    static void BuildPause()
    {
        var pauseArt=AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath("d49180f21584d4addb358111e0bac07a")).OfType<Sprite>().ToArray();
        var pauseButton=pauseArt.Single(s=>s.name.EndsWith("_1",StringComparison.Ordinal));
        var root=CanvasRoot("GlobalPauseMenu",30000);var menu=root.gameObject.AddComponent<GlobalPauseMenu>();
        var panel=Rect(root,"PausePanel",0,0,0,0);Stretch(panel);menu.panel=panel.gameObject;
        var raw=Rect(panel,"BlurredBackground",0,0,0,0);Stretch(raw);menu.background=raw.gameObject.AddComponent<RawImage>();
        var tint=Box(panel,"Dim",0,0,0,0,new Color(0,0,0,.4f));Stretch(tint.rectTransform);tint.raycastTarget=false;
        var choices=Rect(panel,"Choices",0,0,540,600);menu.choices=choices.gameObject;
        var border=Box(choices,"Window",0,0,540,600,Color.white);border.sprite=pauseArt.Single(s=>s.name.EndsWith("_0",StringComparison.Ordinal));border.raycastTarget=false;
        Label(choices,"Title","일시정지",0,210,480,64,42,Cream);
        string[] names={"게임 재개","스테이지 재도전","스테이지 선택","환경설정","메인메뉴","게임 종료"};
        UnityEngine.Events.UnityAction[] actions={menu.ResumeGame,menu.RetryCurrentStage,menu.SelectStage,menu.OpenSettings,menu.MainMenu,menu.QuitGame};
        for(int i=0;i<6;i++){var b=Button(choices,"PauseChoice"+i,names[i],0,130-i*70,392,60);var picture=b.GetComponent<Image>();picture.sprite=pauseButton;picture.color=Color.white;UnityEventTools.AddPersistentListener(b.onClick,actions[i]);}
        var settings=Rect(panel,"EnvironmentSettings",0,0,620,460);menu.settingsPanel=settings.gameObject;
        Box(settings,"Window",0,0,620,460,new Color(.18f,.11f,.06f,.98f)).raycastTarget=false;
        Label(settings,"Title","환경설정",0,166,560,60,40,Cream);
        Label(settings,"VolumeLabel","전체 음량",0,80,520,50,28,Cream);
        var slider=Rect(settings,"MasterVolume",0,12,460,32).gameObject.AddComponent<Slider>();
        slider.gameObject.AddComponent<Image>().color=new Color(1,1,1,0);slider.minValue=0;slider.maxValue=1;slider.value=1;
        var track=Box(slider.transform,"Track",0,0,460,16,new Color(.36f,.24f,.12f));track.raycastTarget=false;
        var handle=Box(slider.transform,"Handle",0,0,28,42,Cream);slider.handleRect=handle.rectTransform;slider.targetGraphic=handle;
        menu.volume=slider;
        var toggle=Rect(settings,"Fullscreen",0,-70,380,44).gameObject.AddComponent<Toggle>();
        var box=Box(toggle.transform,"Box",-150,0,40,40,Cream);toggle.targetGraphic=box;
        var check=Box(box.transform,"Check",0,0,24,24,new Color(.25f,.45f,.2f));toggle.graphic=check;
        Label(toggle.transform,"Label","전체 화면",35,0,300,44,28,Cream);menu.fullscreen=toggle;
        var back=Button(settings,"BackToPause","돌아가기",0,-160,380,62);UnityEventTools.AddPersistentListener(back.onClick,menu.CloseSettings);
        menu.blurMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/Sprites/Common/Delivery/RequestBlur.mat");
        settings.gameObject.SetActive(false);panel.gameObject.SetActive(false);
        PrefabUtility.SaveAsPrefabAsset(root.gameObject,"Assets/Resources/GlobalPauseMenu.prefab");Object.DestroyImmediate(root.gameObject);
    }
    static void BuildTutorial(string cooking,string moving)
    {
        var art=AssetDatabase.LoadAssetAtPath<GuidedTutorialArt>("Assets/Resources/GuidedTutorialArt.asset");
        if(art==null){art=ScriptableObject.CreateInstance<GuidedTutorialArt>();AssetDatabase.CreateAsset(art,"Assets/Resources/GuidedTutorialArt.asset");}
        art.movementAtlas=AssetDatabase.LoadAssetAtPath<Texture2D>(moving);art.move=MovePart(0);art.run=MovePart(1);art.cookingAtlas=AssetDatabase.LoadAssetAtPath<Texture2D>(cooking);
        art.directionArrow=AssetDatabase.LoadAllAssetsAtPath(cooking).OfType<Sprite>().Single(s=>s.name.EndsWith("_7",StringComparison.Ordinal));EditorUtility.SetDirty(art);
        var root=CanvasRoot("GuidedKitchenTutorial",100);var guide=root.gameObject.AddComponent<GuidedKitchenTutorial>();guide.art=art;
        var panel=Rect(root,"TutorialGuideCard",-28,-128,520,340);Anchor(panel,new Vector2(1,1));panel.pivot=new Vector2(1,1);guide.panel=panel.gameObject;
        var backing=Box(panel,"CardBacking",0,0,0,0,new Color(0,0,0,.40f));Stretch(backing.rectTransform);backing.raycastTarget=false;
        guide.progress=Label(panel,"Progress","처음 주문을 만들어 봐요",0,-8,484,32,24,Color.white);
        Anchor(guide.progress.rectTransform,new Vector2(.5f,1));guide.progress.rectTransform.pivot=new Vector2(.5f,1);
        guide.card=Picture(panel,"InstructionArt",art.move,0,-45,500,180);Anchor(guide.card.rectTransform,new Vector2(.5f,1));guide.card.rectTransform.pivot=new Vector2(.5f,1);
        guide.instruction=Label(panel,"Instruction","",0,-236,484,94,24,Color.white);Anchor(guide.instruction.rectTransform,new Vector2(.5f,1));guide.instruction.rectTransform.pivot=new Vector2(.5f,1);
        guide.targetArrow=Picture(root,"TutorialTargetArrow",art.directionArrow,0,0,88,88);
        var targetLabel=Rect(root,"TutorialTargetLabel",0,0,360,76);guide.targetLabelPanel=targetLabel;
        Box(targetLabel,"TargetLabelBacking",0,0,360,76,new Color(0,0,0,.48f)).raycastTarget=false;
        guide.targetLabel=Label(targetLabel,"TargetAction","",0,0,340,70,24,Color.white);
        var outline=Rect(root,"TutorialFinishOutline",0,0,400,80);guide.finishOutline=outline;
        var gold=new Color(1,.85f,.05f,1);
        var top=Box(outline,"Top",0,0,0,4,gold);top.color=gold;top.raycastTarget=false;top.rectTransform.anchorMin=new Vector2(0,1);top.rectTransform.anchorMax=Vector2.one;top.rectTransform.pivot=new Vector2(.5f,1);
        var bottom=Box(outline,"Bottom",0,0,0,4,gold);bottom.color=gold;bottom.raycastTarget=false;bottom.rectTransform.anchorMin=Vector2.zero;bottom.rectTransform.anchorMax=Vector2.right;bottom.rectTransform.pivot=new Vector2(.5f,0);
        var left=Box(outline,"Left",0,0,4,0,gold);left.color=gold;left.raycastTarget=false;left.rectTransform.anchorMin=Vector2.zero;left.rectTransform.anchorMax=Vector2.up;left.rectTransform.pivot=new Vector2(0,.5f);
        var right=Box(outline,"Right",0,0,4,0,gold);right.color=gold;right.raycastTarget=false;right.rectTransform.anchorMin=Vector2.right;right.rectTransform.anchorMax=Vector2.one;right.rectTransform.pivot=new Vector2(1,.5f);
        guide.targetArrow.gameObject.SetActive(false);targetLabel.gameObject.SetActive(false);outline.gameObject.SetActive(false);panel.gameObject.SetActive(false);
        PrefabUtility.SaveAsPrefabAsset(root.gameObject,"Assets/Resources/GuidedKitchenTutorial.prefab");Object.DestroyImmediate(root.gameObject);
    }
    static RectTransform CanvasRoot(string name,int sorting)
    {
        var go=new GameObject(name,typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
        var canvas=go.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=sorting;
        var scaler=go.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
        return (RectTransform)go.transform;
    }
    static RectTransform Rect(Transform parent,string name,float x,float y,float w,float h)
    {
        var rect=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();rect.SetParent(parent,false);
        rect.anchorMin=rect.anchorMax=rect.pivot=Vector2.one*.5f;rect.anchoredPosition=new Vector2(x,y);rect.sizeDelta=new Vector2(w,h);return rect;
    }
    static void Stretch(RectTransform rect){rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;}
    static void Anchor(RectTransform rect,Vector2 anchor){rect.anchorMin=rect.anchorMax=anchor;}
    static Image Picture(Transform p,string n,Sprite s,float x,float y,float w,float h){var image=Rect(p,n,x,y,w,h).gameObject.AddComponent<Image>();image.sprite=s;image.preserveAspect=true;image.raycastTarget=false;return image;}
    static Image Box(Transform p,string n,float x,float y,float w,float h,Color color){var image=Rect(p,n,x,y,w,h).gameObject.AddComponent<Image>();image.color=color;return image;}
    static Text Label(Transform p,string n,string value,float x,float y,float w,float h,int size,Color color){var t=Rect(p,n,x,y,w,h).gameObject.AddComponent<Text>();t.text=value;t.font=font;t.fontSize=size;t.color=color;t.alignment=TextAnchor.MiddleCenter;t.raycastTarget=false;return t;}
    static Button Button(Transform p,string n,string title,float x,float y,float w,float h){var image=Box(p,n,x,y,w,h,Cream);var b=image.gameObject.AddComponent<Button>();b.targetGraphic=image;Label(b.transform,"Label",title,0,0,w,h,30,Ink);return b;}
}

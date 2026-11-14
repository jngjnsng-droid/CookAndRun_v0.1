using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace CookAndRun.Delivery.Editor
{
    /// <summary>사용자가 요청한 학교 프론트 씬/원화를 편집 시점에 저장한다. 원본 튜토리얼/Stage1 씬은 저장하지 않는다.</summary>
    public static class Stage2Setup
    {
        const string Root="Assets/Sprites/Stage2/SchoolV1/";
        static Sprite[] Import(string name,int columns=1,int rows=1)
        {
            string path=Root+name;AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var imp=(TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType=TextureImporterType.Sprite;imp.spriteImportMode=columns*rows==1?SpriteImportMode.Single:SpriteImportMode.Multiple;
            imp.alphaIsTransparency=true;imp.mipmapEnabled=false;imp.filterMode=FilterMode.Point;imp.textureCompression=TextureImporterCompression.Uncompressed;
            imp.maxTextureSize=4096;imp.isReadable=true;imp.spritePixelsPerUnit=100;imp.SaveAndReimport();
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if(columns*rows>1) {
                var factory=new SpriteDataProviderFactories();factory.Init();var provider=factory.GetSpriteEditorDataProviderFromObject(imp);provider.InitSpriteEditorDataProvider();
                var old=provider.GetSpriteRects();var cells=new SpriteRect[columns*rows];
                for(int i=0;i<cells.Length;i++) {
                    string id=i.ToString("D2")+"_pose";
                    int x0=i%columns*texture.width/columns,x1=(i%columns+1)*texture.width/columns;
                    int y0=texture.height-(i/columns+1)*texture.height/rows,y1=texture.height-i/columns*texture.height/rows;
                    cells[i]=new SpriteRect{name=id,rect=new Rect(x0,y0,x1-x0,y1-y0),alignment=SpriteAlignment.Custom,pivot=new Vector2(.5f,0),spriteID=old.FirstOrDefault(s=>s.name==id)?.spriteID??GUID.Generate()};
                }
                provider.SetSpriteRects(cells);provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(cells.Select(s=>new SpriteNameFileIdPair(s.name,s.spriteID)));
                provider.Apply();imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(s=>s.name,StringComparer.Ordinal).ToArray();
        }
        static Rect Opaque(Sprite s)
        {
            var r=s.rect;var pixels=s.texture.GetPixels32();int minX=(int)r.width,minY=(int)r.height,maxX=-1,maxY=-1;
            for(int y=0;y<(int)r.height;y++)for(int x=0;x<(int)r.width;x++)if(pixels[((int)r.y+y)*s.texture.width+(int)r.x+x].a>=192) {
                minX=Math.Min(minX,x);minY=Math.Min(minY,y);maxX=Math.Max(maxX,x);maxY=Math.Max(maxY,y);
            }
            if(maxX<0)throw new InvalidOperationException("빈 학교 프레임: "+s.name);
            return new Rect(minX,minY,maxX-minX+1,maxY-minY+1);
        }
        static void Fit(SpriteRenderer renderer,float height,float floor)
        {
            var bounds=Opaque(renderer.sprite);float scale=height*renderer.sprite.pixelsPerUnit/bounds.height;
            renderer.transform.localScale=Vector3.one*scale;
            renderer.transform.position=new Vector3(renderer.transform.position.x,floor+(renderer.sprite.pivot.y-bounds.yMin)/renderer.sprite.pixelsPerUnit*scale,0);
        }
        [MenuItem("CookAndRun/Stage2/Update Classroom Interaction Art")]
        public static void UpdateClassroomArt()
        {
            var art=AssetDatabase.LoadAssetAtPath<Stage1DeliveryArt>(Root+"SchoolDeliveryArt.asset");
            if(art==null)throw new InvalidOperationException("학교 원화 팩을 먼저 연결해 주세요.");
            var poses=Import("student_exchange_black_16.png",4,4);
            var customers=art.customers.Take(3).ToList();
            customers.Add(new Stage1DeliveryArt.Customer {
                id="student-exchange",poses=poses,opaque=poses.Select(Opaque).ToArray(),
                receivedBag=new Rect(poses[3].rect.width*.40f,poses[3].rect.height*.29f,poses[3].rect.width*.23f,poses[3].rect.height*.23f)
            });
            art.customers=customers.ToArray();art.classroomInterior=Import("classroom_interior_v2.png")[0];EditorUtility.SetDirty(art);
            const string guidePath="Assets/Resources/SchoolGuideArt.asset";
            var guide=AssetDatabase.LoadAssetAtPath<SchoolGuideArt>(guidePath);
            if(guide==null){guide=ScriptableObject.CreateInstance<SchoolGuideArt>();AssetDatabase.CreateAsset(guide,guidePath);}
            guide.classroom=art;guide.teacher=Import("teacher_fierce_walk_4.png",4)[0];guide.door=art.doors[0];
            if(guide.cash==null) {
                var texture=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/Button_UI/money_UI.png");
                guide.cash=Sprite.Create(texture,new Rect(248,214,315,280),Vector2.one*.5f,100);
                guide.cash.name="SchoolCashCoins";AssetDatabase.AddObjectToAsset(guide.cash,guide);
            }
            EditorUtility.SetDirty(guide);AssetDatabase.SaveAssets();
        }
        [MenuItem("CookAndRun/Stage2/Build School Scenes")]
        public static void Build()
        {
            AssetDatabase.Refresh();
            var map=Import("school_corridor_wide.png")[0];var teacher=Import("teacher_fierce_walk_4.png",4);
            var students=new[]{Import("student_boy_16.png",4,4),Import("student_girl_16.png",4,4),Import("student_sly_16.png",4,4)};
            var background=Import("school_open_entry_no_bell.png")[0];var doors=Import("school_door_8.png",4,2);
            string artPath=Root+"SchoolDeliveryArt.asset";
            var art=AssetDatabase.LoadAssetAtPath<Stage1DeliveryArt>(artPath);
            if(art==null) {
                art=Object.Instantiate(AssetDatabase.LoadAssetAtPath<Stage1DeliveryArt>("Assets/Sprites/stage1/DeliveryInteractionV1/Stage1DeliveryArt.asset"));
                art.name="SchoolDeliveryArt";AssetDatabase.CreateAsset(art,artPath);
            }
            art.background=background;art.doors=doors;art.doorOpaque=doors.Select(Opaque).ToArray();
            art.doorHinges=art.doorOpaque.Select(r=>new Vector2(r.xMax,r.center.y)).ToArray();art.normalizeDoorHeight=true;
            art.doorway=new Rect(-170,-284,345,572);art.npcFoot=new Vector2(0,-280);art.npcHeight=430;art.bellPoint=new Vector2(260,13);
            art.customers=students.Select((poses,i)=>new Stage1DeliveryArt.Customer {
                id=new[]{"student-boy","student-girl","student-sly"}[i],poses=poses,opaque=poses.Select(Opaque).ToArray(),
                receivedBag=new Rect(poses[3].rect.width*.40f,poses[3].rect.height*.29f,poses[3].rect.width*.23f,poses[3].rect.height*.23f)
            }).ToArray();
            EditorUtility.SetDirty(art);AssetDatabase.SaveAssets();
            UpdateClassroomArt();

            // 저장 사본에서만 재배치한다. Stage1의 원래 맵/카메라/플레이어/문/NPC는 변경하지 않는다.
            var scene=EditorSceneManager.OpenScene("Assets/Scenes/Stage1_Delivery.unity");
            var run=Object.FindFirstObjectByType<Stage1Run>();Configure(run);
            var c=Object.FindFirstObjectByType<Stage1DeliveryController>();c.acceptDoorKey=false;
            var follow=Object.FindFirstObjectByType<Stage1CameraFollow>();follow.map.sprite=map;
            follow.map.name="School Corridor";follow.map.transform.localScale=new Vector3(28f/map.bounds.size.x,1,1);
            follow.GetComponent<Camera>().orthographicSize=SchoolCorridorLayout.CameraHalfHeight;
            const float floor=-2.15f;
            c.player.localScale*=1.7f;c.player.position=new Vector3(-13f,floor+.55f*1.7f,0);
            var movement=new SerializedObject(c.playerMovement);movement.FindProperty("allowRunning").boolValue=false;movement.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(c.playerMovement);PrefabUtility.RecordPrefabInstancePropertyModifications(c.playerMovement);
            // 기존 배달 표시기는 부모 배율을 상쇄한다. 학교 물리 크기에 맞춰 보이는 키와 발 보정도 함께 확대한다.
            var playerArt=c.player.GetComponent<DeliveryCharacterPresentation>();
            playerArt.uniformWorldScale*=1.7f;playerArt.footOffset*=1.7f;
            playerArt.calibratedScales=playerArt.calibratedScales.Select(v=>v*1.7f).ToArray();
            playerArt.calibratedFeet=playerArt.calibratedFeet.Select(v=>v*1.7f).ToArray();playerArt.RefreshPresentation();
            EditorUtility.SetDirty(playerArt);PrefabUtility.RecordPrefabInstancePropertyModifications(playerArt);
            var ground=GameObject.Find("Floor");ground.transform.position=new Vector3(0,floor-.15f,0);ground.GetComponent<BoxCollider2D>().size=new Vector2(28,.3f);
            foreach(var wall in Object.FindObjectsByType<BoxCollider2D>(FindObjectsSortMode.None).Where(w=>w.name=="Boundary"))wall.transform.position=new Vector3(Mathf.Sign(wall.transform.position.x)*13.7f,0,0);
            float[] centers={.079f,.29f,.5f,.71f,.92f};
            for(int i=0;i<c.doors.Length;i++) {
                float x=(centers[i]-.5f)*28;float oldX=c.doors[i].position.x;
                c.doors[i].name=$"{101+i}호 교실";c.doors[i].position=new Vector3(x,c.player.position.y,0);
                var sign=GameObject.Find((101+i)+"호 표시");if(sign!=null){sign.transform.position=new Vector3(x,2.18f,0);sign.transform.localScale*=1.5f;
                    sign.GetComponent<SpriteRenderer>().enabled=false;}
                var classroomSign=new GameObject("ClassroomSign"+(101+i),typeof(RectTransform),typeof(Canvas));
                var signCanvas=classroomSign.GetComponent<Canvas>();signCanvas.renderMode=RenderMode.WorldSpace;signCanvas.sortingOrder=4;
                classroomSign.transform.position=new Vector3(x,2.18f,0);classroomSign.transform.localScale=Vector3.one*.01f;
                var signRect=(RectTransform)classroomSign.transform;signRect.sizeDelta=new Vector2(188,42);
                var signBackground=Box(classroomSign.transform,"Plaque",Vector2.zero,new Vector2(188,42),new Color(1,.95f,.77f));
                signBackground.AddComponent<Outline>().effectColor=new Color(.22f,.12f,.07f);
                Label(classroomSign.transform,"ClassName",SchoolOrderWording.Destination((101+i).ToString()),Vector2.zero,new Vector2(180,38),22);
                foreach(var bell in Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None).Where(r=>r.name=="초인종"&&Mathf.Abs(r.transform.position.x-(oldX+.78f))<.04f))bell.enabled=false;
                var bag=c.doorBags[i];bag.transform.position=new Vector3(x+.9f,bag.transform.position.y+floor+1.2f,0);
            }
            for(int i=0;i<c.customers.Length;i++){c.customers[i].sprite=students[i][0];Fit(c.customers[i],2.05f,floor);}
            c.customerVoices=new[]{CookAndRun.Audio.NpcVoice.Male,CookAndRun.Audio.NpcVoice.Female,CookAndRun.Audio.NpcVoice.Male};
            c.doorInteractionRadius=1.0f;c.interactionRadius=1.4f;
            var p=c.firstPerson;p.stage1Art=art;
            p.composition.Find("ApartmentEntrance").GetComponent<Image>().sprite=background;
            var clip=(RectTransform)p.composition.Find("DoorwayNpcClip");clip.sizeDelta=art.doorway.size;clip.anchoredPosition=art.doorway.center;
            ((RectTransform)clip.Find("ActorCoordinates")).anchoredPosition=-art.doorway.center;
            p.npc.sprite=students[0][0];p.door.sprite=doors[0];p.Close();
            var school=new GameObject("School Stealth").AddComponent<SchoolDeliveryController>();school.delivery=c;school.playerSprite=c.player.GetComponent<SpriteRenderer>();
            school.teacher=new GameObject("Patrol Teacher",typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();school.teacher.sprite=teacher[0];school.teacher.sortingOrder=8;Fit(school.teacher,2.25f,floor);
            school.walkFrames=teacher;school.patrolLeft=-12.5f;school.patrolRight=12.5f;school.patrolStart=8;school.speed=1.4f;school.detectionRange=2.5f;
            school.rangeGraphic=new GameObject("Teacher Detection Range",typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
            school.rangeGraphic.sprite=AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");school.rangeGraphic.drawMode=SpriteDrawMode.Sliced;school.rangeGraphic.sortingOrder=3;
            school.rangeGraphic.size=new Vector2(2.5f,1.35f);school.rangeGraphic.color=new Color(1,.35f,.08f,.18f);
            school.rangeBorder=new GameObject("Visible Detection Boundary",typeof(LineRenderer)).GetComponent<LineRenderer>();
            school.rangeBorder.positionCount=4;school.rangeBorder.loop=true;school.rangeBorder.useWorldSpace=true;
            school.rangeBorder.widthMultiplier=.055f;school.rangeBorder.sortingOrder=4;
            const string rangeMaterial=Root+"SchoolWarning.mat";
            var material=AssetDatabase.LoadAssetAtPath<Material>(rangeMaterial);
            if(material==null){material=new Material(Shader.Find("Sprites/Default"));AssetDatabase.CreateAsset(material,rangeMaterial);}
            school.rangeBorder.sharedMaterial=material;
            BuildUI(school);
            SchoolCorridorLayout.Apply(follow.map,c,school);
            EditorSceneManager.SaveScene(scene,"Assets/Scenes/Stage2_Delivery.unity");
            var starts=EditorSceneManager.OpenScene("Assets/Scenes/Stage1_Start.unity");Configure(Object.FindFirstObjectByType<Stage1Run>());
            EditorSceneManager.SaveScene(starts,"Assets/Scenes/Stage2_Start.unity");
            var scenes=EditorBuildSettings.scenes.ToList();if(!scenes.Any(s=>s.path=="Assets/Scenes/Stage2_Delivery.unity"))scenes.Add(new EditorBuildSettingsScene("Assets/Scenes/Stage2_Delivery.unity",true));
            EditorBuildSettings.scenes=scenes.ToArray();ApplySchoolSelection();AssetDatabase.SaveAssets();Debug.Log("STAGE2_SCHOOL_READY");
        }
        [MenuItem("CookAndRun/Stage2/Apply School And Housing Map Order")]
        public static void ApplySchoolSelection()
        {
            var mapArt=AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath("4232df3f09acd487497352de2af0876f")).OfType<Sprite>().Single();
            var scene=EditorSceneManager.OpenScene("Assets/Scenes/Stage_Select.unity");
            var map=GameObject.Find("MapContent").transform;
            map.Find("StageMap").GetComponent<Image>().sprite=mapArt;
            var source=map.Find("Stage2Label").GetComponent<Image>().sprite;
            var atlas=AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(source)).OfType<Sprite>().ToArray();
            for(int stage=2;stage<=3;stage++) {
                var label=map.Find("Stage"+stage+"Label").GetComponent<Image>();
                label.sprite=atlas.Single(s=>s.name.EndsWith(stage==2?"_15":"_14",StringComparison.Ordinal));
                var bounds=stage==2?new Rect(8,6,256,114):new Rect(6,7,256,114);
                float scale=244f/bounds.width;
                label.rectTransform.sizeDelta=label.sprite.rect.size*scale;
                label.rectTransform.anchoredPosition=-(bounds.center-label.sprite.rect.size*.5f)*scale;
            }
            EditorSceneManager.SaveScene(scene);
        }
        static void Configure(Stage1Run run){run.name="Stage2Session";run.stageNumber=2;run.revenueTarget=30000;run.orderReward=10000;run.practiceMode=false;}
        static void BuildUI(SchoolDeliveryController school)
        {
            var root=new GameObject("School UI",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            root.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;root.GetComponent<Canvas>().sortingOrder=55;
            var scaler=root.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1280,720);scaler.matchWidthOrHeight=.5f;
            school.hint=Label(root.transform,"SchoolHint","",new Vector2(0,-255),new Vector2(1040,48),20);
            var hintBg=school.hint.gameObject.AddComponent<Outline>();hintBg.effectColor=new Color(1,.97f,.85f);hintBg.effectDistance=new Vector2(2,-2);
            school.warning=Label(root.transform,"TeacherWarning","! 선생님이 가까워요 · 교실로 숨으세요",new Vector2(0,273),new Vector2(760,30),19);
            school.warning.color=new Color(.8f,.08f,.03f);school.warning.gameObject.AddComponent<Outline>().effectColor=new Color(1,1,.8f);
            school.hiddenMarker=Label(root.transform,"HiddenAtDoor","문 뒤에 숨는 중",Vector2.zero,new Vector2(210,40),22);
            school.hiddenMarker.color=new Color(.05f,.4f,.35f);school.hiddenMarker.gameObject.AddComponent<Outline>().effectColor=Color.white;
            school.hiddenMarker.gameObject.SetActive(false);school.warning.gameObject.SetActive(false);
            school.briefingPanel=Box(root.transform,"SchoolArrivalBriefing",Vector2.zero,new Vector2(680,370),new Color(1,.96f,.84f));
            DeliveryReadableStyle.FramePanel(school.briefingPanel);
            Label(school.briefingPanel.transform,"Title","학교에서는 선생님을 피하세요!",new Vector2(0,125),new Vector2(630,44),28);
            Label(school.briefingPanel.transform,"Instructions","복도에서는 A/D로 걷기만 할 수 있어요.\n빨간 경계에 닿기 전에 F → 교실에 숨기를 선택하세요.\n숨은 뒤에도 복도와 선생님을 그대로 볼 수 있어요.\n행동 선택 중에는 시간과 순찰이 계속됩니다.\n배달·결제 중에도 선생님은 계속 순찰해요.\n주문대로 문 앞에 놓거나 학생에게 건네주세요.",new Vector2(0,2),new Vector2(630,210),22);
            school.briefingButton=Button(school.briefingPanel.transform,"Understood","알겠어요 · 배달 시작",new Vector2(0,-130),new Vector2(330,50));
            school.briefingPanel.SetActive(false);
            school.choicePanel=Box(root.transform,"ClassroomChoice",Vector2.zero,new Vector2(450,270),new Color(1,.96f,.84f));
            DeliveryReadableStyle.FramePanel(school.choicePanel);
            school.choiceTitle=Label(school.choicePanel.transform,"Title","교실",new Vector2(0,83),new Vector2(410,38),26);
            school.deliverButton=Button(school.choicePanel.transform,"Deliver","1  문 앞에 배달하기",new Vector2(0,28),new Vector2(340,48));
            school.hideButton=Button(school.choicePanel.transform,"Hide","2  문 열고 교실에 숨기",new Vector2(0,-29),new Vector2(340,48));
            school.cancelButton=Button(school.choicePanel.transform,"Cancel","ESC  닫기",new Vector2(0,-88),new Vector2(200,40));
            school.choicePanel.SetActive(false);
            school.hidePanel=Box(root.transform,"ClassroomHidingView",new Vector2(0,-238),new Vector2(720,138),new Color(1,.96f,.84f,.96f));
            DeliveryReadableStyle.FramePanel(school.hidePanel);
            school.hiddenStatus=Label(school.hidePanel.transform,"Status","",new Vector2(0,27),new Vector2(690,64),20);
            school.exitButton=Button(school.hidePanel.transform,"Exit","F  복도로 나가기",new Vector2(0,-38),new Vector2(300,44));
            school.hidePanel.SetActive(false);
        }
        static GameObject Box(Transform parent,string name,Vector2 position,Vector2 size,Color color)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(Image));go.transform.SetParent(parent,false);
            var rect=(RectTransform)go.transform;rect.anchorMin=rect.anchorMax=rect.pivot=Vector2.one*.5f;rect.anchoredPosition=position;rect.sizeDelta=size;go.GetComponent<Image>().color=color;return go;
        }
        static Text Label(Transform parent,string name,string text,Vector2 position,Vector2 size,int fontSize)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(Text));go.transform.SetParent(parent,false);
            var rect=(RectTransform)go.transform;rect.anchoredPosition=position;rect.sizeDelta=size;
            var label=go.GetComponent<Text>();label.font=DeliveryReadableStyle.GameFont;label.text=text;label.fontSize=fontSize;label.alignment=TextAnchor.MiddleCenter;label.color=DeliveryReadableStyle.Ink;label.raycastTarget=false;return label;
        }
        static Button Button(Transform parent,string name,string text,Vector2 position,Vector2 size)
        {
            var go=Box(parent,name,position,size,Color.white);var button=go.AddComponent<Button>();Label(go.transform,"Label",text,Vector2.zero,size-new Vector2(20,8),20);DeliveryReadableStyle.SkinButton(button);return button;
        }
    }
}

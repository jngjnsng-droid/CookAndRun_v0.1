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
    /// <summary>사용자 제공 v1.1과 v4만 3번 전용 씬에 연결한다. 튜토리얼/아파트 원본은 저장하지 않는다.</summary>
    public static class Stage3DeliverySetup
    {
        const string Root="Assets/Sprites/Stage3/Delivery/";
        [Serializable] class Manifest {public Asset[] assets;}
        [Serializable] class Asset {public string file;public Frame[] frames;}
        [Serializable] class Frame {public int index;public int[] rect_unity_bottom_left;}
        static Manifest manifest;
        static Sprite[] Import(string file)
        {
            string path=Root+file;AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var imp=(TextureImporter)AssetImporter.GetAtPath(path);var item=manifest.assets.Single(a=>a.file==file);
            imp.textureType=TextureImporterType.Sprite;imp.spriteImportMode=item.frames!=null && item.frames.Length>0?SpriteImportMode.Multiple:SpriteImportMode.Single;
            imp.spritePixelsPerUnit=100;imp.filterMode=FilterMode.Point;imp.mipmapEnabled=false;imp.alphaIsTransparency=true;
            imp.textureCompression=TextureImporterCompression.Uncompressed;imp.maxTextureSize=4096;imp.isReadable=true;imp.SaveAndReimport();
            if(item.frames!=null && item.frames.Length>0) {
                var factory=new SpriteDataProviderFactories();factory.Init();var p=factory.GetSpriteEditorDataProviderFromObject(imp);p.InitSpriteEditorDataProvider();var old=p.GetSpriteRects();
                var rects=item.frames.Select(f=>{var r=f.rect_unity_bottom_left;string name=f.index.ToString("D2");return new SpriteRect{name=name,rect=new Rect(r[0],r[1],r[2],r[3]),alignment=SpriteAlignment.Custom,pivot=new Vector2(.5f,0),spriteID=old.FirstOrDefault(s=>s.name==name)?.spriteID??GUID.Generate()};}).ToArray();
                p.SetSpriteRects(rects);p.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(rects.Select(s=>new SpriteNameFileIdPair(s.name,s.spriteID)));p.Apply();imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(s=>s.name).ToArray();
        }
        static Rect Opaque(Sprite s)
        {
            var r=s.rect;var pixels=s.texture.GetPixels32();int x0=(int)r.width,y0=(int)r.height,x1=-1,y1=-1;
            for(int y=0;y<r.height;y++)for(int x=0;x<r.width;x++)if(pixels[((int)r.y+y)*s.texture.width+(int)r.x+x].a>=128){x0=Math.Min(x0,x);x1=Math.Max(x1,x);y0=Math.Min(y0,y);y1=Math.Max(y1,y);}
            return new Rect(x0,y0,x1-x0+1,y1-y0+1);
        }
        static Vector2 Feet(Sprite s)
        {
            var r=s.rect;var b=Opaque(s);var pixels=s.texture.GetPixels32();int x0=(int)r.width,x1=0;
            // 셀 전체는 보존하고 발밑의 기준점만 등록한다. 포즈별 bbox 높이로 확대하지 않는다.
            for(int y=(int)b.yMin;y<b.yMin+16;y++)for(int x=0;x<r.width;x++)if(pixels[((int)r.y+y)*s.texture.width+(int)r.x+x].a>=128){x0=Math.Min(x0,x);x1=Math.Max(x1,x);}
            return new Vector2((x0+x1)*.5f,b.yMin);
        }
        static T Save<T>(string name) where T:ScriptableObject
        {
            string path=Root+name+".asset";var asset=AssetDatabase.LoadAssetAtPath<T>(path);
            if(asset==null){asset=ScriptableObject.CreateInstance<T>();AssetDatabase.CreateAsset(asset,path);}return asset;
        }
        static Vector2 Point(float x,float y)=>new Vector2(x*1280/1672-640,360-y*720/941);
        static Rect Opening(float left,float top,float right,float bottom) {var a=Point(left,bottom);var b=Point(right,top);return new Rect(a,b-a);}
        static RectTransform Rect(string name,Transform parent)
        {var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);return r;}
        static Image Image(string name,Transform parent,Sprite sprite,Vector2 position,Vector2 size)
        {var r=Rect(name,parent);var i=r.gameObject.AddComponent<Image>();i.sprite=sprite;i.raycastTarget=false;r.anchoredPosition=position;r.sizeDelta=size;return i;}
        static DeliveryFirstPersonPresentation Presentation(TutorialDeliveryView view,Stage3DeliveryArt art)
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Stage1/Stage1FirstPersonPresentation.prefab");
            var p=Object.Instantiate(prefab,view.transform).GetComponent<DeliveryFirstPersonPresentation>();p.name="Stage3FirstPersonPresentation";
            p.stage1Art=null;p.stage3Art=art;p.motionPack=null;p.animationPack=null;p.transform.SetAsFirstSibling();
            // 기존 표시 오브젝트/공통 손/말풍선을 보존하고 3번 프로필만 연결한다.
            p.stage3Background=p.composition.Find("ApartmentEntrance").GetComponent<Image>();
            p.stage3Background.name="HouseBackground";p.stage3Background.rectTransform.sizeDelta=new Vector2(1280,720);
            p.stage3NpcClip=p.composition.Find("DoorwayNpcClip") as RectTransform;
            var gate=art.houses[4];
            foreach(bool left in new[]{true,false}) {
                var block=Rect(left?"GateLeftOcclusion":"GateRightOcclusion",p.composition);block.SetSiblingIndex(p.door.transform.GetSiblingIndex());
                block.sizeDelta=new Vector2(1280,720);
                var image=Image("ExistingWallAndFixedGate",block,gate.background,Vector2.zero,new Vector2(1280,720));
                image.gameObject.AddComponent<DeliveryGateOcclusion>().topOutline=left?
                    new[]{Point(0,449),Point(333,449),Point(333,371),Point(389,348),Point(460,371),Point(460,412),Point(514,382),Point(590,365),Point(665,363),Point(738,379),Point(813,418)}:
                    new[]{Point(1190,371),Point(1250,348),Point(1340,373),Point(1340,450),Point(1672,450)};
                if(left)p.stage3GateLeft=image;else p.stage3GateRight=image;
            }
            p.doorProjection=p.door.gameObject.AddComponent<DeliveryDoorProjection>();
            p.npc.material=art.playerHands.pixelMaterial;p.door.material=art.playerHands.pixelMaterial;
            p.door.rectTransform.anchoredPosition=Vector2.zero;p.door.rectTransform.sizeDelta=new Vector2(1280,720);
            p.Open(false);p.Close();return p;
        }
        [MenuItem("CookAndRun/Stage3/Connect Neighborhood Delivery")]
        public static void Build()
        {
            if(File.Exists("Assets/Sprites/Stage3/Delivery/V12/asset_manifest.json")){Stage3DeliveryV12Setup.Build();return;}
            if(EditorApplication.isPlaying)throw new InvalidOperationException("재생을 멈춘 후 연결하세요.");
            manifest=JsonUtility.FromJson<Manifest>(File.ReadAllText(Root+"asset_manifest.json"));
            var art=Save<Stage3DeliveryArt>("Stage3DeliveryArt");art.houses=new Stage3DeliveryArt.House[5];
            var source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Stage1/Stage1FirstPersonPresentation.prefab").GetComponent<DeliveryFirstPersonPresentation>();
            art.playerHands=source.stage1Art.playerHands;art.bag=source.stage1Art.bag;
            string[] ids={"10","12","12-2","14","16"};
            float[,] openings={{597,143,1075,780},{591,139,1065,780},{592,133,1076,784},{591,140,1070,782},{815,350,1190,810}};
            for(int i=0;i<5;i++) {
                string id=ids[i];var h=new Stage3DeliveryArt.House();art.houses[i]=h;h.address=id;
                h.background=Import("Environment/house_"+id+(i==4?"_fp_gate_base.png":"_fp_base.png"))[0];
                h.npc=Import("NPC/npc_"+id+"_delivery_20.png");h.doors=Import("Environment/"+(i==4?"gate_16":"door_"+id)+"_outward_right_4.png");
                h.feet=h.npc.Select(Feet).ToArray();h.opening=Opening(openings[i,0],openings[i,1],openings[i,2],openings[i,3]);
                h.npcOpening=i==4?new Rect(-640,h.opening.yMin,1280,360-h.opening.yMin):h.opening;
                h.closedDoor=Opaque(h.doors[0]);h.doorScale=h.opening.height/h.closedDoor.height;
                h.hinges=h.doors.Select(s=>{var b=Opaque(s);return new Vector2(b.xMax,b.yMin);}).ToArray();
                h.handles=new[]{new Vector2(i==4?215:231,i==4?340:275),Vector2.zero,Vector2.zero,new Vector2(i==4?350:390,i==4?318:260)};
                h.npcScale=i==4?1.16f:1.63f;
                h.hinge=new Vector2(h.opening.xMax,h.opening.yMin);
                // 모든 시트의 실제 열린 손잡이는 NPC 화면 오른쪽이다. 주민 전체 반전은 하지 않는다.
                h.closeWithNpcLeft=true;
                h.foot=new Vector2(h.opening.center.x+(i==4?0:28),h.opening.yMin+4);
                // 실제 8번 셀의 화면 오른쪽 손끝, 9번 셀의 당기는 손끝(좌하 픽셀).
                h.leftReach=new Vector2(i==0?244:247,i==0?124:123);
                h.leftPull=new Vector2(i==0?211:218,i==0?104:101);
                h.rightReach=new Vector2(43,110);h.rightPull=new Vector2(67,101);
                // 닫힌 문 핸들을 오른쪽 경첩의 평면 좌표로 바꿔 실제 열린 위치를 계산한다.
                var size=h.closedDoor.size*h.doorScale;var local=(h.handles[0]-h.closedDoor.min)*h.doorScale;
                float dx=local.x-size.x,angle=72*Mathf.Deg2Rad,factor=2200/(2200+dx*Mathf.Sin(angle));
                Vector2 openHandle=h.hinge+new Vector2(dx*Mathf.Cos(angle),local.y)*factor;
                h.npcScale=(openHandle.y-h.foot.y)/(h.leftReach.y-h.feet[8].y);
                h.foot.x=openHandle.x-(h.leftReach.x-h.feet[8].x)*h.npcScale;
                h.bell=Point(i==4?1275:1172,i==4?566:414);h.knock=new Vector2(h.opening.center.x,20);
                h.groundBag=new Vector2(h.opening.xMax+65,h.opening.yMin-25);
                // 19번 수령 셀의 실제 봉투. 셀 좌표/발 기준과 같은 균일 배율로 외부 봉투를 인계한다.
                h.receivedBag=new Rect(i==0?95:85,90,i==0?67:74,80);
            }
            EditorUtility.SetDirty(art);
            var data=Save<DeliveryStageData>("Stage3BasicOrders");
            var recipe=AssetDatabase.LoadAssetAtPath<TutorialDeliveryData>("Assets/Codes/BackendB/TutorialPractice.asset");
            data.orders=new DeliveryOrder[3];int[] homes={0,1,4};
            for(int i=0;i<3;i++) {
                var meal=JsonUtility.FromJson<Meal>(JsonUtility.ToJson(recipe.order.expected));foreach(var burger in meal.burgers)burger.ingredients=TutorialBurgerConvention.BasicIngredients();
                data.orders[i]=new DeliveryOrder{orderId="stage3-basic-"+i,customerId="stage3-"+ids[homes[i]],destinationId=ids[homes[i]],displayPrice=8000,expected=meal,
                    required=i==1?DeliveryAction.Door:DeliveryAction.Hand|(i==0?DeliveryAction.Knock:DeliveryAction.Bell),
                    forbidden=i==1?DeliveryAction.Bell|DeliveryAction.Knock:i==0?DeliveryAction.Bell:DeliveryAction.None,
                    requestText=i==1?"벨·노크 없이 문 앞에 놓아주세요.":i==0?"벨 대신 노크한 뒤 직접 전달해주세요.":"벨을 누르고 직접 전달해주세요."};
            }
            EditorUtility.SetDirty(data);AssetDatabase.SaveAssets();
            // 다른 씬의 실제 플레이어/공통 UI/충돌 설정을 복제한 새 씬에서만 수정한다.
            var scene=EditorSceneManager.OpenScene("Assets/Scenes/Stage1_Delivery.unity");
            EditorSceneManager.SaveScene(scene,"Assets/Scenes/Stage3_Delivery.unity",true);
            scene=EditorSceneManager.OpenScene("Assets/Scenes/Stage3_Delivery.unity");
            art=AssetDatabase.LoadAssetAtPath<Stage3DeliveryArt>(Root+"Stage3DeliveryArt.asset");
            data=AssetDatabase.LoadAssetAtPath<DeliveryStageData>(Root+"Stage3BasicOrders.asset");
            var c=Object.FindFirstObjectByType<Stage1DeliveryController>();var run=Object.FindFirstObjectByType<Stage1Run>();run.stageData=data;run.practiceMode=false;
            var map=scene.GetRootGameObjects().Single(g=>g.name=="Apartment").GetComponent<SpriteRenderer>();
            const string mapPath="Assets/Sprites/Stage3/Map/neighborhood_v4.png";AssetDatabase.ImportAsset(mapPath);
            var imp=(TextureImporter)AssetImporter.GetAtPath(mapPath);imp.textureType=TextureImporterType.Sprite;imp.spriteImportMode=SpriteImportMode.Single;imp.spritePixelsPerUnit=100;imp.filterMode=FilterMode.Point;imp.mipmapEnabled=false;imp.textureCompression=TextureImporterCompression.Uncompressed;imp.maxTextureSize=4096;imp.SaveAndReimport();
            map.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(mapPath);map.name="NeighborhoodV4";map.transform.localScale=Vector3.one*1.25f;
            // 원본 2172x724. 보도 윗면(y=555)을 기존 플레이어 발(-1.2)과 맞춘다. 맵/집의 X/Y 비율은 같다.
            map.transform.position=new Vector3(0,-1.2f-(362-555)*.0125f,0);
            float[] xs={300,656,1313,1642,1960};
            for(int i=0;i<5;i++) {
                c.doors[i].name=ids[i]+"번지";c.doors[i].position=new Vector3((xs[i]-1086)*.0125f,c.player.position.y,0);
                c.doorBags[i].transform.position=new Vector3(c.doors[i].position.x+.55f,c.doorBags[i].transform.position.y,0);
                // 아파트의 번호판·벨은 통합 PNG 위에 중복 표시하지 않는다.
            }
            foreach(var r in scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<SpriteRenderer>(true)))
                if(r!=map && r!=c.player.GetComponent<SpriteRenderer>() && !c.player.GetComponentsInChildren<SpriteRenderer>(true).Contains(r) && !c.doorBags.Contains(r) && !c.customers.Contains(r))r.gameObject.SetActive(false);
            var old=c.customers;c.customers=new SpriteRenderer[5];
            for(int i=0;i<5;i++){var go=new GameObject("Resident "+ids[i]);var renderer=go.AddComponent<SpriteRenderer>();renderer.sprite=art.houses[i].npc[0];renderer.enabled=false;c.customers[i]=renderer;}
            foreach(var r in old)Object.DestroyImmediate(r.gameObject);
            c.customerVoices=new[]{CookAndRun.Audio.NpcVoice.Female,CookAndRun.Audio.NpcVoice.Male,CookAndRun.Audio.NpcVoice.Female,CookAndRun.Audio.NpcVoice.Male,CookAndRun.Audio.NpcVoice.Male};
            c.player.position=new Vector3(c.doors[0].position.x-1.4f,c.player.position.y,0);
            foreach(var col in scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<BoxCollider2D>(true))) {
                if(col.name=="Floor"){col.transform.position=new Vector3(0,-1.35f,0);col.size=new Vector2(map.bounds.size.x,.3f);}
                else if(col.name=="Boundary")col.transform.position=new Vector3(Mathf.Sign(col.transform.position.x)*(map.bounds.extents.x-.15f),0,0);
            }
            var camera=Object.FindFirstObjectByType<Stage1CameraFollow>();camera.map=map;
            art=AssetDatabase.LoadAssetAtPath<Stage3DeliveryArt>(Root+"Stage3DeliveryArt.asset");
            if(c.firstPerson!=null)Object.DestroyImmediate(c.firstPerson.gameObject);
            c.firstPerson=Presentation(c.view,art);c.view.firstPerson=c.firstPerson;
            var bellFrames=art.playerHands.cutscenePack.bellStates;
            c.firstPerson.stage3Bell=Image("SharedBell",c.firstPerson.composition,bellFrames[0],Vector2.zero,new Vector2(28,56));
            c.firstPerson.stage3BellFrames=bellFrames;
            var mini=Object.FindFirstObjectByType<DeliveryMinimap>();
            if(mini==null) {
                var tutorialScene=EditorSceneManager.OpenScene("Assets/Scenes/Tutorial_delivery.unity",OpenSceneMode.Additive);
                var original=Object.FindObjectsByType<DeliveryMinimap>(FindObjectsSortMode.None).First();
                mini=Object.Instantiate(original.gameObject,c.view.transform).GetComponent<DeliveryMinimap>();
                EditorSceneManager.CloseScene(tutorialScene,true);
            }
            mini.mapSource=map;mini.player=c.player;mini.destination=c.doors[0];mini.delivery=null;mini.stageDelivery=c;mini.normalizedRegion=new Rect(0,0,1,1);mini.canvas=c.view.GetComponent<Canvas>();mini.deliveryWindow=c.view.window.transform as RectTransform;
            c.view.minimapHud=mini.panel;var title=mini.GetComponentsInChildren<Text>(true).FirstOrDefault(t=>t.name=="Title");if(title!=null)title.text="현재 장소 · 주택가";
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            // 준비 안내 씬의 원본 Canvas는 보존하고 비활성화한다. 새 회차 연결만 추가한다.
            var entryScene=EditorSceneManager.OpenScene("Assets/Scenes/Stage3_Start.unity");
            foreach(var canvas in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))canvas.gameObject.SetActive(false);
            var existing=Object.FindFirstObjectByType<Stage3Entry>();if(existing!=null)Object.DestroyImmediate(existing.gameObject);
            var deliveryScene=EditorSceneManager.OpenScene("Assets/Scenes/Stage3_Delivery.unity",OpenSceneMode.Additive);
            var entry=Object.Instantiate(Object.FindFirstObjectByType<Stage1Run>().gameObject);entry.name="Stage3Session";UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(entry,entryScene);entry.AddComponent<Stage3Entry>();
            EditorSceneManager.CloseScene(deliveryScene,true);EditorSceneManager.MarkSceneDirty(entryScene);EditorSceneManager.SaveScene(entryScene);
            var list=EditorBuildSettings.scenes.ToList();if(!list.Any(s=>s.path=="Assets/Scenes/Stage3_Delivery.unity"))list.Add(new EditorBuildSettingsScene("Assets/Scenes/Stage3_Delivery.unity",true));EditorBuildSettings.scenes=list.ToArray();
            AssetDatabase.SaveAssets();Debug.Log("STAGE3_DELIVERY_CONNECTED");
        }
        /// <summary>프론트 검토 도구: 저장된 10/16번 합성 두 장만 git 제외 UserSettings에 렌더한다. 씬/판정/원본을 저장 변경하지 않는다.</summary>
        public static void RenderReviews()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Stage3_Delivery.unity");
            var c=Object.FindFirstObjectByType<Stage1DeliveryController>();var camera=Camera.main;
            foreach(var canvas in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))canvas.enabled=canvas==c.view.GetComponent<Canvas>();
            var root=c.view.GetComponent<Canvas>();var scaler=root.GetComponent<CanvasScaler>();if(scaler!=null)scaler.enabled=false;
            root.renderMode=RenderMode.ScreenSpaceCamera;root.worldCamera=camera;root.planeDistance=1;root.scaleFactor=1;
            var target=new RenderTexture(1280,720,24);camera.targetTexture=target;
            Directory.CreateDirectory("UserSettings/Stage3Review");
            foreach(int house in new[]{0,4}) {
                c.firstPerson.SelectStage3House(house);c.firstPerson.Open(true);Canvas.ForceUpdateCanvases();
                c.firstPerson.SendMessage("LateUpdate");Canvas.ForceUpdateCanvases();c.firstPerson.SendMessage("LateUpdate");Canvas.ForceUpdateCanvases();camera.Render();
                RenderTexture.active=target;var image=new Texture2D(1280,720,TextureFormat.RGB24,false);
                image.ReadPixels(new UnityEngine.Rect(0,0,1280,720),0,0);image.Apply();
                File.WriteAllBytes("UserSettings/Stage3Review/Stage3-"+(house==0?"10":"16")+".png",image.EncodeToPNG());Object.DestroyImmediate(image);c.firstPerson.Close();
            }
            RenderTexture.active=null;camera.targetTexture=null;Object.DestroyImmediate(target);
            Debug.Log("STAGE3_TWO_REVIEWS_RENDERED");
        }
    }
}

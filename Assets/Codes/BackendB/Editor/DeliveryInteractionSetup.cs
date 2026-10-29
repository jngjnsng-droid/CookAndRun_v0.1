using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace CookAndRun.Delivery.Editor
{
    /// <summary>상호작용 1단계 에셋을 편집 시점에 임포트/분할하고 기존 메뉴·HUD에 연결한다. 런타임 생성 없음.</summary>
    public static class DeliveryInteractionSetup
    {
        const string Folder = "Assets/Sprites/Common/Delivery/Interaction";
        const string Source = "C:/Users/김재우/Desktop/소설기 프로젝트/에셋/상호작용_1단계";
        static Font font;
        static readonly Color Ink = new Color(.20f,.095f,.055f);
        static void EnsureFolder(string path) { if(AssetDatabase.IsValidFolder(path)) return; int i=path.LastIndexOf('/'); EnsureFolder(path.Substring(0,i)); AssetDatabase.CreateFolder(path.Substring(0,i),path.Substring(i+1)); }

        [MenuItem("CookAndRun/Delivery/Save Interaction Menu")]
        public static void Build()
        {
            EnsureFolder(Folder);
            foreach(string name in new[]{"interaction_action_buttons.png","interaction_keycaps_check.png","icon_action_knock.png","icon_action_doorbell.png","icon_action_leave_at_door.png"}) {
                string target=Folder+"/"+name;
                if(!File.Exists(target)) File.Copy(Source+"/"+name,target);
                else if(!File.ReadAllBytes(target).SequenceEqual(File.ReadAllBytes(Source+"/"+name))) throw new InvalidOperationException("기존 에셋은 덮어쓰지 않습니다: "+target);
                AssetDatabase.ImportAsset(target,ImportAssetOptions.ForceSynchronousImport);
            }
            var buttons=Load("interaction_action_buttons.png");
            var buttonRects=new Rect[9]; var buttonNames=new string[9];
            // 실제 2172×724 이미지: 각 탐색 영역에서 알파 경계로 여백을 제거한다. 724/3 균등 높이를 Sprite로 사용하지 않는다.
            for(int row=0;row<3;row++) for(int col=0;col<3;col++) {
                int index=row*3+col;
                buttonRects[index]=Bounds(buttons,new RectInt(col*724,724-(row+1)*241,724,241));
                buttonNames[index]=new[]{"Knock","Bell","Door"}[row]+new[]{"Normal","Highlight","Pressed"}[col];
            }
            Import("interaction_action_buttons.png",buttonRects,buttonNames);
            var keys=Load("interaction_keycaps_check.png");
            // Esc는 다른 키보다 넓다. 그림 본체의 실제 경계를 각각 지정하고, 그 안에서 알파 경계를 확인한다.
            var keyWindows=new[]{new RectInt(72,570,336,354),new RectInt(598,570,342,354),new RectInt(1128,570,342,354),
                new RectInt(72,88,340,354),new RectInt(512,86,542,354),new RectInt(1180,120,270,278)};
            Import("interaction_keycaps_check.png",keyWindows.Select(r=>Bounds(keys,r)).ToArray(),new[]{"Key1","Key2","Key3","KeyF","KeyEsc","CheckBadge"});
            foreach(string name in new[]{"icon_action_knock.png","icon_action_doorbell.png","icon_action_leave_at_door.png"}) {
                var image=Load(name); Import(name,new[]{Bounds(image,new RectInt(0,0,image.width,image.height))},new[]{Path.GetFileNameWithoutExtension(name)}); Object.DestroyImmediate(image);
            }
            // 기존 노란 빈 버튼은 이번 크림/붉은 모서리 시안과 달라, 새 시트의 빈 테두리만 최소 보조 시트로 만든다.
            // 텍스트/아이콘을 늘리거나 지우지 않고 원본은 보존한다. 내용이 없는 가장자리 열로 중앙만 채운다.
            MakeBlankButtons(buttons,buttonRects);
            Object.DestroyImmediate(buttons); Object.DestroyImmediate(keys);
            var scene=EditorSceneManager.OpenScene("Assets/Scenes/Tutorial_delivery.unity");
            var c=Object.FindFirstObjectByType<TutorialDeliveryController>(); var v=c.view;
            font=v.title.font;
            var normal=Sprite("interaction_blank_buttons.png","BlankNormal");
            var highlight=Sprite("interaction_blank_buttons.png","BlankHighlight");
            var pressed=Sprite("interaction_blank_buttons.png","BlankPressed");
            var menu=(RectTransform)v.actionArea.transform;
            menu.sizeDelta=new Vector2(340,278); menu.localScale=Vector3.one;
            var panel=v.actionArea.GetComponent<Image>();panel.enabled=false;panel.raycastTarget=false;
            v.menuStatus.gameObject.SetActive(false);
            Configure(v.actionButtons[1],v.actionLabels[1],"노크하기",Sprite("icon_action_knock.png"),1,88,normal,highlight,pressed);
            Configure(v.actionButtons[0],v.actionLabels[0],"벨 누르기",Sprite("icon_action_doorbell.png"),2,12,normal,highlight,pressed);
            Configure(v.actionButtons[2],v.actionLabels[2],"문 앞에 두기",Sprite("icon_action_leave_at_door.png"),3,-64,normal,highlight,pressed);
            Configure(v.actionButtons[3],v.actionLabels[3],"직접 전달",v.art.actions[3],2,12,normal,highlight,pressed);
            Configure(v.talkButton,v.talkButton.GetComponentInChildren<Text>(true),"말 걸기",v.art.receipt,1,88,normal,highlight,pressed);
            foreach(var image in v.actionSelections) {image.enabled=false;image.raycastTarget=false;image.gameObject.SetActive(false);}
            var close=v.menuClose; Place((RectTransform)close.transform,16,-126,144,32);
            var closeImage=close.GetComponent<Image>();closeImage.sprite=null;closeImage.color=Color.clear;closeImage.raycastTarget=true;
            close.transition=Selectable.Transition.None;close.navigation=new Navigation {mode=Navigation.Mode.None};
            var closeText=close.GetComponentInChildren<Text>(true);Style(closeText,"닫기",21); Place(closeText.rectTransform,29,0,82,32);
            var closeOutline=closeText.gameObject.AddComponent<Outline>();closeOutline.effectColor=new Color(1,.97f,.87f);closeOutline.effectDistance=new Vector2(1,-1);
            var esc=Image("EscKeycap",close.transform,Sprite("interaction_keycaps_check.png","KeyEsc"));Place(esc.rectTransform,-47,0,52,32);
            // F 안내도 새 키캡을 사용하며 이미지에 이미 있는 F 문자는 텍스트로 겹쳐 쓰지 않는다.
            foreach(var image in v.prompt.GetComponentsInChildren<Image>(true)) {image.enabled=false;image.raycastTarget=false;}
            foreach(var text in v.prompt.GetComponentsInChildren<Text>(true)) text.gameObject.SetActive(false);
            var f=Image("InteractionFKey",v.prompt.transform,Sprite("interaction_keycaps_check.png","KeyF"));Place(f.rectTransform,-91,0,36,38);
            var hint=Text("InteractionHint",v.prompt.transform,"상호작용",23);Place(hint.rectTransform,12,0,150,40);
            var hintOutline=hint.GetComponent<Outline>()??hint.gameObject.AddComponent<Outline>();hintOutline.effectColor=new Color(1,.97f,.88f);hintOutline.effectDistance=new Vector2(1,-1);
            Hud(v,normal);
            // 튜토리얼 카메라의 화면상 추적 위치만 조절한다. Player 크기/속도/Collider/맵 원본은 보존한다.
            foreach(var behaviour in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
                if(behaviour.GetType().Name=="CinemachinePositionComposer") {
                    var serialized=new SerializedObject(behaviour);var screen=serialized.FindProperty("Composition.ScreenPosition");
                    screen.vector2Value=new Vector2(-.12f,0);serialized.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(behaviour);
                }
            EditorUtility.SetDirty(c);EditorUtility.SetDirty(v);
            v.actionArea.SetActive(false);v.prompt.SetActive(false);v.window.SetActive(false);v.receiptPanel.SetActive(false);v.tooltip.SetActive(false);
            var copy=Object.Instantiate(v.gameObject);copy.name="DeliveryPresentation";
            var map=copy.GetComponentInChildren<DeliveryMinimap>(true);if(map!=null)Object.DestroyImmediate(map.gameObject);
            copy.GetComponent<TutorialDeliveryView>().minimapHud=null;
            PrefabUtility.SaveAsPrefabAsset(copy,"Assets/Prefabs/Common/Delivery/DeliveryPresentation.prefab");Object.DestroyImmediate(copy);
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
            Debug.Log("INTERACTION_MENU_SAVED: 1=노크 / 2=벨 / 3=문앞; 밖=말걸기 / 직접전달 / 문앞");
        }
        static void Hud(TutorialDeliveryView v,Sprite background)
        {
            var button=v.receiptButton;var r=(RectTransform)button.transform;Place(r,18,-16,215,60);r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(18,-16);
            button.GetComponent<Image>().sprite=background;button.GetComponent<Image>().type=UnityEngine.UI.Image.Type.Simple;button.GetComponent<Image>().preserveAspect=true;
            button.transition=Selectable.Transition.ColorTint;
            var icon=button.transform.Find("ReceiptIcon").GetComponent<Image>();icon.enabled=true;icon.raycastTarget=false;Place(icon.rectTransform,-77,0,31,43);
            v.receiptHudLabel=button.GetComponentsInChildren<Text>(true).First(t=>t.name!="OrderBadgeLabel");Style(v.receiptHudLabel,"영수증",25);Place(v.receiptHudLabel.rectTransform,8,0,132,48);
            var badge=Image("OrderBadge",button.transform,null);badge.color=new Color(.69f,.12f,.075f);Place(badge.rectTransform,91,24,30,30);
            v.receiptOrderBadge=Text("OrderBadgeLabel",badge.transform,"1",21);v.receiptOrderBadge.color=Color.white;Place(v.receiptOrderBadge.rectTransform,0,0,30,30);
            var map=Object.FindFirstObjectByType<DeliveryMinimap>();v.minimapHud=map.panel;
            map.panel.sizeDelta=new Vector2(246,136);map.panel.anchoredPosition=new Vector2(-16,-16);
            map.panel.GetComponent<Image>().color=Ink;
            var inner=map.panel.Find("CreamInset").GetComponent<RectTransform>();inner.sizeDelta=new Vector2(238,128);inner.GetComponent<Image>().color=new Color(1,.96f,.85f);
            inner.Find("Title").gameObject.SetActive(false);map.mapDisplaySize=new Vector2(220,78);map.mapImage.rectTransform.anchoredPosition=new Vector2(0,12);
            var playerLegend=inner.Find("PlayerLegend").GetComponent<Text>();playerLegend.fontSize=13;Place(playerLegend.rectTransform,-72,-47,70,24);
            map.destinationLegend.fontSize=13;Place(map.destinationLegend.rectTransform,39,-47,155,24);
            map.Refresh();EditorUtility.SetDirty(map);
        }
        static void Configure(Button button,Text label,string value,Sprite icon,int key,float y,Sprite normal,Sprite highlight,Sprite pressed)
        {
            Place((RectTransform)button.transform,20,y,266,70);
            var image=button.GetComponent<Image>();image.enabled=true;image.color=Color.white;image.sprite=normal;image.type=UnityEngine.UI.Image.Type.Simple;image.preserveAspect=true;image.raycastTarget=true;
            button.targetGraphic=image;button.transition=Selectable.Transition.SpriteSwap;
            button.spriteState=new SpriteState {highlightedSprite=highlight,selectedSprite=highlight,pressedSprite=pressed,disabledSprite=normal};
            button.navigation=new Navigation {mode=Navigation.Mode.None};
            // 参考 시안의 약 60 Canvas 단위 아이콘에서 15% 축소. 글자/키캡은 별도 크기다.
            var action=Image("ActionIcon",button.transform,icon);Place(action.rectTransform,-94,0,51,51);
            if(button.transform.Find("TalkIcon") is Transform old) old.gameObject.SetActive(false);
            Style(label,value,24);label.gameObject.SetActive(true);Place(label.rectTransform,29,0,182,60);
            var keycap=Image("NumberKeycap",button.transform,Sprite("interaction_keycaps_check.png","Key"+key));Place(keycap.rectTransform,-172,0,44,48);
        }
        static void Style(Text text,string value,int size) {text.font=font;text.text=value;text.fontSize=size;text.fontStyle=FontStyle.Bold;text.color=Ink;text.alignment=TextAnchor.MiddleCenter;text.raycastTarget=false;text.resizeTextForBestFit=false;var outline=text.GetComponent<Outline>();if(outline!=null)Object.DestroyImmediate(outline);}
        static void Place(RectTransform r,float x,float y,float w,float h) {r.anchorMin=r.anchorMax=r.pivot=Vector2.one*.5f;r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(w,h);r.localScale=Vector3.one;}
        static Image Image(string name,Transform parent,Sprite sprite) {var child=parent.Find(name);var g=child==null?new GameObject(name,typeof(RectTransform),typeof(Image)):child.gameObject;if(child==null)g.transform.SetParent(parent,false);var image=g.GetComponent<Image>();image.enabled=true;image.sprite=sprite;image.color=Color.white;image.type=UnityEngine.UI.Image.Type.Simple;image.preserveAspect=true;image.raycastTarget=false;return image;}
        static Text Text(string name,Transform parent,string value,int size) {var child=parent.Find(name);var g=child==null?new GameObject(name,typeof(RectTransform),typeof(Text)):child.gameObject;if(child==null)g.transform.SetParent(parent,false);g.SetActive(true);var text=g.GetComponent<Text>();Style(text,value,size);return text;}
        static Texture2D Load(string name) {var texture=new Texture2D(2,2);ImageConversion.LoadImage(texture,File.ReadAllBytes(Folder+"/"+name));return texture;}
        static Sprite Sprite(string name,string sub=null) => AssetDatabase.LoadAllAssetsAtPath(Folder+"/"+name).OfType<Sprite>().First(s=>sub==null||s.name==sub);
        static Rect Bounds(Texture2D t,RectInt area)
        {
            int xMin=t.width,yMin=t.height,xMax=-1,yMax=-1;
            for(int y=Mathf.Max(0,area.yMin);y<Mathf.Min(t.height,area.yMax);y++) for(int x=Mathf.Max(0,area.xMin);x<Mathf.Min(t.width,area.xMax);x++) if(t.GetPixel(x,y).a>.6f) {xMin=Mathf.Min(xMin,x);yMin=Mathf.Min(yMin,y);xMax=Mathf.Max(xMax,x);yMax=Mathf.Max(yMax,y);}
            if(xMax<xMin)throw new InvalidOperationException("Sprite 그림 경계 누락");
            var r=Rect.MinMaxRect(Mathf.Max(area.xMin,xMin-2),Mathf.Max(area.yMin,yMin-2),Mathf.Min(area.xMax,xMax+3),Mathf.Min(area.yMax,yMax+3));Debug.Log("INTERACTION_SLICE "+r);return r;
        }
        static void Import(string name,Rect[] rects,string[] names,Vector4 border=default)
        {
            string path=Folder+"/"+name;var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Multiple;importer.filterMode=FilterMode.Point;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.maxTextureSize=4096;importer.mipmapEnabled=false;importer.alphaIsTransparency=true;
            #pragma warning disable 618
            importer.spritesheet=rects.Select((r,i)=>new SpriteMetaData {name=names[i],rect=r,pivot=Vector2.one*.5f,alignment=0,border=border}).ToArray();
            #pragma warning restore 618
            importer.SaveAndReimport();
        }
        static void MakeBlankButtons(Texture2D sheet,Rect[] rects)
        {
            const int width=680,height=196;var texture=new Texture2D(width*3,height,TextureFormat.RGBA32,false);
            var clear=new Color[texture.width*texture.height];texture.SetPixels(clear);
            for(int state=0;state<3;state++) {
                var r=rects[state];int w=(int)r.width,h=(int)r.height;
                for(int y=0;y<h;y++)for(int x=0;x<w;x++) {
                    int sample=x>44 && x<w-44?60:x;
                    texture.SetPixel(state*width+x,y,sheet.GetPixel((int)r.x+sample,(int)r.y+y));
                }
            }
            texture.Apply();string path=Folder+"/interaction_blank_buttons.png";
            var bytes=texture.EncodeToPNG();if(!File.Exists(path) || !File.ReadAllBytes(path).SequenceEqual(bytes))File.WriteAllBytes(path,bytes);
            Object.DestroyImmediate(texture);AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            Import("interaction_blank_buttons.png",new[]{new Rect(0,0,rects[0].width,rects[0].height),new Rect(width,0,rects[1].width,rects[1].height),new Rect(width*2,0,rects[2].width,rects[2].height)},new[]{"BlankNormal","BlankHighlight","BlankPressed"},new Vector4(44,28,44,28));
        }
    }
}

using System.Collections.Generic;
using CookAndRun.Progression;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CookAndRun.Feedback
{
    /// <summary>프론트 전용 짧은 픽셀 효과. 입력/판정/재화와 원본 이미지의 위치/배율은 변경하지 않는다. 포장 중 도착 칸의 중복 그림만 잠시 숨긴다.</summary>
    [DefaultExecutionOrder(10000)]
    public sealed class GameFeedback : MonoBehaviour
    {
        static GameFeedback instance;
        Canvas canvas;
        internal RectTransform root;
        readonly List<FeedbackItem> items=new List<FeedbackItem>();
        readonly List<PackingFeedback> packets=new List<PackingFeedback>();
        /// <summary>표시 담당의 공통 완료/선택 강조색. 게임 판정에 사용하지 않는다.</summary>
        public static readonly Color Gold=new Color(1,.78f,.22f);
        /// <summary>표현 담당이 읽는 초 단위 효과 시간. 포장창에서는 진행하고 시스템 메뉴/실제 일시정지에서는 멈춘다.</summary>
        public static float Delta => GameplayLoadingBridge.IsSystemMenuOpen ||
            (GameFlowController.Instance!=null && GameFlowController.Instance.Session.IsPaused) ? 0 : Time.unscaledDeltaTime;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset(){instance=null;}
        static GameFeedback Ensure()
        {
            if(!Application.isPlaying)return null;
            if(instance==null)instance=new GameObject("Gameplay feedback").AddComponent<GameFeedback>();
            return instance;
        }
        void Awake()
        {
            instance=this;DontDestroyOnLoad(gameObject);
            var go=new GameObject("FeedbackCanvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));
            go.transform.SetParent(transform,false);root=(RectTransform)go.transform;
            canvas=go.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=900;
            var scaler=go.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1280,720);scaler.matchWidthOrHeight=.5f;
            // GraphicRaycaster를 붙이지 않는다. 모든 Graphic도 raycastTarget=false다.
            SceneManager.sceneLoaded+=Loaded;
        }
        void Update(){canvas.enabled=!GameplayLoadingBridge.IsSystemMenuOpen;}
        void LateUpdate()
        {
            // HUD가 Update에서 잠시 숨겼다가 LateUpdate에서 배치하는 경우도 최종 표시 상태를 기준으로 판단한다.
            foreach(var item in items)if(item!=null)item.Advance();
            foreach(var packet in packets)if(packet!=null)packet.Advance();
            RefreshLayout();
        }
        /// <summary>표시/렌더 검증 담당: HUD 배치·해상도 변경 뒤 위치만 다시 맞춘다. 효과 시간/음식/재화는 진행하지 않는다.</summary>
        public void RefreshLayout()
        {
            foreach(var item in items)if(item!=null)item.RefreshLayout();
            packets.RemoveAll(x=>x==null);
            foreach(var packet in packets)packet.RefreshLayout();
        }
        void Loaded(Scene scene,LoadSceneMode mode)
        {ClearTransient();}
        /// <summary>표현 담당: 새 회차/씬 진입 때 이전 효과만 정리한다. 확정된 음식/봉투/재화는 바꾸지 않는다.</summary>
        public static void ClearTransient()
        {
            if(instance==null)return;
            foreach(Transform child in instance.root)Destroy(child.gameObject);
            instance.items.Clear();instance.packets.Clear();
        }
        void OnDestroy(){SceneManager.sceneLoaded-=Loaded;if(instance==this)instance=null;}
        FeedbackItem New(float seconds)
        {
            items.RemoveAll(x=>x==null);
            if(items.Count>=64){Destroy(items[0].gameObject);items.RemoveAt(0);}
            var go=new GameObject("Feedback",typeof(RectTransform));go.transform.SetParent(root,false);
            var item=go.AddComponent<FeedbackItem>();item.host=this;item.duration=seconds;items.Add(item);return item;
        }
        internal Vector2 ScreenPoint(Vector2 point)
        {RectTransformUtility.ScreenPointToLocalPointInRectangle(root,point,canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera,out var local);return local;}
        internal Vector2 WorldPoint(Vector3 point)
        {return Camera.main!=null?ScreenPoint(Camera.main.WorldToScreenPoint(point)):Vector2.zero;}
        internal Vector2 UiPoint(RectTransform target)
        {
            var c=target.GetComponentInParent<Canvas>();var camera=c!=null&&c.renderMode!=RenderMode.ScreenSpaceOverlay?c.worldCamera:null;
            return ScreenPoint(RectTransformUtility.WorldToScreenPoint(camera,target.TransformPoint(target.rect.center)));
        }
        internal Vector2 UiSize(RectTransform target)
        {
            var corners=new Vector3[4];target.GetWorldCorners(corners);var c=target.GetComponentInParent<Canvas>();
            var camera=c!=null&&c.renderMode!=RenderMode.ScreenSpaceOverlay?c.worldCamera:null;
            return ScreenPoint(RectTransformUtility.WorldToScreenPoint(camera,corners[2]))-ScreenPoint(RectTransformUtility.WorldToScreenPoint(camera,corners[0]));
        }
        /// <summary>표시 담당: 실제 성공 뒤 대상 UI 테두리를 잠깐 강조한다. 새 화면의 상태 복원에서는 호출하지 않는다.</summary>
        public static void Pulse(RectTransform target,Color? color=null)
        {
            var h=Ensure();if(h==null||target==null)return;
            var item=h.New(.38f);item.target=target;item.hadTarget=true;item.Make(FeedbackShape.Frame,color??Gold);
        }
        /// <summary>표시 담당: 실제 완료/반응 순간 UI 주변의 별 또는 분노 표시. success는 확정 결과, above는 대상 위쪽 표시,
        /// offset은 1280×720 기준 Canvas 단위 보정이며 모두 표시만 변경한다.</summary>
        public static void Celebrate(RectTransform target,bool success=true,bool above=false,Vector2 offset=default)
        {
            var h=Ensure();if(h==null||target==null)return;
            var item=h.New(.65f);item.target=target;item.hadTarget=true;item.above=above;item.offset=offset;item.Make(success?FeedbackShape.Stars:FeedbackShape.Anger,success?Gold:new Color(.94f,.25f,.14f));
        }
        /// <summary>조리/이동 표시 담당: 월드 위치의 작은 픽셀 효과. dark=true는 연기/먼지, owner 비활성화/씬 변경 시 정리한다.</summary>
        public static void BurstWorld(Vector3 position,Color color,bool dark=false,Component owner=null)
        {
            var h=Ensure();if(h==null)return;
            var item=h.New(dark?.48f:.4f);item.world=position;item.isWorld=true;item.owner=owner;item.hadOwner=owner!=null;
            item.Make(dark?FeedbackShape.Dust:FeedbackShape.Stars,color);
        }
        /// <summary>조립 담당: 클릭/F로 승인된 재료 통의 월드 외곽선만 강조한다. points는 월드 좌표 배열이며 내부 복사한다.</summary>
        public static void OutlineWorld(Vector3[] points,Component owner)
        {
            var h=Ensure();if(h==null||points==null||points.Length<3)return;
            var item=h.New(.28f);item.owner=owner;item.hadOwner=owner!=null;item.polygon=(Vector3[])points.Clone();item.Make(FeedbackShape.Contour,Gold);
        }
        /// <summary>포장 담당: 저장 요청 직전에 보이는 선택 음식의 그림/좌표만 복사한다. 실패 시 이 스냅샷을 버린다.</summary>
        public static PackingSnapshot CapturePacking(IList<Image> food, RectTransform center, Sprite bag, RectTransform owner)
        {
            var h=Ensure();if(h==null||center==null)return null;
            var value=new PackingSnapshot { center=h.UiPoint(center), centerRect=center, bag=bag, owner=owner };
            foreach(var icon in food)if(icon!=null&&icon.sprite!=null&&value.sprites.Count<12) {
                value.sprites.Add(icon.sprite);value.positions.Add(h.UiPoint(icon.rectTransform));value.sources.Add(icon.rectTransform);
            }
            return value;
        }
        /// <summary>포장 담당: 실제 저장 성공 후 새 봉투 칸으로 표현 복제만 이동한다. 닫기/씬 변경 시 자동 정리한다.</summary>
        public static void Pack(PackingSnapshot snapshot, RectTransform destination)
        {
            var h=Ensure();if(h==null||snapshot==null||destination==null)return;
            var go=new GameObject("Packing feedback",typeof(RectTransform));go.transform.SetParent(h.root,false);
            var rect=(RectTransform)go.transform;rect.anchorMin=rect.anchorMax=rect.pivot=Vector2.one*.5f;rect.sizeDelta=Vector2.zero;
            var packet=go.AddComponent<PackingFeedback>();packet.host=h;packet.snapshot=snapshot;packet.destination=destination;packet.Begin();h.packets.Add(packet);
        }
        /// <summary>배달 표시 담당: 이미 전달/접지가 확정된 봉투 이미지에 작은 눌림과 먼지를 복제로 표시한다. 원본 위치와 판정은 바꾸지 않는다.</summary>
        public static void Contact(Image source)
        {
            var h=Ensure();if(h==null||source==null||source.sprite==null)return;
            var dust=h.New(.32f);dust.target=source.rectTransform;dust.hadTarget=true;dust.ignoreInactive=true;dust.contactDust=true;
            dust.Make(FeedbackShape.Dust,new Color(.85f,.76f,.58f,.7f));
            var item=h.New(.18f);item.target=source.rectTransform;item.hadTarget=true;item.ignoreInactive=true;item.rect.sizeDelta=h.UiSize(source.rectTransform);
            item.icon=item.gameObject.AddComponent<Image>();item.icon.sprite=source.sprite;item.icon.preserveAspect=true;item.icon.raycastTarget=false;item.squash=true;
        }
        /// <summary>결과 표시 담당: 실제 클리어가 새로 확정됐을 때 기존 결과 이미지의 성공 표시 부분만 짧게 찍는다. 결과창 재열기에는 호출하지 않는다.</summary>
        public static void Stamp(RectTransform target)
        {
            var source=target!=null?target.GetComponent<Image>():null;
            var h=Ensure();if(h==null||source==null||source.sprite==null)return;
            var item=h.New(.35f);item.target=target;item.hadTarget=true;item.stamp=true;
            // 현재 결과 아트의 상단 성공 띠만 마스킹한다. 정산 숫자/기존 버튼 그림은 복제해 덮지 않는다.
            item.gameObject.AddComponent<RectMask2D>();
            var go=new GameObject("Clear badge stamp",typeof(RectTransform),typeof(Image));go.transform.SetParent(item.transform,false);
            item.icon=go.GetComponent<Image>();item.icon.sprite=source.sprite;item.icon.preserveAspect=true;item.icon.raycastTarget=false;
            var stars=h.New(.65f);stars.target=target;stars.hadTarget=true;stars.stampArea=true;stars.Make(FeedbackShape.Stars,Gold);
        }
        /// <summary>정산 표시 담당: A가 확정한 실제 증감액만 잠깐 표시한다. 금액 단위는 원이며 이 함수는 재화를 변경하지 않는다.</summary>
        public static void Money(RectTransform target,long amount)
        {
            var h=Ensure();if(h==null||target==null)return;
            Pulse(target);var item=h.New(.9f);item.target=target;item.hadTarget=true;item.rise=true;
            var label=item.gameObject.AddComponent<Text>();label.raycastTarget=false;label.font=Resources.Load<Font>("Fonts/Cafe24Ssurround-v2.0");
            label.fontSize=23;label.alignment=TextAnchor.MiddleCenter;label.text=(amount>0?"+":"")+amount.ToString("N0")+"원";
            label.color=amount>0?Gold:Color.white;item.rect.sizeDelta=new Vector2(240,44);
            var outline=label.gameObject.AddComponent<Outline>();outline.effectColor=new Color(.2f,.08f,.01f);outline.effectDistance=new Vector2(2,-2);
        }
    }

    internal sealed class FeedbackItem : MonoBehaviour
    {
        internal GameFeedback host;
        internal RectTransform target;
        internal Component owner;
        internal Vector3 world;
        internal Vector3[] polygon;
        internal Vector2 offset;
        internal bool isWorld,rise,squash,stamp,stampArea,above,ignoreInactive,contactDust;
        internal float duration;
        internal Image icon;
        internal RectTransform rect;
        FeedbackGraphic graphic;
        float elapsed;
        internal bool hadOwner,hadTarget;
        void Awake(){rect=(RectTransform)transform;rect.anchorMin=rect.anchorMax=rect.pivot=Vector2.one*.5f;rect.sizeDelta=new Vector2(80,80);}
        internal void Make(FeedbackShape shape,Color color){graphic=gameObject.AddComponent<FeedbackGraphic>();graphic.shape=shape;graphic.color=color;graphic.raycastTarget=false;}

        internal void Advance()
        {
            if(hadOwner && (owner==null||!owner.gameObject.activeInHierarchy)){Destroy(gameObject);return;}
            if(hadTarget&&target==null){Destroy(gameObject);return;}
            if(!ignoreInactive&&target!=null&&!target.gameObject.activeInHierarchy){Destroy(gameObject);return;}
            elapsed+=GameFeedback.Delta;
            if(elapsed>=duration)Destroy(gameObject);
        }
        internal void RefreshLayout()
        {
            if(host==null || (hadTarget&&target==null))return;
            float t=Mathf.Clamp01(elapsed/duration);
            if(target!=null)rect.anchoredPosition=host.UiPoint(target);
            else if(isWorld)rect.anchoredPosition=host.WorldPoint(world);
            if(target!=null)rect.anchoredPosition+=offset;
            if(above&&target!=null)rect.anchoredPosition+=Vector2.up*(host.UiSize(target).y*.5f+12);
            if(contactDust&&target!=null)rect.anchoredPosition-=Vector2.up*host.UiSize(target).y*.4f;
            if(rise){rect.anchoredPosition+=Vector2.up*(32+t*28);var label=GetComponent<Text>();var c=label.color;c.a=1-t*t;label.color=c;}
            if(squash){float b=Mathf.Sin(t*Mathf.PI);rect.localScale=new Vector3(1+b*.08f,1-b*.14f,1);icon.color=new Color(1,1,1,1-t);}
            if(stamp||stampArea)rect.anchoredPosition+=Vector2.up*host.UiSize(target).y*.24f;
            if(stamp){var size=host.UiSize(target);rect.sizeDelta=Vector2.Scale(size,new Vector2(.6f,.16f));icon.rectTransform.sizeDelta=size;icon.rectTransform.anchoredPosition=-Vector2.up*size.y*.24f;rect.localScale=Vector3.one*Mathf.Lerp(1.3f,1,Mathf.SmoothStep(0,1,t));icon.color=new Color(1,1,1,.28f*(1-t*t));}
            if(graphic!=null){graphic.progress=t;
                if(graphic.shape==FeedbackShape.Frame)rect.sizeDelta=host.UiSize(target)+Vector2.one*8;
                if(polygon!=null){if(graphic.points==null)graphic.points=new Vector2[polygon.Length];for(int i=0;i<polygon.Length;i++)graphic.points[i]=host.WorldPoint(polygon[i]);}
                graphic.SetVerticesDirty();}
        }
    }
}

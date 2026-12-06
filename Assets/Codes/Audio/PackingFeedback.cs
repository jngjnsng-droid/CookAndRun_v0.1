using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CookAndRun.Feedback
{
    /// <summary>포장 성공 직전의 표시 복사본. 실제 음식/봉투 객체를 저장하지 않는다.</summary>
    public sealed class PackingSnapshot
    {
        internal readonly List<Sprite> sprites = new List<Sprite>();
        internal readonly List<Vector2> positions = new List<Vector2>();
        internal readonly List<RectTransform> sources = new List<RectTransform>();
        internal Vector2 center;
        internal Sprite bag;
        internal RectTransform owner,centerRect;
    }

    /// <summary>선택 음식 → 접히는 봉투 → 가방 칸. 데이터 소비 없이 복제 이미지만 이동한다.</summary>
    internal sealed class PackingFeedback : MonoBehaviour
    {
        internal GameFeedback host;
        internal PackingSnapshot snapshot;
        internal RectTransform destination;
        Image bag, destinationImage;
        float destinationAlpha;
        readonly List<Image> food = new List<Image>();
        float age;
        internal void Begin()
        {
            destinationImage=destination.GetComponent<Image>();
            if(destinationImage!=null) {
                var color=destinationImage.color;destinationAlpha=color.a;color.a=0;destinationImage.color=color;
            }
            bag = Icon(snapshot.bag, 62); bag.rectTransform.anchoredPosition = snapshot.center;
            for(int i=0;i<snapshot.sprites.Count;i++)food.Add(Icon(snapshot.sprites[i],38));
        }
        void OnDestroy()
        {
            if(destinationImage!=null){var color=destinationImage.color;color.a=destinationAlpha;destinationImage.color=color;}
        }
        Image Icon(Sprite sprite, float size)
        {
            var go=new GameObject("Packing particle",typeof(RectTransform),typeof(Image));
            go.transform.SetParent(transform,false);var image=go.GetComponent<Image>();
            image.sprite=sprite;image.preserveAspect=true;image.raycastTarget=false;
            image.rectTransform.sizeDelta=Vector2.one*size;return image;
        }
        internal void Advance()
        {
            if(snapshot.owner==null || !snapshot.owner.gameObject.activeInHierarchy || destination==null ||
                !destination.gameObject.activeInHierarchy){Destroy(gameObject);return;}
            age+=GameFeedback.Delta;
            if(age>=.8f){GameFeedback.Pulse(destination);GameFeedback.Celebrate(destination);Destroy(gameObject);}
        }
        internal void RefreshLayout()
        {
            if(bag==null || destination==null || snapshot.centerRect==null)return;
            Vector2 center=host.UiPoint(snapshot.centerRect);
            bag.rectTransform.anchoredPosition=center;
            float collect=Mathf.Clamp01(age/.3f);
            for(int i=0;i<food.Count;i++) {
                var rect=food[i].rectTransform;
                Vector2 start=snapshot.sources[i]!=null?host.UiPoint(snapshot.sources[i]):snapshot.positions[i];
                rect.anchoredPosition=Vector2.Lerp(start,center,collect)+Vector2.up*Mathf.Sin(collect*Mathf.PI)*32;
                rect.localScale=Vector3.one*Mathf.Lerp(1,.35f,collect);
                food[i].enabled=collect<1;
            }
            if(age>=.3f && age<.45f) {
                float t=(age-.3f)/.15f;
                bag.rectTransform.localScale=new Vector3(1+.12f*Mathf.Sin(t*Mathf.PI),1-.24f*Mathf.Sin(t*Mathf.PI),1);
            }
            if(age>=.45f) {
                float t=Mathf.Clamp01((age-.45f)/.35f);
                bag.rectTransform.anchoredPosition=Vector2.Lerp(center,host.UiPoint(destination),t)+Vector2.up*Mathf.Sin(t*Mathf.PI)*40;
                bag.rectTransform.localScale=Vector3.one*Mathf.Lerp(1,.65f,t);
            }
        }
    }
}

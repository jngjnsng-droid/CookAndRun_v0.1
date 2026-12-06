using UnityEngine;
using UnityEngine.UI;
namespace CookAndRun.Delivery
{
    /// <summary>프론트 표시 전용. 문이 바깥으로 열리면 보이는 실내 쪽 손잡이를 같은 문 원화의 둥근 손잡이 픽셀로 그린다.
    /// 원본 PNG를 변경하거나 사각형 목판 배경을 함께 표시하지 않는다. 주문/입력/판정과 독립적이다.</summary>
    public sealed class DeliveryInsideKnob : MaskableGraphic
    {
        Sprite source;
        Rect pixels;
        public override Texture mainTexture=>source!=null?source.texture:base.mainTexture;
        /// <summary>현관 표시 담당이 문 포즈 변경 시 호출. source는 닫힌 문 셀, pixels는 셀 좌하 기준 손잡이 원의 Rect.
        /// 크기는 합성 UI 단위이며 실패(null) 때 표시하지 않는다.</summary>
        public void Register(Sprite sprite,Rect circle,Vector2 position,float diameter)
        {
            source=sprite;pixels=circle;raycastTarget=false;
            rectTransform.anchorMin=rectTransform.anchorMax=rectTransform.pivot=Vector2.one*.5f;
            rectTransform.anchoredPosition=position;rectTransform.sizeDelta=Vector2.one*diameter;
            SetAllDirty();
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();if(source==null)return;
            const int segments=32;var center=source.rect.min+pixels.center;
            var textureSize=new Vector2(source.texture.width,source.texture.height);
            float diameter=rectTransform.rect.width;
            foreach(var p in new[]{new Vector2(0,-diameter*.1f),new Vector2(0,diameter*.1f),new Vector2(diameter*.95f,diameter*.1f),new Vector2(diameter*.95f,-diameter*.1f)})
                vh.AddVert(p,color,center/textureSize);
            vh.AddTriangle(0,1,2);vh.AddTriangle(0,2,3);
            vh.AddVert(Vector2.zero,color,center/textureSize);
            for(int i=0;i<=segments;i++) {
                float a=i*Mathf.PI*2/segments;var direction=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
                vh.AddVert(Vector2.Scale(direction,rectTransform.rect.size*.5f),color,
                    (center+Vector2.Scale(direction,pixels.size*.5f))/textureSize);
                if(i>0)vh.AddTriangle(4,4+i,5+i);
            }
        }
    }
}

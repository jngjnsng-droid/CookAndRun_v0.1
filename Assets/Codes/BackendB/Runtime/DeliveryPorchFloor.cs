using UnityEngine;
using UnityEngine.UI;
namespace CookAndRun.Delivery
{
    /// <summary>표시 전용 지면. 원래 맵 포장돌의 UV를 사용한 원근 격자이며 새 배경 그림이나 3D 공간을 생성하지 않는다.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class DeliveryPorchFloor : MaskableGraphic
    {
        public Texture texture;
        public Rect sourcePixels;
        public DeliveryFirstPersonMotionPack profile;
        float pitch;
        public override Texture mainTexture=>texture!=null?texture:Texture2D.whiteTexture;
        /// <summary>표시 담당이 카메라 시선 변경 시 호출. 도 단위이며 표시 메시만 갱신한다.</summary>
        public void SetPitch(float degrees){if(Mathf.Abs(pitch-degrees)<.001f)return;pitch=degrees;SetVerticesDirty();}
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();if(profile==null || texture==null)return;
            Vector2 uv0=new Vector2(sourcePixels.xMin/texture.width,sourcePixels.yMin/texture.height),uv1=new Vector2(sourcePixels.xMax/texture.width,sourcePixels.yMax/texture.height);
            float extent=Mathf.Max(1400,(Mathf.Max(Mathf.Abs(rectTransform.rect.xMin),Mathf.Abs(rectTransform.rect.xMax))+240)*profile.wallDepth/profile.focalLength);
            for(float z=50;z<profile.wallDepth;z+=70)for(float x=-extent;x<extent;x+=196){
                int start=vh.currentVertCount;float end=Mathf.Min(z+70,profile.wallDepth);
                var points=new[]{new Vector2(x,z),new Vector2(x,end),new Vector2(x+196,end),new Vector2(x+196,z)};
                var uvs=new[]{uv0,new Vector2(uv0.x,uv1.y),uv1,new Vector2(uv1.x,uv0.y)};
                for(int i=0;i<4;i++)vh.AddVert(profile.ProjectGround(points[i],pitch,out _),color,uvs[i]);
                vh.AddTriangle(start,start+1,start+2);vh.AddTriangle(start,start+2,start+3);
            }
        }
    }
}

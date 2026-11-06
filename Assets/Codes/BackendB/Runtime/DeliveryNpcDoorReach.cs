using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Sprites;
namespace CookAndRun.Delivery
{
    /// <summary>원본 NPC 한 장 안의 연결된 팔만 안쪽 문 가장자리로 잇는다. 몸/얼굴/봉투는 고정하고 문보다 뒤에서 동일하게 가려진다.</summary>
    [RequireComponent(typeof(Image))]
    public sealed class DeliveryNpcDoorReach : BaseMeshEffect
    {
        Vector2 hand,shoulder,offset;float pixelScale;
        /// <summary>표시 담당: 손/어깨는 원본 셀 픽셀, target은 NPC 로컬 UI 좌표다. 소비·판정 이벤트를 발생시키지 않는다.</summary>
        public void Attach(Vector2 sourceHand,Vector2 sourceShoulder,Vector2 target,float scale)
        {
            hand=sourceHand;shoulder=sourceShoulder;pixelScale=scale;var sprite=((Image)graphic).sprite;offset=target-(hand-sprite.pivot)*scale;graphic.SetVerticesDirty();
        }
        public override void ModifyMesh(VertexHelper vh)
        {
            if(!IsActive())return;var sprite=((Image)graphic).sprite;if(sprite==null)return;vh.Clear();var uv=DataUtility.GetOuterUV(sprite);var rect=sprite.rect;
            Vector2 axis=hand-shoulder;float length=axis.sqrMagnitude;
            const int cols=40,rows=40;
            for(int y=0;y<=rows;y++)for(int x=0;x<=cols;x++){
                Vector2 p=new Vector2(rect.width*x/cols,rect.height*y/rows);float t=Vector2.Dot(p-shoulder,axis)/Mathf.Max(1,length);
                float side=Mathf.Abs(Vector2.Dot(p-shoulder,new Vector2(-axis.y,axis.x).normalized));
                float weight=Mathf.SmoothStep(0,1,Mathf.Clamp01(t))*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(32,70,side)));
                vh.AddVert((p-sprite.pivot)*pixelScale+offset*weight,graphic.color,new Vector2(Mathf.Lerp(uv.x,uv.z,x/(float)cols),Mathf.Lerp(uv.y,uv.w,y/(float)rows)));
            }
            for(int y=0;y<rows;y++)for(int x=0;x<cols;x++){int a=y*(cols+1)+x,b=a+cols+1;vh.AddTriangle(a,b,b+1);vh.AddTriangle(a,b+1,a+1);}
        }
    }
}

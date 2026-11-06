using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Sprites;
namespace CookAndRun.Delivery
{
    [Serializable] public struct DeliveryArmRegistration
    {
        public Vector2 fist,wrist,sleeve;
        public float fistWidth,wristWidth,sleeveWidth;
        public DeliveryArmRegistration(Vector2 f,Vector2 w,Vector2 s,float fw,float ww,float sw){fist=f;wrist=w;sleeve=s;fistWidth=fw;wristWidth=ww;sleeveWidth=sw;}
    }
    /// <summary>단일 원본 셀을 해부학적 주먹/손목/소매 기준으로 등록한다. 포즈를 겹쳐 잔상을 만들거나 새 그림을 생성하지 않는다.</summary>
    [RequireComponent(typeof(Image))]
    public sealed class DeliveryRegisteredArms : BaseMeshEffect
    {
        DeliveryArmRegistration leftSource,rightSource,leftTarget,rightTarget;bool paired;float scale=1;
        /// <summary>표시/검증 읽기: 실제 그리는 주먹 중심. 현관 픽셀 좌표다.</summary>
        public Vector2 LeftFist=>leftTarget.fist;
        public Vector2 RightFist=>rightTarget.fist;
        /// <summary>표시/검증 담당 읽기: 원본 불투명 소매/손목 픽셀이 실제 메시에서 그려지는 로컬 UI 위치. 화면 밖 연결을 검사할 때 사용한다.</summary>
        public Vector2 MapSourcePoint(Vector2 pixel,bool right=false)=>Warp(pixel,right?rightSource:leftSource,right?rightTarget:leftTarget)*scale;
        /// <summary>표시 담당: 한 장의 포즈를 연속 목표 골격에 등록한다. Source는 셀 좌하 기준 픽셀, Target은 현관 픽셀이다.</summary>
        public void Bind(DeliveryArmRegistration source,DeliveryArmRegistration target,float canvasScale)
        {
            leftSource=source;leftTarget=target;paired=false;scale=canvasScale;graphic.SetVerticesDirty();
        }
        /// <summary>표시 담당: 양팔이 이미 함께 있는 셀을 단 한 번 그린다. 두 팔을 별도 복제하지 않는다.</summary>
        public void BindPair(DeliveryArmRegistration ls,DeliveryArmRegistration rs,DeliveryArmRegistration lt,DeliveryArmRegistration rt,float canvasScale)
        {
            leftSource=ls;rightSource=rs;leftTarget=lt;rightTarget=rt;paired=true;scale=canvasScale;graphic.SetVerticesDirty();
        }
        static Vector2 RegisteredHand(Vector2 p,DeliveryArmRegistration source,DeliveryArmRegistration target)
        {
            float angle=Vector2.SignedAngle(source.wrist-source.fist,target.wrist-target.fist)*Mathf.Deg2Rad;
            Vector2 d=(p-source.fist)*(target.fistWidth/Mathf.Max(1,source.fistWidth));float c=Mathf.Cos(angle),s=Mathf.Sin(angle);
            return target.fist+new Vector2(d.x*c-d.y*s,d.x*s+d.y*c);
        }
        static Vector2 Warp(Vector2 p,DeliveryArmRegistration s,DeliveryArmRegistration t)
        {
            // 주먹/손 모양은 균일 배율로 보존한다. 손목 아래부터만 연결된 소매의 위치를 부드럽게 보정한다.
            Vector2 hand=RegisteredHand(p,s,t),sleeve=RegisteredHand(s.sleeve,s,t);
            Vector2 forearm=s.sleeve-s.wrist;
            float blend=Mathf.SmoothStep(0,1,Mathf.Clamp01(Vector2.Dot(p-s.wrist,forearm)/Mathf.Max(1,forearm.sqrMagnitude)));
            return hand+(t.sleeve-sleeve)*blend;
        }
        public override void ModifyMesh(VertexHelper vh)
        {
            if(!IsActive())return;var s=((Image)graphic).sprite;if(s==null)return;vh.Clear();var uv=DataUtility.GetOuterUV(s);var r=s.rect;
            const int cols=32,rows=32;
            for(int y=0;y<=rows;y++)for(int x=0;x<=cols;x++){
                var p=new Vector2(r.width*x/cols,r.height*y/rows);bool right=paired && x>cols/2;
                Vector2 target=Warp(p,right?rightSource:leftSource,right?rightTarget:leftTarget)*scale;
                vh.AddVert(target,graphic.color,new Vector2(Mathf.Lerp(uv.x,uv.z,x/(float)cols),Mathf.Lerp(uv.y,uv.w,y/(float)rows)));
            }
            for(int y=0;y<rows;y++)for(int x=0;x<cols;x++){
                // 중앙 투명 영역에서 왼/오른쪽 변환을 연결하는 삼각형을 건너뛴다.
                if(paired && x==cols/2)continue;int a=y*(cols+1)+x,b=a+cols+1;vh.AddTriangle(a,b,b+1);vh.AddTriangle(a,b+1,a+1);
            }
        }
    }
}

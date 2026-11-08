using UnityEngine;
using UnityEngine.UI;

namespace CookAndRun.Feedback
{
    internal enum FeedbackShape { Stars,Dust,Anger,Frame,Contour }
    /// <summary>외부 텍스처 없이 작은 사각 픽셀로만 그리는 표시 전용 Graphic. 입력을 받지 않는다.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class FeedbackGraphic : MaskableGraphic
    {
        internal FeedbackShape shape;
        internal float progress;
        internal Vector2[] points;
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();var c=color;c.a*=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.35f,1,progress));
            if(shape==FeedbackShape.Frame){var r=rectTransform.rect;Line(vh,new Vector2(r.xMin,r.yMin),new Vector2(r.xMax,r.yMin),3,c);Line(vh,new Vector2(r.xMax,r.yMin),new Vector2(r.xMax,r.yMax),3,c);Line(vh,new Vector2(r.xMax,r.yMax),new Vector2(r.xMin,r.yMax),3,c);Line(vh,new Vector2(r.xMin,r.yMax),new Vector2(r.xMin,r.yMin),3,c);return;}
            if(shape==FeedbackShape.Contour){if(points!=null)for(int i=0;i<points.Length;i++)Line(vh,points[i],points[(i+1)%points.Length],3,c);return;}
            if(shape==FeedbackShape.Anger){float size=9+Mathf.Sin(progress*Mathf.PI)*3;for(int i=0;i<4;i++){float x=i%2==0?-1:1,y=i<2?-1:1;Quad(vh,new Vector2(x*size*.45f,y*size+25),new Vector2(3,size),c);Quad(vh,new Vector2(x*size,y*size*.45f+25),new Vector2(size,3),c);}return;}
            for(int i=0;i<(shape==FeedbackShape.Dust?5:7);i++) {
                float a=(i*137.5f+15)*Mathf.Deg2Rad;float distance=(8+progress*34)*(1+i%3*.18f);
                var p=new Vector2(Mathf.Cos(a)*distance,Mathf.Sin(a)*distance*.65f+progress*15);
                p=new Vector2(Mathf.Round(p.x/2)*2,Mathf.Round(p.y/2)*2);
                float size=shape==FeedbackShape.Dust?(7+i%3*2)*(1-progress*.3f):3+(i%2)*2;
                Quad(vh,p,new Vector2(size,size),c);
                if(shape==FeedbackShape.Stars){Quad(vh,p,new Vector2(size*3,2),c);Quad(vh,p,new Vector2(2,size*3),c);}
            }
        }
        static void Quad(VertexHelper vh,Vector2 p,Vector2 size,Color c)
        {
            int n=vh.currentVertCount;var h=size*.5f;
            vh.AddVert(p+new Vector2(-h.x,-h.y),c,Vector2.zero);vh.AddVert(p+new Vector2(-h.x,h.y),c,Vector2.zero);
            vh.AddVert(p+h,c,Vector2.zero);vh.AddVert(p+new Vector2(h.x,-h.y),c,Vector2.zero);
            vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);
        }
        static void Line(VertexHelper vh,Vector2 from,Vector2 to,float width,Color c)
        {
            var d=(to-from).normalized;var v=new Vector2(-d.y,d.x)*width*.5f;int n=vh.currentVertCount;
            vh.AddVert(from-v,c,Vector2.zero);vh.AddVert(from+v,c,Vector2.zero);vh.AddVert(to+v,c,Vector2.zero);vh.AddVert(to-v,c,Vector2.zero);
            vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);
        }
    }
}

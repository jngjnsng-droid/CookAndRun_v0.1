using UnityEngine;
using CookAndRun.Progression;

namespace CookAndRun.Delivery
{
    /// <summary>일반 의상과 결승이 함께 쓰는 6컷 달리기 정렬. 기준 키·행별 바닥·머리 중심을 고정한다.</summary>
    public static class CourierRunFrames
    {
        /// <summary>표시 담당: 결승 원화의 동작 기준에 clothing 의상만 적용한다. height/headOffset은 표시 로컬 단위다.
        /// 반환 Sprite는 호출자가 OnDestroy에서 해제한다. 잘못된 시트는 null이며 기존 표시를 유지한다.</summary>
        public static Sprite[] Build(Texture2D geometry, Texture2D clothing, float height, float headOffset, string prefix)
        {
            if(geometry==null || clothing==null || !geometry.isReadable || height<=0 ||
                geometry.width!=clothing.width || geometry.height!=clothing.height)return null;
            var pixels=geometry.GetPixels32();
            int width=geometry.width/3, cellHeight=geometry.height/2;
            var hats=new Rect[6];var floors=new[]{float.MaxValue,float.MaxValue};float reference=0;
            for(int i=0;i<6;i++)
            {
                var cell=new Rect(i%3*width,(1-i/3)*cellHeight,width,cellHeight);
                var bounds=Bounds(pixels,geometry.width,cell);
                if(bounds.height<=0)return null;
                reference=Mathf.Max(reference,bounds.height);
                floors[i/3]=Mathf.Min(floors[i/3],bounds.yMin-cell.y);
                hats[i]=Bounds(pixels,geometry.width,new Rect(cell.x,bounds.yMax-bounds.height*.35f,width,bounds.height*.35f));
            }
            float ppu=reference/height;var frames=new Sprite[6];
            for(int i=0;i<6;i++)
            {
                var cell=new Rect(i%3*width,(1-i/3)*cellHeight,width,cellHeight);
                var pivot=new Vector2((hats[i].center.x-cell.x-headOffset*ppu)/width,floors[i/3]/cellHeight);
                frames[i]=Sprite.Create(clothing,cell,pivot,ppu,0,SpriteMeshType.FullRect);
                frames[i].name=prefix+"Run"+i;
            }
            return frames;
        }

        /// <summary>표시/검증 담당: 결승과 공통인 이동 거리(유닛)의 현재 컷(0~5). 한 바퀴는 5유닛이며 상태를 변경하지 않는다.</summary>
        public static int Frame(float distance) => Mathf.FloorToInt(distance/5f*6f)%6;

        /// <summary>전 스테이지 표시 담당: 세션·로딩·메뉴·연출 정지만 검사한다. 주문 입력이 금지된 도둑 추격도 재생한다.
        /// Session은 읽기 전용이며 상태를 변경하지 않는다. null/정지/종료/로딩 중에는 false다.</summary>
        public static bool CanAdvance(GameSession session,bool switchingScene,bool systemMenu,bool clockSuspended)
            => session!=null && session.CanAcceptActions && !switchingScene && !systemMenu && !clockSuspended;

        /// <summary>일반/결승 공용 표시 거리 누적. speed는 배율 적용 전 이동 유닛/초, seconds는 게임 초다.
        /// 비활성은 이전 거리 유지, 정지는 0 복귀다. 화면에서 실제 위치·시간·재화는 변경하지 않는다.</summary>
        public static float AdvanceDistance(float distance,float speed,float seconds,bool moving,bool active)
            => !active?distance:moving?distance+speed*seconds:0;

        internal static Rect Bounds(Color32[] pixels,int width,Rect area)
        {
            int left=int.MaxValue,right=-1,bottom=int.MaxValue,top=-1;
            for(int y=Mathf.CeilToInt(area.yMin);y<Mathf.FloorToInt(area.yMax);y++)
                for(int x=Mathf.CeilToInt(area.xMin);x<Mathf.FloorToInt(area.xMax);x++)
                    if(pixels[y*width+x].a>=64){left=Mathf.Min(left,x);right=Mathf.Max(right,x);bottom=Mathf.Min(bottom,y);top=Mathf.Max(top,y);}
            return right<left?Rect.zero:new Rect(left,bottom,right-left+1,top-bottom+1);
        }

        internal static Rect VisibleBounds(Sprite sprite)
        {
            var texture=sprite.texture;Texture2D copy=null;var previous=RenderTexture.active;
            RenderTexture temporary=null;
            try
            {
                if(!texture.isReadable)
                {
                    temporary=RenderTexture.GetTemporary(texture.width,texture.height,0,RenderTextureFormat.ARGB32);
                    Graphics.Blit(texture,temporary);RenderTexture.active=temporary;
                    copy=new Texture2D(texture.width,texture.height,TextureFormat.RGBA32,false);
                    copy.ReadPixels(new Rect(0,0,texture.width,texture.height),0,0);copy.Apply();
                }
                return Bounds((copy!=null?copy:texture).GetPixels32(),texture.width,sprite.rect);
            }
            finally
            {
                RenderTexture.active=previous;if(temporary!=null)RenderTexture.ReleaseTemporary(temporary);
                if(copy!=null)Object.Destroy(copy);
            }
        }
    }
}

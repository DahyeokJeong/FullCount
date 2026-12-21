using UnityEngine;
using UnityEngine.UI;

namespace FullCount
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class LineupDiamond : MaskableGraphic
    {
        public Color grass=new Color32(43,151,113,255), clay=new Color32(217,139,77,255);
        protected override void OnPopulateMesh(VertexHelper v)
        {
            v.Clear();
            var r=rectTransform.rect;
            Color chalk=new Color32(255,249,218,255), ink=new Color32(16,43,65,255);
            void Add(Vector2 a,Color c)=>v.AddVert(r.center+Vector2.Scale(a,new Vector2(r.width/1000,r.height/620)),c,Vector2.zero);
            void Quad(Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color tint)
            {
                int n=v.currentVertCount;
                Add(a,tint);Add(b,tint);Add(c,tint);Add(d,tint);
                v.AddTriangle(n,n+1,n+2);v.AddTriangle(n,n+2,n+3);
            }
            void Arc(float y,float rx,float ry,float from,float to,Color tint)
            {
                Vector2 o=new Vector2(0,y);
                Vector2 Point(float deg)=>o+new Vector2(rx*Mathf.Sin(deg*Mathf.Deg2Rad),ry*Mathf.Cos(deg*Mathf.Deg2Rad));
                for(int i=0;i<72;i++){
                    int n=v.currentVertCount;
                    Add(o,tint);Add(Point(Mathf.Lerp(from,to,i/72f)),tint);Add(Point(Mathf.Lerp(from,to,(i+1)/72f)),tint);
                    v.AddTriangle(n,n+1,n+2);
                }
            }
            void Line(Vector2 a,Vector2 b,float width,Color c)
            {
                var p=Vector2.Perpendicular(b-a).normalized*width/2;
                Quad(a+p,b+p,b-p,a-p,c);
            }
            void Base(float x,float y,float w,float h,Color tint)=>Quad(new Vector2(x-w,y),new Vector2(x,y+h),new Vector2(x+w,y),new Vector2(x,y-h),tint);
            Arc(-267,540,570,-60,60,ink);
            Arc(-267,532,562,-60,60,clay);
            Arc(-267,514,541,-60,60,grass);
            for(int i=0;i<6;i++)Arc(-267,514,541,-60+20*i,-50+20*i,Color.Lerp(grass,ink,.085f));
            Arc(-267,310,366,-60,60,clay);
            Base(0,-120,207,127,grass);
            Arc(-120,53,32,0,360,clay);
            Vector2 home=new Vector2(0,-267),second=new Vector2(0,27);
            foreach(int dir in new[]{-1,1}){
                var b=new Vector2(241*dir,-120);
                Line(home,new Vector2(dir*460,13),4,chalk);
                Line(b,second,4,chalk);
                Base(b.x,b.y,19,13,chalk);
            }
            Base(0,27,19,13,chalk);Base(0,-267,24,15,chalk);
        }
    }
}


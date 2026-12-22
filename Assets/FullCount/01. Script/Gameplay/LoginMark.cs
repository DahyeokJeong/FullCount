using UnityEngine;
using UnityEngine.UI;

namespace FullCount
{
    public sealed class LoginMark : MaskableGraphic
    {
        public enum Symbol { Google, Apple, Mail, Cap, Trim, Close }
        public Symbol symbol;

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var r = GetPixelAdjustedRect();
            Vector2 P(float x, float y) => new Vector2(r.xMin+x*r.width/100, r.yMax-y*r.height/100);
            void Poly(Color tint, params float[] xy)
            {
                int start = mesh.currentVertCount;
                for (int i=0; i<xy.Length; i+=2)
                {
                    mesh.AddVert(P(xy[i],xy[i+1]), tint * color, Vector2.zero);
                    if (i>=4) mesh.AddTriangle(start,start+i/2-1,start+i/2);
                }
            }
            void Oval(float x,float y,float w,float h,Color tint,float tilt=0)
            {
                var points = new float[64];
                for(int i=0;i<32;i++)
                {
                    float a=i*Mathf.PI/16, dx=w*Mathf.Cos(a);
                    points[i*2]=x+dx;
                    points[i*2+1]=y+h*Mathf.Sin(a)+tilt*dx;
                }
                Poly(tint,points);
            }
            Color ink = new Color32(5,21,52,255), white = Color.white;
            switch(symbol)
            {
                case Symbol.Google:
                    Color blue=new Color32(66,133,244,255);
                    for(int i=0;i<315;i+=3)
                    {
                        float a=i*Mathf.Deg2Rad,b=(i+3)*Mathf.Deg2Rad;
                        Color c=i<48?blue:i<144?new Color32(52,168,83,255):
                            i<207?new Color32(251,188,5,255):new Color32(234,67,53,255);
                        float x=Mathf.Cos(a),y=Mathf.Sin(a),u=Mathf.Cos(b),v=Mathf.Sin(b);
                        Poly(c,50+46*x,50+46*y,50+46*u,50+46*v,50+27*u,50+27*v,50+27*x,50+27*y);
                    }
                    Poly(blue,50,42,95,42,96,50,92,60,50,60);
                    break;
                case Symbol.Apple:
                    Oval(59,13,10,8,white,-.85f);
                    Oval(36,54,24,30,white);
                    Oval(64,54,24,30,white);
                    Oval(38,73,16,21,white,-.2f);
                    Oval(63,73,16,21,white,.2f);
                    Oval(51,58,23,30,white);
                    Oval(90,48,18,19,Color.black);
                    break;
                case Symbol.Mail:
                    Poly(white,3,16,97,16,97,84,3,84);
                    Color fill=new Color32(36,81,147,255);
                    Poly(fill,11,33,50,63,50,76,11,76);
                    Poly(fill,50,63,89,33,89,76,50,76);
                    Poly(fill,16,24,84,24,50,52);
                    break;
                case Symbol.Cap:
                    Oval(58,55,35,31,ink);
                    Poly(ink,23,55,93,55,93,76,23,60);
                    Poly(new Color32(255,199,20,255),22,58,93,76,90,94,20,94);
                    Poly(ink,22,63,80,78,48,87,19,79,1,79);
                    Oval(58,23,5,3,ink);
                    break;
                case Symbol.Trim:
                    for(int i=0;i<3;i++)
                    {
                        float x=2+8*i;
                        Poly(new Color32(255,108,16,255),x,57,x+8,12,x+13,12,x+5,57);
                    }
                    Poly(new Color32(255,196,28,255),0,94,2,84,100,84,98,94);
                    break;
                case Symbol.Close:
                    Poly(ink,8,21,21,8,92,79,79,92);
                    Poly(ink,8,79,79,8,92,21,21,92);
                    break;
            }
        }
    }
}

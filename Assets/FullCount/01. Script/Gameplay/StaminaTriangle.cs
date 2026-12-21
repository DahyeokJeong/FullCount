using UnityEngine;
using UnityEngine.UI;

namespace FullCount
{
    public sealed class StaminaTriangle : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var r=rectTransform.rect;
            Color32 ink=new Color32(13,26,47,255);
            void Vertex(float x,float y,Color32 c)=>mesh.AddVert(r.center+new Vector2(x*r.width,y*r.height),c,Vector2.zero);
            void Triangle(float radius,Color32 c){
                int i=mesh.currentVertCount;
                Vertex(0,radius,c);Vertex(radius,-radius*.8f,c);Vertex(-radius,-radius*.8f,c);
                mesh.AddTriangle(i,i+1,i+2);
            }
            void Bar(float y,float h){
                int i=mesh.currentVertCount;
                Vertex(-.046f,y,ink);Vertex(.046f,y,ink);Vertex(.046f,y-h,ink);Vertex(-.046f,y-h,ink);
                mesh.AddTriangle(i,i+1,i+2);mesh.AddTriangle(i,i+2,i+3);
            }
            Triangle(.5f,ink);
            Triangle(.40f,color);
            Bar(.16f,.27f);
            Bar(-.17f,.09f);
        }
    }
}

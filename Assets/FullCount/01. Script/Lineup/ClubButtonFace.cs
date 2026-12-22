using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FullCount
{
    // A raised, clipped-corner enamel key. Uses the canvas atlas white pixel.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class ClubButtonFace : MaskableGraphic, IPointerDownHandler, IPointerUpHandler
    {
        public bool stripes;
        public bool flatBadge;
        public bool swatch;
        bool selected;
        public void SelectSwatch(bool value)
        {
            if (selected == value) return;
            selected = value;
            SetVerticesDirty();
        }
        public new float depth=5;
        private Vector3 offset;
        public void OnPointerDown(PointerEventData e)
        {
            if (e.button!=PointerEventData.InputButton.Left || offset!=Vector3.zero) return;
            var button=GetComponent<Selectable>();
            if (button && !button.IsInteractable()) return;
            offset=Vector3.down*depth*.72f;
            transform.localPosition+=offset;
            SetVerticesDirty();
        }
        public void OnPointerUp(PointerEventData e) => Release();
        private void Release()
        {
            if(offset==Vector3.zero)return;
            transform.localPosition-=offset;
            offset=Vector3.zero;
            SetVerticesDirty();
        }
        protected override void OnDisable(){ Release(); base.OnDisable(); }
        void DrawSwatch(VertexHelper mesh, Rect rect)
        {
            float size = Mathf.Min(rect.width, rect.height);
            Vector2 center = rect.center;
            void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color32 fill)
            {
                int i = mesh.currentVertCount;
                mesh.AddVert(center + a * size, fill, Vector2.zero);
                mesh.AddVert(center + b * size, fill, Vector2.zero);
                mesh.AddVert(center + c * size, fill, Vector2.zero);
                mesh.AddVert(center + d * size, fill, Vector2.zero);
                mesh.AddTriangle(i, i+1, i+2);
                mesh.AddTriangle(i, i+2, i+3);
            }
            void Square(float h, Color32 fill) => Quad(new Vector2(-h,-h), new Vector2(-h,h),
                new Vector2(h,h), new Vector2(h,-h), fill);
            Color32 ink = new Color32(9, 24, 46, 255);
            Square(.5f, selected ? new Color32(255,203,58,255) : new Color32(111,133,160,255));
            if (selected) Square(.44f, ink);
            Square(selected ? .405f : .48f, color);
            if (!selected) return;

            // A shape cue keeps selection legible even on the yellow swatch.
            Color32 tick = color.grayscale > .53f ? ink : new Color32(255,255,255,255);
            var low = new Vector2(-.06f,-.21f);
            var high = new Vector2(-.06f,-.065f);
            Quad(low, new Vector2(-.255f,-.015f), new Vector2(-.18f,.055f), high, tick);
            Quad(low, high, new Vector2(.185f,.18f), new Vector2(.26f,.11f), tick);
        }
        protected override void OnPopulateMesh(VertexHelper v)
        {
            v.Clear();
            var r=rectTransform.rect;
            if(r.width<10 || r.height<10)return;
            if (swatch) { DrawSwatch(v, r); return; }
            float cut=Mathf.Min(r.height*.23f,r.width*.15f,22);
            float d=depth+offset.y;
            Color navy=new Color32(13,31,56,255);
            Color edge=Color.Lerp(color,Color.black,.31f);
            void Plate(float inset,float bottom,float top,Color a,Color b)
            {
                float l=r.xMin+inset,h=r.xMax-inset,y=r.yMin+bottom,t=r.yMax-top;
                float k=Mathf.Max(1,cut-inset*.6f);
                int n=v.currentVertCount;
                void P(float x,float z)=>v.AddVert(new Vector2(x,z),Color.Lerp(a,b,Mathf.InverseLerp(y,t,z)),Vector2.zero);
                P(l,y+k);P(l,t-k*.36f);P(l+k*.36f,t);P(h-k,t);
                P(h,t-k);P(h,y+k*.36f);P(h-k*.36f,y);P(l+k,y);
                for(int i=1;i<7;i++)v.AddTriangle(n,n+i,n+i+1);
            }
            if (flatBadge) { Plate(0,0,0,color,color); return; }
            float rim=Mathf.Clamp(r.height*.047f,1.5f,4);
            Plate(0,0,0,navy,navy);
            Plate(rim,rim,rim,edge,Color.Lerp(color,Color.white,.63f));
            Plate(rim,rim+d,rim+2,Color.Lerp(color,edge,.32f),Color.Lerp(color,Color.white,.14f));
            if(!stripes || r.width<r.height*2.3f)return;
            for(int i=0;i<3;i++){
                float x=r.xMax-rim-(i+1)*r.height*.115f;
                float y=r.yMin+rim+d+2, t=r.yMax-cut-1;
                int n=v.currentVertCount;
                Color c=new Color(1,1,1,.30f-i*.065f);
                void P(float a,float b)=>v.AddVert(new Vector2(a,b),c,Vector2.zero);
                P(x-r.height*.25f,y);P(x,t);P(x+r.height*.066f,t);P(x-r.height*.184f,y);
                v.AddTriangle(n,n+1,n+2);v.AddTriangle(n,n+2,n+3);
            }
        }
    }
}

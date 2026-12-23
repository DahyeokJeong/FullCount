using UnityEngine;
using UnityEngine.UI;

namespace FullCount
{
    // A pooled score overlay. Each half of a tile clips a separate copy of its digit.
    internal sealed class ScoreBanner
    {
        static readonly Color32 Ink = new Color32(8,21,43,255);
        static readonly Color32 Gold = new Color32(255,199,47,255);
        readonly Font font;
        internal readonly GameObject root;
        readonly RectTransform board, left, right, badge;
        readonly Text title, delta, homeName, awayName;
        readonly Tile home, away;
        readonly CanvasGroup fade;


        static RectTransform Box(Transform parent,string name,float x,float y,float w,float h)
        {
            var t = (RectTransform)new GameObject(name,typeof(RectTransform)).transform;
            t.SetParent(parent,false);
            t.sizeDelta=new Vector2(w,h);
            t.anchoredPosition=new Vector2(x,y);
            return t;
        }

        static RectTransform Panel(Transform parent,string name,float x,float y,float w,float h,Color color)
        {
            var t=Box(parent,name,x,y,w,h);
            var image=t.gameObject.AddComponent<Image>();
            image.color=color;
            image.raycastTarget=false;
            return t;
        }

        Text Label(Transform parent,string name,float x,float y,float w,float h,int size,Color color)
        {
            var t=Box(parent,name,x,y,w,h).gameObject.AddComponent<Text>();
            t.font=font;
            t.fontSize=t.resizeTextMaxSize=size;
            t.resizeTextMinSize=14;
            t.resizeTextForBestFit=true;
            t.alignment=TextAnchor.MiddleCenter;
            t.horizontalOverflow=HorizontalWrapMode.Overflow;
            t.raycastTarget=false;
            t.supportRichText=false;
            t.color=color;
            return t;
        }

        RectTransform Wing(int side,Color color,out Text name)
        {
            var wing=Box(board,side<0?"Home":"Away",side*384,0,342,150);
            Panel(wing,"Shadow",0,-5,346,158,Ink);
            Panel(wing,"Team",0,0,334,138,color);
            Panel(wing,"Stripe",0,65,334,5,new Color(1,1,1,.35f));
            for(int i=0;i<3;i++)
                Panel(wing,"Streak",side*(185+i*13),32-i*28,88-i*16,6,Gold);
            name=Label(wing,"Name",0,0,300,110,52,Color.white);
            name.fontStyle=FontStyle.BoldAndItalic;
            return wing;
        }

        internal ScoreBanner(Text anchor)
        {
            font=anchor.font;
            board=Box(anchor.transform,"Score_Flip",0,0,1200,360);
            root=board.gameObject;
            root.SetActive(false);
            fade=root.AddComponent<CanvasGroup>();
            fade.blocksRaycasts=false;
            left=Wing(-1,new Color32(30,67,126,255),out homeName);
            right=Wing(1,new Color32(167,46,60,255),out awayName);
            Panel(board,"Case",0,0,472,196,Ink);
            Panel(board,"Dot",0,23,14,14,Color.white);
            Panel(board,"Dot",0,-23,14,14,Color.white);
            home=new Tile(this,-126);
            away=new Tile(this,126);
            title=Label(board,"Call",0,176,1000,156,96,Gold);
            title.fontStyle=FontStyle.BoldAndItalic;
            var outline=title.gameObject.AddComponent<Outline>();
            outline.effectColor=Ink;
            outline.effectDistance=new Vector2(6,-7);
            badge=Panel(board,"Runs",0,-121,172,60,Gold);
            delta=Label(badge,"Change",0,1,160,60,40,Ink);
            delta.fontStyle=FontStyle.BoldAndItalic;
        }

        internal static string Call(int before,int other,int runs,bool homer,bool walkOff)
        {
            if(walkOff)return homer?"끝내기 홈런!":"끝내기 승리!";
            if(before<other && before+runs>other)return homer?"역전 홈런!":"역전!";
            if(before+runs==other)return homer?"동점 홈런!":"동점!";
            return homer?"홈런!":"득점!";
        }

        internal bool Prepare(int h,int a,int hr,int ar,bool homer,bool walkOff,bool preview)
        {
            bool homeScored=hr>0;
            int runs=hr+ar;
            int before=homeScored?h:a, other=homeScored?a:h;
            title.text=Call(before,other,runs,homer,walkOff);
            var session=NetworkGameSession.Instance;
            bool net=!preview && NetworkGameSession.IsActive && session;
            SetName(homeName,preview?"풀카운트":net?session.HomePlayerName:PlayerProfile.MatchName(true),"홈팀");
            SetName(awayName,preview?"레드윙스":net?session.AwayPlayerName:PlayerProfile.MatchName(false),"원정팀");
            home.Set(h,hr);
            away.Set(a,ar);
            delta.text="+"+runs+"점";
            badge.anchoredPosition=new Vector2(homeScored?-126:126,-121);
            board.SetAsLastSibling();
            Draw(0);
            return walkOff || before<other && before+runs>other;
        }

        static void SetName(Text text,string value,string fallback)
        {
            text.text=string.IsNullOrWhiteSpace(value)?fallback:value;
            text.resizeTextMaxSize=Mathf.Min(52,Mathf.FloorToInt(286f/text.text.Length));
        }

        internal void Draw(float seconds)
        {
            float arrive=Mathf.SmoothStep(0,1,seconds/.3f);
            float leave=Mathf.SmoothStep(0,1,(seconds-2f)/.5f);
            fade.alpha=arrive*(1-leave);
            float offset=384+370*(1-fade.alpha);
            left.anchoredPosition=Vector2.left*offset;
            right.anchoredPosition=Vector2.right*offset;
            float progress=Mathf.Clamp01((seconds-.3f)/.9f);
            home.Draw(progress);
            away.Draw(progress);
            float impact=Mathf.Clamp01((seconds-1.2f)/.32f);
            float pulse=Mathf.Sin(impact*Mathf.PI);
            board.anchoredPosition=new Vector2(Mathf.Sin(impact*32)*pulse*9,pulse*4);
            board.localScale=Vector3.one*(.92f+.08f*fade.alpha+.045f*pulse);
            title.rectTransform.localScale=Vector3.one*(1+.12f*pulse);
            badge.localScale=Vector3.one*Mathf.Clamp01(progress*4);
        }

        sealed class Tile
        {
            readonly Text upper, lower, flapTop, flapBottom;
            readonly RectTransform top,bottom;
            int first,count,last=-1;
            readonly Color32 charcoal=new Color32(23,29,40,255);
            internal Tile(ScoreBanner owner,float x)
            {
                var tile=Panel(owner.board,"Drum",x,0,202,204,new Color32(94,110,132,255));
                Text Half(int direction,out RectTransform half)
                {
                    half=Panel(tile,"Half",0,0,194,98,charcoal);
                    half.pivot=new Vector2(.5f,direction>0?0:1);
                    half.gameObject.AddComponent<RectMask2D>();
                    var label=owner.Label(half,"Digit",0,-49*direction,190,196,146,Color.white);
                    label.fontStyle=FontStyle.Bold;
                    return label;
                }
                upper=Half(1,out _);
                lower=Half(-1,out _);
                flapTop=Half(1,out top);
                flapBottom=Half(-1,out bottom);
                Panel(tile,"Hinge",0,0,198,4,Ink);
            }
            internal void Set(int value,int runs)
            {
                first=value;
                count=runs;
                last=-1;
                foreach(var t in new[]{upper,lower,flapTop,flapBottom}){
                    t.color=count>0?Gold:Color.white;
                    t.resizeTextMaxSize=value+runs>=100?72:value+runs>=10?110:146;
                }
            }
            internal void Draw(float progress)
            {
                float step=progress*count;
                int index=Mathf.FloorToInt(step);
                if(index!=last){
                    last=index;
                    lower.text=flapTop.text=(first+index).ToString();
                    upper.text=flapBottom.text=(first+Mathf.Min(count,index+1)).ToString();
                }
                float phase=(step-index)*Mathf.PI;
                top.localScale=new Vector3(1,Mathf.Max(0,Mathf.Cos(phase)),1);
                bottom.localScale=new Vector3(1,Mathf.Max(0,-Mathf.Cos(phase)),1);
            }
        }
    }
}

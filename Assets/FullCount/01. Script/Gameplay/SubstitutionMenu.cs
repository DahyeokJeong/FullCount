using UnityEngine;
using UnityEngine.UI;

namespace FullCount
{
    public sealed class SubstitutionMenu : MonoBehaviour
    {
        public GameController game;
        public GameObject popup,dialog;
        public Button open,close,confirm,batters,pitchers;
        int lastBatter;
        public Button[] field,bench,quick;
        public Text[] quickLabels;
        public Text[] orderNames,orderPositions;
        public RectTransform ticker;
        public Text heading,outName,inName,outSkills,inSkills;
        readonly int[] targets=new int[4];
        readonly System.Collections.Generic.Queue<(string title,string outgoing,string incoming,string before,string after)> notices=new();
        Vector2 rest;
        float elapsed;
        System.Guid match;
        BroadcastOverlay overlay;
        PlayerController flow;
        public Text[] labels,stats,names;
        public Image[] portraits;
        public Text hint,remaining;
        int starter,reserve;
        internal int SelectedReserve => reserve;
        TeamLineup team;
        static readonly Color Ink=new Color32(15,36,65,255), Gold=new Color32(255,196,58,255);
        static readonly Color Paper=new Color32(255,250,232,255), Mint=new Color32(74,232,193,255);
        static readonly Color Muted=new Color32(160,176,193,255);

        void Awake(){
            rest=ticker.anchoredPosition;
            ticker.gameObject.SetActive(false);
            overlay=game.GetComponent<BroadcastOverlay>();
            flow=game.GetComponent<PlayerController>();
            for(int i=0;i<quick.Length;i++){
                int id=i;
                quick[i].onClick.AddListener(()=>Select(targets[id]));
            }
            open.onClick.AddListener(Open);
            batters.onClick.AddListener(()=>Select(lastBatter));
            pitchers.onClick.AddListener(()=>Select(9));
            close.onClick.AddListener(()=>CloseIfOpen());
            confirm.onClick.AddListener(Apply);
            for(int i=0;i<field.Length;i++){
                int pos=i;
                field[i].onClick.AddListener(()=>Select(System.Array.FindIndex(team.players,0,10,p=>p.position==pos)));
            }
            for(int i=0;i<bench.Length;i++){
                int id=10+i;
                bench[i].onClick.AddListener(()=>{if(Compatible(id)){reserve=id;Render();}});
            }
        }

        void Update(){
            if(!PauseMenuUI.IsPaused){CloseIfOpen();return;}
            open.interactable=game.CanChange && TutorialSession.MayReplace;
        }

        void Open(){
            if(popup.activeSelf || !TutorialSession.MayReplace || !game.CanChange)return;
            team=game.FieldTeam;
            dialog.SetActive(false);
            popup.SetActive(true);
            var state=game.State;
            lastBatter=(TutorialSession.Active?state.AwayCompletedBatters:state.HomeCompletedBatters)%9;
            targets[0]=TutorialSession.Active || state.IsTop?-1:lastBatter;
            targets[1]=state.IsTop || !state.FirstBase?-1:state.firstSlot-1;
            targets[2]=state.IsTop || !state.SecondBase?-1:state.secondSlot-1;
            targets[3]=state.IsTop || !state.ThirdBase?-1:state.thirdSlot-1;
            Select(TutorialSession.Active || game.State.IsTop?9:lastBatter);
        }

        public bool CloseIfOpen(){
            if(!popup.activeSelf)return false;
            popup.SetActive(false);
            dialog.SetActive(true);
            return true;
        }

        bool Compatible(int id)=>game.Available(id) && TeamLineup.CanSwap(starter,id);
        void Select(int index){
            if(index<0)return;
            starter=index;
            if(index<9)lastBatter=index;
            reserve=-1;
            if(!TutorialSession.Active)for(int i=10;i<14;i++)if(Compatible(i)){reserve=i;break;}
            Render();
        }

        void Apply(){
            if(!popup.activeInHierarchy || reserve < 10 || !confirm.interactable || !game.Substitute(starter,reserve))return;
            if(TutorialSession.Active)TutorialSession.Replaced = starter==9 && reserve==13;
            int target=System.Array.IndexOf(targets,starter);
            string title=starter==9?"투수 교체":target==0?$"대타   ·   {starter+1}번":target>0?$"대주자   ·   {target}루":$"야수 교체   ·   {starter+1}번";
            string Skills(LineupPlayer player){
                var v=player.stats;
                if(starter==9)return $"구속 {v[1]}   구위 {v[2]}";
                if(target>0)return $"주루 {v[2]}";
                return target==0?$"컨택 {v[0]}   파워 {v[1]}":$"수비 {v[3]}";
            }
            var outgoing=team.players[reserve];
            var incoming=team.players[starter];
            ResetForMatch();
            notices.Enqueue((title,outgoing.name,incoming.name,Skills(outgoing),Skills(incoming)));
            string message=team.players[reserve].name+" OUT    /    "+team.players[starter].name+" IN";
            Select(starter);
            hint.text=message+"     ·     교체 완료";
        }

        void ResetForMatch(){
            if(match==Managers.GameState.MatchId)return;
            match=Managers.GameState.MatchId;
            notices.Clear();
            elapsed=0;
            ticker.gameObject.SetActive(false);
        }

        void LateUpdate(){
            if(notices.Count==0)return;
            ResetForMatch();
            if(notices.Count==0)return;
            if(game.State.IsFinished){
                notices.Clear();
                elapsed=0;
                ticker.gameObject.SetActive(false);
                return;
            }
            if(PauseMenuUI.IsPaused || flow.RollingSlots || overlay.matchup.activeSelf){
                ticker.gameObject.SetActive(false);
                return;
            }
            // A completed play should never bring back a previous substitution.
            if(flow.ReturningToPlay || overlay.change.activeSelf || !flow.IsReady){
                ticker.gameObject.SetActive(false);
                notices.Clear();
                elapsed=0;
                return;
            }
            if(elapsed==0){
                var n=notices.Peek();
                heading.text=n.title;
                outName.text=n.outgoing;
                inName.text=n.incoming;
                outSkills.text=n.before;
                inSkills.text=n.after;
            }
            ticker.gameObject.SetActive(true);
            elapsed+=Time.deltaTime;
            float offset=1-Mathf.Clamp01(Mathf.Min(elapsed,2.35f-elapsed)/.24f);
            ticker.anchoredPosition=rest-Vector2.right*((ticker.rect.width+60)*offset*offset*offset);
            if(elapsed>=2.35f){
                notices.Dequeue();
                elapsed=0;
                ticker.gameObject.SetActive(false);
                ticker.anchoredPosition=rest;
            }
        }

        void Render(){
            // Read-only batting order. Substitutes inherit the existing slot.
            for(int i=0;i<9;i++){
                var player=team.players[i];
                orderNames[i].text=player.name;
                orderPositions[i].text=TeamLineup.Positions[player.position];
            }
            for(int i=0;i<quick.Length;i++){
                int slot=targets[i];
                quick[i].interactable=slot>=0;
                quick[i].targetGraphic.color=slot<0?Muted:slot==starter?Gold:Paper;
                string role=i==0?"대타":$"{i}루 대주자";
                quickLabels[i].text=role+"\n"+(slot>=0?team.players[slot].name:"—");
            }
            int left=0;
            for(int i=0;i<14;i++){
                var p=team.players[i];
                bool playing=i<10,active=i==starter || i==reserve;
                int pos=playing?p.position:i;
                var button=playing?field[pos]:bench[i-10];
                bool available=playing || game.Available(i);
                if(!playing && available)left++;
                button.interactable=playing || Compatible(i);
                button.targetGraphic.color=active?(playing?Gold:Mint):button.interactable?Paper:Muted;
                string role=playing?(i==9?"P":(i+1)+"번")+"  "+TeamLineup.Positions[pos]:
                    !available?"교체 아웃":i<12?"후보 타자":"후보 투수";
                labels[pos].text=role+"\n"+p.name+"  Lv."+p.level;
            }
            remaining.text="교체 가능   "+left+" / 4";
            bool pitcher=starter==9;
            pitchers.targetGraphic.color=pitcher?Gold:Paper;
            batters.targetGraphic.color=pitcher?Paper:Gold;
            var a=team.players[starter];
            var b=reserve<0?null:team.players[reserve];
            for(int i=0;i<2;i++){
                var p=i==0?a:b;
                names[i].text=p==null?"후보 없음":p.name+"   Lv."+p.level;
                portraits[i].gameObject.SetActive(p!=null);
                if(p!=null)Portraits.Set(portraits[i],pitcher,Portraits.Uniform);
            }
            for(int k=0;k<4;k++){
                stats[k].text=(pitcher?TeamLineup.Pitching:TeamLineup.Hitting)[k];
                stats[4+k].text=a.stats[k].ToString();
                stats[8+k].text=b==null?"–":b.stats[k].ToString();
                stats[8+k].color=b==null || b.stats[k]==a.stats[k]?Color.white:b.stats[k]>a.stats[k]?Mint:new Color32(255,132,116,255);
            }
            bool ready=game.CanChange;
            confirm.interactable=ready && b!=null;
            confirm.targetGraphic.color=confirm.interactable?Gold:Muted;
            hint.text=!ready?"투구 준비가 끝난 뒤 교체할 수 있어요":b==null?"교체 가능한 후보가 없어요":"교체된 선수는 이번 경기에 다시 출전할 수 없어요";
        }
    }
}

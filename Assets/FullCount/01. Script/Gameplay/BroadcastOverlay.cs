using System;
using UnityEngine;
using UnityEngine.UI;

namespace FullCount
{
    public sealed class BroadcastOverlay : MonoBehaviour
    {
        [Serializable] public class Card
        {
            public RectTransform root;
            public Image portrait, accent;
            public Text role, player, record, skills;
            [NonSerialized] public Vector2 rest;
            public void Fill(bool red,bool pitcher,string title,string name,string line,bool gold=false)
            {
                Portraits.Set(portrait,pitcher,red);
                accent.color=red?new Color32(237,57,67,255):new Color32(0,151,255,255);
                role.text=title;
                player.text=name;
                record.text=line;
                record.color=gold?new Color32(255,199,47,255):Color.white;
            }
            public void Slide(float elapsed,float distance)
            {
                float t=1-Mathf.Clamp01(elapsed/.26f);
                root.anchoredPosition=rest+Vector2.right*(distance*t*t*t);
            }
        }
        public GameObject matchup, change;
        public Card hitter, pitcher;
        public Card[] next;
        public Button skip;
        public Text skipLabel,score;
        public Image nextAccent;
        public Button previewMatch,previewChange;
        private GameController game;
        private PlayerController flow;
        private OutfieldResultLayout layout;
        private DoublePlayRoulette wheel;
        private PlayResultDisplay display;
        private StadiumScoreboard scoreboard;
        private CanvasGroup debugControls;
        public GameObject regularScoreboard;
        public Renderer[] pitchProps;
        private readonly System.Collections.Generic.List<Renderer> hiddenProps=new System.Collections.Generic.List<Renderer>();
        private void SetPropsHidden(bool hide)
        {
            if(!hide){
                foreach(var prop in hiddenProps)if(prop)prop.forceRenderingOff=false;
                hiddenProps.Clear();
            }else if(hiddenProps.Count==0 && pitchProps!=null){
                foreach(var prop in pitchProps){
                    if(!prop || prop.forceRenderingOff)continue;
                    hiddenProps.Add(prop);
                    prop.forceRenderingOff=true;
                }
            }
        }
        void OnDisable()
        {
            SetPropsHidden(false);
            HideScore(false);
        }
        private CanvasGroup scoreboardGroup;
        private float savedAlpha;
        private bool scoreHidden;
        void HideScore(bool hide){
            if(!scoreboardGroup || hide==scoreHidden)return;
            if(hide)savedAlpha=scoreboardGroup.alpha;
            scoreboardGroup.alpha=hide?0:savedAlpha;
            scoreHidden=hide;
        }
        private float elapsed,previewDuration;
        private bool previewHome=true;
        private Guid match;
        private struct Batting {public int trips,atBats,hits,homers;}
        private readonly Batting[] lines=new Batting[18];

        void Awake()
        {
            game=GetComponent<GameController>();
            flow=GetComponent<PlayerController>();
            wheel=GetComponent<DoublePlayRoulette>();
            layout=GetComponent<OutfieldResultLayout>();
            display=GetComponent<PlayResultDisplay>();
            scoreboard=FindFirstObjectByType<StadiumScoreboard>(FindObjectsInactive.Include);
            if(regularScoreboard && !regularScoreboard.TryGetComponent(out scoreboardGroup))
                scoreboardGroup=regularScoreboard.AddComponent<CanvasGroup>();
            hitter.rest=hitter.root.anchoredPosition;
            pitcher.rest=pitcher.root.anchoredPosition;
            foreach(var row in next)row.rest=row.root.anchoredPosition;
            skip.onClick.AddListener(Skip);
            if(previewMatch){
                var controls=previewMatch.transform.parent.gameObject;
                if(!controls.TryGetComponent(out debugControls))debugControls=controls.AddComponent<CanvasGroup>();
                previewMatch.onClick.AddListener(()=>Preview(false));
            }
            if(previewChange)previewChange.onClick.AddListener(()=>Preview(true));
        }

        private int outsAtChange,hitsAtChange;
        private bool relief;
        private string computerStarter;
        internal void ShowComputerPitcher(int number)
        {
            if (!scoreboard || (number == 0 && computerStarter == null)) return;
            computerStarter ??= scoreboard.AwayName(9) ?? "상대 투수";
            scoreboard.SetAwayPitcher(number == 0 ? computerStarter : number == 1 ? "최준호" : "정민규");
        }

        internal void RefreshLineup(TeamLineup team,int slot=-1){
            if(NetworkGameSession.IsActive)return;
            if(scoreboard)scoreboard.ShowLineup(team);
            if(slot<0 || slot==9){
                relief=slot==9;
                outsAtChange=relief?(TutorialSession.Active?game.State.AwayPitchingOuts:game.State.HomePitchingOuts):0;
                hitsAtChange=relief?(TutorialSession.Active?game.State.HomeHits:game.State.AwayHits):0;
            }else lines[slot]=default;
        }
        internal void Record(GameState before,GameState after,PlayResult result)
        {
            if(before==null || after.CompletedBatters!=before.CompletedBatters+1)return;
            if(match!=Managers.GameState.MatchId){
                match=Managers.GameState.MatchId;
                Array.Clear(lines,0,lines.Length);
            }
            bool away=before.IsTop;
            ref var line=ref lines[away?9+before.AwayCompletedBatters%9:before.HomeCompletedBatters%9];
            line.trips++;
            line.atBats+=away?after.AwayAtBats-before.AwayAtBats:after.HomeAtBats-before.HomeAtBats;
            line.hits+=away?after.AwayHits-before.AwayHits:after.HomeHits-before.HomeHits;
            if(result==PlayResult.HomeRun)line.homers++;
        }

        string NameOf(bool home,int slot,TeamLineup team)
        {
            if(NetworkGameSession.IsActive){
                if(NetworkGameSession.Instance.LocalIsHomeAtMatch==home)return team.players[slot].name;
                return PlayerProfile.MatchName(home)+(slot==9?" 투수":$" {slot+1}번");
            }
            if(TutorialSession.Active)return home ? "COM"+(slot+1) : team.players[slot].name;
            if(home)return team.players[slot].name;
            var name=scoreboard?scoreboard.AwayName(slot):null;
            return !string.IsNullOrWhiteSpace(name)?name:slot==9?"상대 투수":$"상대 {slot+1}번";
        }
        void FillBatter(Card card,bool away,int order,TeamLineup team,bool compact)
        {
            var line=match==Managers.GameState.MatchId?lines[(away?9:0)+order]:default;
            string text=line.trips==0?"첫 타석":$"{line.atBats}타수 "+(line.homers>0?$"{line.homers}홈런":$"{line.hits}안타");
            card.Fill(Portraits.IsRed(!away),false,compact?$"{order+1}번":$"{(away?"AWAY":"HOME")}   {order+1}번 타자",
                NameOf(!away,order,team),text,line.homers>0);
        }
        internal void Plate(bool show,byte[] packet,bool? demoAway=null)
        {
            matchup.SetActive(show);
            if(!show)return;
            elapsed=0;
            var s=game.State;
            bool away=demoAway??s.IsTop;
            var team=game.FieldTeam;
            if(demoAway.HasValue){
                var copy=s.Copy();
                copy.IsTop=away;
                packet=MatchSkills.Plate(copy,MatchSkills.Pack(team),Array.Empty<PocketKind>());
            }
            int outs=away?s.HomePitchingOuts:s.AwayPitchingOuts;
            FillBatter(hitter,away,(away?s.AwayCompletedBatters:s.HomeCompletedBatters)%9,team,false);
            if(away!=TutorialSession.Active)outs-=outsAtChange;
            int hits = away ? s.AwayHits - (TutorialSession.Active ? 0 : hitsAtChange)
                            : s.HomeHits - (TutorialSession.Active ? hitsAtChange : 0);
            bool bullpen = relief && away != TutorialSession.Active;
            if (!away && SoloOpponent.Active && flow.Stamina && flow.Stamina.ComputerRelievers > 0)
            {
                bullpen = true;
                outs -= flow.Stamina.ComputerOutsAtChange;
                hits -= flow.Stamina.ComputerHitsAtChange;
            }
            string role = (away ? "HOME" : "AWAY") + (bullpen ? "   구원 투수" : "   선발 투수");
            pitcher.Fill(Portraits.IsRed(away),true,role,NameOf(away,9,team),
                $"{outs/3}.{outs%3}이닝   {hits}피안타");
            hitter.skills.text=$"컨택 {packet[0]}    파워 {packet[1]}    주루 {packet[2]}";
            pitcher.skills.text=$"구속 {packet[5]}    구위 {packet[6]}    제구 {packet[7]}";
            hitter.Slide(0,-240);
            pitcher.Slide(0,240);
        }
        internal void NextBatters(bool show)
        {
            if(!change)return;
            HideScore(show || (wheel && wheel.IsVisible));
            change.SetActive(show);
            if(!show)return;
            elapsed=0;
            var s=game.State;
            var team=game.FieldTeam;
            int first=s.IsTop?s.AwayCompletedBatters:s.HomeCompletedBatters;
            for(int i=0;i<3;i++){
                FillBatter(next[i],s.IsTop,(first+i)%9,team,true);
                next[i].Slide(0,-700);
            }
            nextAccent.color=next[0].accent.color;
            score.text=$"{s.Inning}회 {(s.IsTop?"초":"말")}     원정 {s.AwayScore}     홈 {s.HomeScore}";
            skipLabel.gameObject.SetActive(!NetworkGameSession.IsActive);
            skip.interactable=!NetworkGameSession.IsActive;
            change.transform.SetAsLastSibling();
        }
        private void Preview(bool sideChange)
        {
            if(!CanPreview())return;
            layout.PreviewingBonus=true;
            flow.RefreshPreparation();
            if(sideChange){
                previewDuration=display.PreviewChangeOnField();
            }else{
                previewDuration=2.6f;
                Plate(true,null,!previewHome);
                previewHome=!previewHome;
            }
        }
        private bool CanPreview()=>GameModeSelection.DebugPitcher.HasValue && !NetworkGameSession.IsActive &&
            !PauseMenuUI.IsPaused && flow.IsReady && !layout.Rolling && !flow.ReturningToPlay &&
            !game.IsTimeoutPending && !GetComponent<PitchInput>().IsCharging;
        private void EndPreview()
        {
            previewDuration=0;
            if(change.activeSelf)display.EndChangePreview();
            NextBatters(false);
            Plate(false,null);
            layout.PreviewingBonus=false;
            layout.FinishBonuses();
        }
        void Skip()
        {
            if(elapsed<.25f || PauseMenuUI.IsPaused || NetworkGameSession.IsActive)return;
            if(previewDuration>0)EndPreview();
            else display.SkipChange();
        }
        void LateUpdate()
        {
            HideScore(change.activeSelf || (wheel && wheel.IsVisible));
            SetPropsHidden(matchup.activeSelf || change.activeSelf);
            if(previewMatch && previewChange){
                bool unobstructed=!matchup.activeSelf && !change.activeSelf && !(wheel && wheel.IsVisible);
                debugControls.alpha=unobstructed?1:0;
                debugControls.blocksRaycasts=unobstructed;
                bool visible=GameModeSelection.DebugPitcher.HasValue;
                if(previewMatch.gameObject.activeSelf!=visible){
                    previewMatch.gameObject.SetActive(visible);
                    previewChange.gameObject.SetActive(visible);
                }
                if(visible)previewMatch.interactable=previewChange.interactable=CanPreview();
            }
            if(!matchup.activeSelf && !change.activeSelf)return;
            if(PauseMenuUI.IsPaused || (NetworkGameSession.IsActive && NetworkGameSession.Instance.MatchPaused))return;
            elapsed+=Time.deltaTime;
            if(change.activeSelf){
                for(int i=0;i<3;i++)next[i].Slide(elapsed-i*.09f,-700);
            }else{
                hitter.Slide(elapsed,-240);
                pitcher.Slide(elapsed,240);
            }
            if(previewDuration>0 && elapsed>=previewDuration)EndPreview();
        }
    }
}

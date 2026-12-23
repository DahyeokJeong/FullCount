using UnityEngine;
using UnityEngine.UI;
namespace FullCount
{
    // TestScene only. The preview uses the same rule and presentation path as a plate appearance.
    public sealed class ContactBonusPreview : MonoBehaviour
    {
        public OutfieldResultLayout layout;
        public Button preview, sequence;
        public Button[] contact, power;
        public Button debugToggle, switchRole;
        public Button doublePlay, sacrificeFly;
        public Button[] runLevels, defenseLevels;
        public Button[] pitching;
        public Button growthPreview,resetPitching,scorePreview;
        private MatchResultPanel results;
        private readonly int[] levels=new int[4];
        private readonly string[] statNames={"체력","구속","구위","제구"};
        private bool hasPitchTests;
        private DoublePlayRoulette roulette;
        private int running=3, defense=2;
        private bool hasRouletteControls;
        private Text debugText, roleText;
        private DemoAutoPitcher cpu;
        private bool debugging;
        private PlayerController flow;
        private GameController game;
        private PitchInput pitch;
        private int queued=-1, tier;
        void Queue(int skill,int level=0){queued=skill;tier=level;}
        void Awake()
        {
            flow=layout.GetComponent<PlayerController>();
            game=layout.GetComponent<GameController>();
            pitch=layout.GetComponent<PitchInput>();
            cpu=layout.GetComponent<DemoAutoPitcher>();
            roulette=layout.GetComponent<DoublePlayRoulette>();
            debugText=debugToggle.GetComponentInChildren<Text>(true);
            roleText=switchRole.GetComponentInChildren<Text>(true);
            debugToggle.onClick.AddListener(()=>SetMode(!debugging,false));
            switchRole.onClick.AddListener(()=>SetMode(true,!GameModeSelection.ComputerIsBatting));
            BindRoulette();
            BindPitchTests();
            DisplayMode();
            preview.onClick.AddListener(()=>Queue(8));
            sequence.onClick.AddListener(()=>Queue(2));
            for(int i=0;i<3;i++){
                int level=i+1;
                contact[i].onClick.AddListener(()=>Queue(0,level));
                power[i].onClick.AddListener(()=>Queue(1,level));
            }
        }
        void BindPitchTests()
        {
            if(pitching==null || pitching.Length!=4 || !resetPitching || !growthPreview)return;
            foreach(var button in pitching)if(!button)return;
            hasPitchTests=true;
            if(scorePreview)scorePreview.onClick.AddListener(()=>flow.GetComponent<PlayResultDisplay>().TestScore());
            for(int i=0;i<4;i++){
                int id=i;
                pitching[i].onClick.AddListener(()=>PreviewSkill(id));
            }
            resetPitching.onClick.AddListener(ResetSkills);
            results=FindFirstObjectByType<MatchResultPanel>(FindObjectsInactive.Include);
            growthPreview.onClick.AddListener(()=>{
                if(results && !layout.Rolling && flow.IsReady && !pitch.IsCharging)results.PreviewGrowth();
            });
        }
        void ResetSkills()
        {
            if(layout && layout.Bonus)layout.Bonus.ClearPitcherPreview();
            for(int i=0;i<4;i++){
                levels[i]=0;
                pitching[i].GetComponentInChildren<Text>(true).text=statNames[i]+"  ·  기본";
            }
        }
        void PreviewSkill(int id)
        {
            if(!debugging || layout.Rolling || !flow.IsReady || pitch.IsCharging)return;
            int tier=levels[id]=(levels[id]+1)%4;
            var bonus=layout.Bonus;
            bonus.PreviewPitcher(id+4,tier);
            string effect=id switch {
                0=>$"소모 {bonus.Boost(4):0.0}",
                1=>$"직구 {flow.ReviewSpeed(flow.MaximumPitchSpeed*(1+bonus.Boost(5))):0}",
                2=>$"{tier}칸 하락",
                _=>$"정확 {bonus.Boost(7)*100:0}%"
            };
            pitching[id].GetComponentInChildren<Text>(true).text=$"{statNames[id]} {tier}\n{effect}";
        }
        void BindRoulette()
        {
            if(!roulette || !doublePlay || !sacrificeFly || runLevels?.Length!=3 || defenseLevels?.Length!=3)return;
            hasRouletteControls=true;
            for(int i=0;i<3;i++){
                int n=i+1;
                runLevels[i].onClick.AddListener(()=>{running=running==n?0:n;ShowTiers();});
                defenseLevels[i].onClick.AddListener(()=>{defense=defense==n?0:n;ShowTiers();});
            }
            doublePlay.onClick.AddListener(()=>Spin(false));
            sacrificeFly.onClick.AddListener(()=>Spin(true));
            ShowTiers();
        }
        void ShowTiers()
        {
            for(int i=0;i<3;i++){
                var idle=new Color32(35,55,83,255);
                runLevels[i].targetGraphic.color=running==i+1?new Color32(0,137,95,255):idle;
                defenseLevels[i].targetGraphic.color=defense==i+1?new Color32(37,100,202,255):idle;
            }
        }
        void Spin(bool fly)
        {
            if(!debugging || layout.Rolling || !flow.IsReady || pitch.IsCharging)return;
            if(roulette.Preview(fly,running,defense,_=>FinishSpin())){
                flow.PreviewingRoulette=true;
                flow.RefreshPreparation();
            }
        }
        void FinishSpin()
        {
            flow.PreviewingRoulette=false;
            flow.RefreshPreparation();
        }
        void DisplayMode()
        {
            debugText.text=debugging?"디버그 ON":"디버그 OFF";
            debugToggle.targetGraphic.color=debugging?new Color(.02f,.5f,.33f):new Color(.14f,.23f,.34f);
            switchRole.gameObject.SetActive(debugging);
            if(debugging)roleText.text=GameModeSelection.ComputerIsBatting?"타자로 전환":"투수로 전환";
            preview.gameObject.SetActive(debugging);
            sequence.gameObject.SetActive(debugging);
            if(hasPitchTests){
                foreach(var b in pitching)b.gameObject.SetActive(debugging);
                resetPitching.gameObject.SetActive(debugging);
                growthPreview.gameObject.SetActive(debugging);
                if(scorePreview)scorePreview.gameObject.SetActive(true);
            }
            if(hasRouletteControls){
                foreach(var b in runLevels)b.gameObject.SetActive(debugging);
                foreach(var b in defenseLevels)b.gameObject.SetActive(debugging);
                doublePlay.gameObject.SetActive(debugging);
                sacrificeFly.gameObject.SetActive(debugging);
            }
            foreach(var b in contact)b.gameObject.SetActive(debugging);
            foreach(var b in power)b.gameObject.SetActive(debugging);
        }
        void SetMode(bool enabledMode,bool pitcher)
        {
            debugging=enabledMode;
            if(!debugging){
                layout.Bonus.PreviewContactTier=null;
                if(hasPitchTests)ResetSkills();
            }
            queued=-1;
            GameModeSelection.DebugPitcher=debugging?pitcher:(bool?)null;
            cpu.StopPractice();
            if(!GameModeSelection.ComputerIsBatting && flow.Preparation.IsPrepared)cpu.StartPractice();
            flow.RefreshPreparation();
            DisplayMode();
        }
        void OnDisable()
        {
            if(flow && flow.PreviewingRoulette){
                if(roulette)roulette.Cancel();
                flow.PreviewingRoulette=false;
            }
            if(debugging && layout && layout.Bonus)layout.Bonus.PreviewContactTier=null;
            if(debugging && hasPitchTests)ResetSkills();
            if(debugging)GameModeSelection.DebugPitcher=null;
            debugging=false;
        }
        void Update()
        {
            if(flow.PreviewingRoulette && !roulette.IsActive)FinishSpin();
            bool available=!NetworkGameSession.IsActive && !PauseMenuUI.IsPaused &&
                !(results && results.growthPanel && results.growthPanel.activeSelf) &&
                (!roulette || !roulette.IsVisible) && !layout.PreviewingBonus && !flow.ReturningToPlay && flow.IsReady &&
                !game.IsTimeoutPending && !pitch.IsCharging && layout.RollNumber>0;
            available &= !flow.EffectsPreview;
            debugToggle.interactable=switchRole.interactable=available && !layout.Rolling &&
                GameModeSelection.IsSingleMatch && !game.IsFinished;
            if(scorePreview)scorePreview.interactable=available && !layout.Rolling && !(results && results.IsShowing);
            if(!debugging)return;
            if(queued>=0 && available && !layout.Rolling){
                if(queued==0)layout.Bonus.PreviewContactTier=tier;
                layout.Bonus.PreviewSequence(queued,tier);
                queued=-1;
            }
            bool ready=available && queued<0 && !layout.PreviewingBonus;
            preview.interactable=sequence.interactable=ready;
            if(hasPitchTests){
                foreach(var b in pitching)b.interactable=ready && !layout.Rolling;
                growthPreview.interactable=resetPitching.interactable=ready && !layout.Rolling;
            }
            if(hasRouletteControls){
                bool enabled=ready && !layout.Rolling;
                foreach(var b in runLevels)b.interactable=enabled;
                foreach(var b in defenseLevels)b.interactable=enabled;
                doublePlay.interactable=sacrificeFly.interactable=enabled;
            }
            foreach(var button in contact)button.interactable=ready;
            foreach(var button in power)button.interactable=ready;
        }
    }
}

using System;
using UnityEngine;
using UnityEngine.UI;

namespace FullCount
{
    public sealed class BonusDirector : MonoBehaviour
    {
        [Serializable] public class Cue
        {
            public Text caption;
            public AudioClip sound;
            public Color tint=Color.white;
        }
        public Cue[] cues;
        public OutfieldNameplates plates;
        public Image batterPortrait,pitcherPortrait;
        [Min(.1f)] public float stageSeconds=1.5f;
        public float[] advanceChance={0,.1f,.25f,.5f};
        public float[] speedBoost={0,.1f,.2f,.35f};
        public float[] controlChance={.6f,.7f,.85f,1f};
        public float[] pitchCost={3.5f,3f,2.5f,2f};
        public float exhaustedSpeed=-.10f, exhaustedControl=.40f;
        private PitchStamina stamina;
        public float lift=.55f;
        [Min(.1f)] public float perfectSeconds=2f;
        private float AttackSeconds => TutorialSession.First && !IsDemo ? Mathf.Max(1.35f, stageSeconds) : stageSeconds;
        internal float StageDuration => phase == 2 ? perfectSeconds : phase == 0 ? AttackSeconds : stageSeconds;
        internal byte[] Packet {get;private set;}
        private OutfieldResultLayout layout;
        private AudioSource speaker;
        private PocketKind[] board, settled;
        private bool[] attack;
        private int[] effects;
        private int phase=-1;
        private bool perfectApplied;

        private void ResetPerfect() => perfectApplied = false;
        private void OnEnable() => GetComponent<PlayerController>().PlayReset += ResetPerfect;
        private void OnDisable()
        {
            if(reels!=null)foreach(var reel in reels)reel?.HideBonus();
            if (TryGetComponent<PlayerController>(out var flow)) flow.PlayReset -= ResetPerfect;
        }
        private float started;

        private readonly float[] since=new float[9];
        private readonly bool[] active=new bool[9];
        private OutfieldNameplates.Reel[] reels;
        private static readonly int[] PitcherCues={4,5,7};
        private int nextPitcherCue=PitcherCues.Length;
        private float nextCueTime;
        [Header("Bonus captions")]
        public Vector2 captionPosition=new Vector2(0,254);
        public float captionSpacing=86f;
        private bool Paused=>PauseMenuUI.IsPaused || (NetworkGameSession.IsActive && NetworkGameSession.Instance.MatchPaused);

        private void Awake()
        {
            layout=GetComponent<OutfieldResultLayout>();
            stamina=GetComponent<PitchStamina>();
            speaker=gameObject.AddComponent<AudioSource>();
            speaker.playOnAwake=false;
            foreach(var cue in cues)cue.caption.gameObject.SetActive(false);
            ShowPlayers(false);
        }

        internal void ShowPlayers(bool visible)
        {
            if(TryGetComponent<BroadcastOverlay>(out var overlay)){
                overlay.Plate(visible,Packet);
                return;
            }
            if(visible){
                bool top=Managers.GameState.State.IsTop;
                Portraits.Set(batterPortrait,false,Portraits.Team(!top));
                Portraits.Set(pitcherPortrait,true,Portraits.Team(top));
            }
            batterPortrait.gameObject.SetActive(visible);
            pitcherPortrait.gameObject.SetActive(visible);
        }

        private readonly int[] previewPitcher = {-1,-1,-1,-1};
        internal void ClearPitcherPreview() => Array.Fill(previewPitcher,-1);
        internal void PreviewPitcher(int skill,int tier)
        {
            if(NetworkGameSession.IsActive || !GameModeSelection.DebugPitcher.HasValue)return;
            if(skill==6){
                if(tier>0) PreviewSequence(6,tier);
                return;
            }
            previewPitcher[skill-4]=tier;
            if(tier>0)Play(skill);
        }
        internal int EffectiveTier(int k){
            int tier=previewPitcher[k-4];
            if(tier<0 || !GameModeSelection.DebugPitcher.HasValue)
                tier=Packet==null?0:LineupPlayer.Tier(Packet[k]);
            if(!stamina || k==4)return tier;
            if(stamina.Remaining<=0)return 0;
            return Mathf.Max(0,tier-PitchStamina.WarningLevel(stamina.Remaining));
        }
        internal int MaxStamina{
            get{
                int tier=previewPitcher[0];
                if(tier>=0 && GameModeSelection.DebugPitcher.HasValue)
                    return tier==0?40:tier==1?45:tier==2?60:80;
                return Packet==null?40:Mathf.Clamp((int)Packet[4],40,80);
            }
        }
        public float Boost(int k){
            bool empty=stamina && stamina.Remaining<=0;
            switch(k){
                case 4:return pitchCost[EffectiveTier(4)];
                case 5:return empty?exhaustedSpeed:speedBoost[EffectiveTier(5)];
                case 7:return empty?exhaustedControl:controlChance[EffectiveTier(7)];
                default:return 0;
            }
        }

        internal void ResetPlate(byte[] packet,bool announcePitcher=true)
        {
            ResetPerfect();
            EndMotion();
            previewBackup=null;
            GetComponent<OutfieldResultLayout>().PreviewingBonus=false;
            layout=GetComponent<OutfieldResultLayout>();
            Packet=packet;
            nextPitcherCue=announcePitcher?0:PitcherCues.Length;
            nextCueTime=.22f;
            board=new PocketKind[layout.Slots.Length];
            attack=new bool[board.Length];
            for(int i=0;i<board.Length;i++)board[i]=(PocketKind)packet[8+i];
            reels=null;
            settled=null;

            for(int i=0;i<active.Length;i++){
                active[i]=false;
                cues[i].caption.gameObject.SetActive(false);
            }
            ShowPlayers(!TutorialSession.HoldReels);
        }

        private bool[] previousAttack;
        private byte[] previewBackup;
        internal int? PreviewContactTier { get; set; }
        internal int ContactTier => PreviewContactTier ??
            ((previewBackup ?? Packet) is { Length: > 0 } data ? LineupPlayer.Tier(data[0]) : 0);
        internal bool IsDemo=>previewBackup!=null;
        private SweetSpotImpactEffect previewImpact;
        internal void PreviewSequence(int skill,int tier)
        {
            if(!layout || layout.Rolling || settled==null || NetworkGameSession.IsActive || IsDemo)return;
            previousAttack=(bool[])attack.Clone();
            previewBackup=Packet;
            var packet=(byte[])Packet.Clone();
            for(int i=0;i<8;i++)packet[i]=40;
            if(skill==2){packet[0]=45;packet[1]=60;packet[6]=45;}
            if(skill==0 || skill==1 || skill==6)packet[skill]=(byte)(tier==1?45:tier==2?60:80);
            Packet=packet;
            var target=skill==0?PocketKind.Out:PocketKind.Single;
            int needed=skill==8?1:skill==1?Math.Max(2,tier):tier;
            for(int i=0;i<board.Length;i++){
                board[i]=skill==8?settled[i]:(PocketKind)packet[i+8];
                if(skill==8?board[i]!=PocketKind.HomeRun:board[i]==target)needed--;
            }
            for(int i=0;i<board.Length;i++){
                if(needed>0 && board[i]!=target){board[i]=target;needed--;}
                Present(i,1);
            }
            Array.Clear(attack,0,attack.Length);
            layout.PreviewingBonus=true;
            layout.GetComponent<PlayerController>().RefreshPreparation();
            if(skill==8){
                previewImpact=GetComponent<SweetSpotImpactEffect>();
                if(previewImpact)previewImpact.PreviewPerfect();
                phase=5; // Keep the impact camera until the swing ends, then show the fence.
            }else{
                phase=4;
                started=Time.unscaledTime;
            }
        }

        internal void BeginStages()
        {
            nextPitcherCue=PitcherCues.Length;
            foreach(int id in PitcherCues)HideCue(id);
            BindReels();
            StartStage(0);
        }

        void BindReels()
        {
            if(reels!=null)return;
            reels=new OutfieldNameplates.Reel[board.Length];
            foreach(var reel in plates.Reels){
                int index=Array.IndexOf(layout.Slots,reel.slot);
                if(index>=0)reels[index]=reel;
            }
        }
        internal bool Busy=>phase==0 || phase==1;

        void StartStage(int stage)
        {
            phase=stage;
            started=Time.unscaledTime;
            effects=MatchSkills.Plan(board,Packet,stage,attack,out var targets,stage==1&&!IsDemo?EffectiveTier(6):-1);
            bool any=false;
            for(int i=0;i<effects.Length;i++){
                int id=effects[i];
                if(id<0)continue;
                any=true;
                reels[i]?.ShowBonus(cues[id].caption,cues[id].tint);
                if(Array.IndexOf(effects,id)==i)PlaySound(id);
                board[i]=targets[i];
                if(!IsDemo)layout.Slots[i].trigger.Configure(board[i]);
            }
            if(!any)FinishStage();
        }

        void FinishStage()
        {
            int last=phase;
            EndMotion();
            if((last==1 || last==2) && IsDemo){
                phase=3;
                effects=null;
                started=Time.unscaledTime;
                return;
            }
            if(last==2)settled=(PocketKind[])board.Clone();
            if(last==0){
                HideCue(0);
                HideCue(1);
                StartStage(1);
            }
            else if(last==1 || last==3){
                if(IsDemo){
                    Packet=previewBackup;
                    previewBackup=null;
                    layout.PreviewingBonus=false;
                    for(int i=0;i<board.Length;i++){
                        board[i]=settled[i];
                        attack[i]=previousAttack[i];
                        Present(i,1);
                    }
                }else settled=(PocketKind[])board.Clone();
                ShowPlayers(false);
                layout.FinishBonuses();
            }
        }

        void EndMotion()
        {
            if(reels!=null && effects!=null)
                for(int i=0;i<effects.Length;i++)if(effects[i]>=0){ Present(i,1); reels[i]?.HideBonus(); }
            phase=-1;
        }

        void Present(int i,float progress)
        {
            var r=reels[i];
            if(r==null || !r.root)return;
            float pulse=progress>=1?0:Mathf.Sin(progress*Mathf.PI);
            var tint=OutfieldResultLayout.ColorFor(board[i]);
            r.root.position=r.rest + Vector3.up*((phase==1?-1:1)*lift*pulse);
            r.root.localScale=Vector3.one*(.01f*(1+(phase==2?.2f:.13f)*pulse));
            r.current.text=OutfieldResultLayout.Label(board[i]);
            layout.Tint(r.slot,Color.Lerp(tint,Color.white,pulse*.5f));
            r.face.color=Color.Lerp(new Color(.025f,.055f,.11f),tint,.32f+pulse*.4f);
            r.rim.color=Color.Lerp(tint,Color.white,pulse);
        }

        internal void OnPerfect()
        {
            if(settled==null || phase>=0 || perfectApplied)return;
            perfectApplied=true;
            StartStage(2);
        }

        internal void SyncPitch(byte[] results)
        {
            if(settled==null || phase>=0)return;
            bool diff=false;
            for(int i=0;i<board.Length;i++)diff|=(byte)settled[i]!=results[i];
            if(diff)OnPerfect();

        }

        internal void Play(int id,int row=0)
        {
            var cue=cues[id];
            var text=cue.caption;
            text.color=cue.tint;
            var rect=text.rectTransform;
            rect.anchoredPosition=captionPosition-Vector2.up*(row*captionSpacing);
            rect.localScale=Vector3.one*.55f;
            text.gameObject.SetActive(true);
            text.transform.SetAsLastSibling();
            since[id]=Time.unscaledTime;
            active[id]=true;
            PlaySound(id);
        }

        internal void PlaySound(int id)
        {
            var clip=cues[id].sound;
            if(clip)speaker.PlayOneShot(clip,.58f * GameSettingsPanel.EffectsVolume);
        }

        private void HideCue(int id)
        {
            if(!active[id])return;
            active[id]=false;
            cues[id].caption.gameObject.SetActive(false);
        }

        // Persistent skills are introduced during the existing reel animation.
        private void UpdatePitcherCues()
        {
            if(nextPitcherCue>=PitcherCues.Length || layout.ReelTime<nextCueTime)return;
            while(nextPitcherCue<PitcherCues.Length){
                int id=PitcherCues[nextPitcherCue++];
                if(EffectiveTier(id)==0 || (stamina && stamina.Remaining<=0))continue;
                foreach(int other in PitcherCues)HideCue(other);
                Play(id);
                nextCueTime=layout.ReelTime+.85f;
                break;
            }
        }

        void LateUpdate()
        {
            if(Paused){
                started+=Time.unscaledDeltaTime;
                for(int i=0;i<9;i++)since[i]+=Time.unscaledDeltaTime;
                return;
            }
            UpdatePitcherCues();
            if(phase==5){
                if(!previewImpact || !previewImpact.IsPreviewing){
                    StartStage(2);
                }
            }else if(phase==4){
                if(Time.unscaledTime-started>.35f)BeginStages();
            }else if(phase==3){
                if(Time.unscaledTime-started>.75f)FinishStage();
            }else if(phase>=0){
                float t=Mathf.Clamp01((Time.unscaledTime-started)/StageDuration);
                for(int i=0;i<effects.Length;i++)if(effects[i]>=0)Present(i,t);
                if(t>=1)FinishStage();
            }
            for(int i=0;i<9;i++){
                if(!active[i])continue;
                var label=cues[i].caption;
                float t=(Time.unscaledTime-since[i])/(i==8?perfectSeconds:i==1?AttackSeconds:stageSeconds);
                label.rectTransform.localScale=Vector3.one*(t<.28f ? Mathf.SmoothStep(.55f,1.23f,t/.28f) : Mathf.SmoothStep(1.23f,1,(t-.28f)/.54f));
                if(t>=1)HideCue(i);
            }
        }
    }
}

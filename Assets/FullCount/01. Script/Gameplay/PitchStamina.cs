using System;
using UnityEngine;

namespace FullCount {

public sealed class PitchStamina : MonoBehaviour
{

    private PlayerController flow;
    private BonusDirector bonus;
    private GameStateManager stateManager;
    private Guid match;
    private float home=1f,away=1f;
    private bool top;
    public float Remaining => top?home:away;
    public float BeforeLastRelease { get; private set; }=1;
    public int Maximum=>bonus?bonus.MaxStamina:40;
    public float Current=>Maximum*Remaining;
    private void OnEnable(){
        Managers.Initialize();
        flow=GetComponent<PlayerController>();
        bonus=GetComponent<BonusDirector>();
        stateManager=Managers.GameState;
        flow.Pitched+=Consume;
        stateManager.StateChanged+=StateChanged;
        StateChanged(stateManager.State);
    }
    private void OnDisable(){
        if(flow)flow.Pitched-=Consume;
        if(stateManager!=null)stateManager.StateChanged-=StateChanged;
    }
    internal static int WarningLevel(float remaining)=>remaining<=.10001f?2:remaining<=.30001f?1:0;
    internal void ReplaceHomePitcher(){
        home=1f;
        if(top)BeforeLastRelease=1;
    }
    internal int ComputerRelievers { get; private set; }
    internal int ComputerOutsAtChange { get; private set; }
    internal int ComputerHitsAtChange { get; private set; }

    internal void PrepareComputerPitcher(GameState state){
        if (!SoloOpponent.Active || state.IsTop || state.IsFinished || ComputerRelievers >= 2) return;
        bool scoringThreat = state.secondSlot > 0 || state.thirdSlot > 0;
        if (away > (scoringThreat ? .30f : .20f)) return;
        ComputerRelievers++;
        ComputerOutsAtChange = state.AwayPitchingOuts;
        ComputerHitsAtChange = state.HomeHits;
        away = BeforeLastRelease = 1f;
        GetComponent<BroadcastOverlay>()?.ShowComputerPitcher(ComputerRelievers);
    }

    private void StateChanged(GameState s){
        if(s==null)return;
        if(match!=stateManager.MatchId){
            match=stateManager.MatchId;
            home=away=BeforeLastRelease=1;
            ComputerRelievers=ComputerOutsAtChange=ComputerHitsAtChange=0;
            GetComponent<BroadcastOverlay>()?.ShowComputerPitcher(0);
        }
        bool defending = s.IsTop != TutorialSession.Active;
        if(top!=defending){top=defending;BeforeLastRelease=Remaining;}
    }
    internal static float LossForPower(float baseline,float charge){
        float g=Mathf.Clamp01(charge);
        return baseline*(.75f+g*g);
    }
    public float Cost(float charge)=>LossForPower(bonus?bonus.Boost(4):3.5f,charge);
    private void Consume(float speed){
        if(NetworkGameSession.IsRemote)return;
        BeforeLastRelease=Remaining;
        ApplyNetwork(Remaining-Cost(flow.CurrentPitchCharge)/Maximum);
    }
    public void ApplyNetwork(float value){
        float fraction=value<.000001f?0:Mathf.Clamp01(value);
        if(top)home=fraction;else away=fraction;
    }
}
}

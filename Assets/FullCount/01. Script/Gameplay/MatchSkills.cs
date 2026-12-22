using System;
using UnityEngine;
namespace FullCount
{
    internal static class MatchSkills
    {
        public static byte[] Pack(TeamLineup team)
        {
            var data=new byte[40];
            for(int i=0;i<10;i++)
                for(int k=0;k<4;k++)
                    data[4*i+k]=(byte)Mathf.Clamp(team.players[i].stats[k],40,80);
            return data;
        }
        public static bool Valid(byte[] a)
        {
            if(a==null || a.Length!=40)return false;
            for(int i=0;i<10;i++){
                int spent=0;
                for(int k=0;k<4;k++){
                    int value=a[i*4+k];
                    if(value<40 || value>80)return false;
                    spent+=value-40;
                }
                if(spent>LineupPlayer.StarterPoints+GrowthRules.Current.maxPoints)return false;
            }
            return true;
        }
        public static byte[] Plate(GameState s,byte[] local,PocketKind[] original)
        {
            bool hostAway=TutorialSession.Active || NetworkGameSession.IsActive && NetworkGameSession.Instance.HostPlaysAway;
            byte[] guest=NetworkGameSession.IsActive ? NetworkGameSession.Instance.GuestSkills : null;
            var attack=s.IsTop==hostAway ? local : guest;
            var defense=s.IsTop==hostAway ? guest : local;
            var packet=new byte[17+original.Length];
            int batter=(s.IsTop?s.AwayCompletedBatters:s.HomeCompletedBatters)%9;
            for(int k=0;k<4;k++){
                packet[k]=attack?[4*batter+k] ?? 40;
                packet[4+k]=defense?[36+k] ?? 40;
            }
            int field=0;
            for(int i=0;i<9;i++) field+=defense?[4*i+3] ?? 40;
            packet[3]=(byte)Mathf.RoundToInt(field/9f);
            for(int i=0;i<original.Length;i++)packet[8+i]=(byte)original[i];
            int at=8+original.Length;
            foreach(int slot in new[]{s.firstSlot,s.secondSlot,s.thirdSlot})
                for(int k=0;k<3;k++)packet[at++]=slot>0 && attack!=null ? attack[(slot-1)*4+k] : (byte)40;
            return packet;
        }

        // Plan against a snapshot. Unavailable targets are skipped, never substituted.
        public static int[] Plan(PocketKind[] board,byte[] skills,int stage,bool[] attack,out PocketKind[] targets,int stuffTier=-1)
        {
            var result=(PocketKind[])board.Clone();
            targets=result;
            var effects=new int[board.Length];
            Array.Fill(effects,-1);
            void Replace(PocketKind from,PocketKind to,int amount,int cue){
                for(int pass=0;pass<(stage==1?2:1)&&amount>0;pass++)
                    for(int i=0;i<board.Length&&amount>0;i++){
                        if(board[i]!=from || effects[i]>=0 || (stage==1 && attack[i]!=(pass==0)))continue;
                        effects[i]=cue;
                        result[i]=to;
                        if(stage==0)attack[i]=true;
                        amount--;
                    }
            }
            if(stage==0){
                Array.Clear(attack,0,attack.Length);
                Replace(PocketKind.Out,PocketKind.Single,LineupPlayer.Tier(skills[0]),0);
                int power=LineupPlayer.Tier(skills[1]);
                if(power==1)Replace(PocketKind.Single,PocketKind.Double,2,1);
                if(power==2)Replace(PocketKind.Single,PocketKind.Double,1,1);
                if(power==3)Replace(PocketKind.Single,PocketKind.Triple,1,1);
                if(power>=2)Replace(PocketKind.Single,PocketKind.HomeRun,power-1,1);
            }else if(stage==1){
                int stuff=stuffTier<0?LineupPlayer.Tier(skills[6]):stuffTier;
                Replace(PocketKind.Single,PocketKind.Out,stuff==3?2:Math.Min(stuff,1),6);
                if(stuff==2)Replace(PocketKind.Double,PocketKind.Single,1,6);
                if(stuff==3)Replace(PocketKind.HomeRun,PocketKind.Single,1,6);
            }else{
                var lowest=PocketKind.HomeRun;
                foreach(var kind in board)if(kind<lowest)lowest=kind;
                if(lowest!=PocketKind.HomeRun)
                    Replace(lowest,lowest==PocketKind.Out?PocketKind.Single:lowest+1,1,8);
            }
            return effects;
        }
    }
}

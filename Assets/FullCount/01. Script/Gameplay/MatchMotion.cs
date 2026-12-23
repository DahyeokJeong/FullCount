using System;
using UnityEngine;

namespace FullCount
{
    // Only presentation poses are delayed. Match state and input remain on the latest frame.
    internal sealed class MatchMotion
    {
        internal struct Pose
        {
            public uint sequence;
            public double time;
            public Vector3 ball;
            public Quaternion spin, bat, door;
            public int lane;
        }

        readonly Pose[] poses=new Pose[12];
        int head, count;
        double cursor, lastArrival, jitter;
        internal int Stamp { get; private set; }
        internal float JitterMs => (float)(jitter*1000);
        internal int Starved { get; private set; }
        internal void Push(GameFrameMessage frame,double sent,double arrival,bool reset)
        {
            if(reset || count==0 || sent<poses[head].time || sent-poses[head].time>.25)
            {
                count=0;
                cursor=sent-.05;
                Stamp=0;
            }
            else if(sent>poses[head].time)
            {
                double diff=Math.Abs(arrival-lastArrival-(sent-poses[head].time));
                jitter+=.1*(Math.Min(.1,diff)-jitter);
            }
            if(count==0 || sent!=poses[head].time)
            {
                head=(head+1)%poses.Length;
                count=Math.Min(count+1,poses.Length);
            }
            lastArrival=arrival;
            poses[head]=new Pose{sequence=frame.sequence,time=sent,ball=frame.ballPosition,
                spin=frame.ballRotation,bat=frame.batRotation,door=frame.trapRotation,lane=frame.prediction};
        }

        internal Pose Sample(double now,float dt)
        {
            var latest=poses[head];
            double target=latest.time+Math.Min(.04,now-lastArrival)-Math.Min(.085,.044+jitter);
            double distance=target-cursor;
            cursor=Math.Min(latest.time,distance>.13?target:cursor+dt*Math.Clamp(1+distance*3,.88,1.12));
            if(cursor>=latest.time && now-lastArrival>.05)Starved++;
            var a=latest;
            var b=latest;
            for(int i=1;i<count && a.time>cursor;i++){
                b=a;
                a=poses[(head+poses.Length-i)%poses.Length];
            }
            float offset=(float)Math.Max(0,cursor-a.time);
            float t=b.time>a.time?Mathf.Clamp01(offset/(float)(b.time-a.time)):0;
            // Swing has no directional payload. Pack the displayed host frame and sub-frame milliseconds.
            Stamp=Encode(a.sequence,offset);
            a.ball=Vector3.Lerp(a.ball,b.ball,t);
            a.spin=Quaternion.Slerp(a.spin,b.spin,t);
            a.bat=Quaternion.Slerp(a.bat,b.bat,t);
            a.door=Quaternion.Slerp(a.door,b.door,t);
            if(t>=.5f)a.lane=b.lane;
            return a;
        }

        internal static int Encode(uint sequence,float seconds) =>
            (int)((sequence & 0xffffffu)<<8) | Mathf.Clamp(Mathf.RoundToInt(seconds*1000),0,100);
    }

    // Only samples produced by this host for the current pitch can authorize late input.
    internal sealed class SwingHistory
    {
        internal const float MaxAge=.20f;
        struct Sample { public uint sequence,play; public double at; public float lead; }
        readonly Sample[] ring=new Sample[16];
        public void Store(uint sequence,uint play,double now,float lead)
        {
            ring[sequence%16]=new Sample{sequence=sequence,play=play,at=now,lead=lead};
        }
        public bool Read(int stamp,uint play,double now,double rtt,out float lead)
        {
            lead=0;
            uint sequence=(uint)stamp>>8;
            var s=ring[sequence%16];
            int ms=stamp & 255;
            double age=now-s.at-ms*.001;
            if(s.sequence==0 || (s.sequence&0xffffff)!=sequence || s.play!=play ||
                ms>100 || age<0 || age>Math.Min(MaxAge,Math.Max(.1,rtt+.09)) || !float.IsFinite(s.lead))return false;
            var next=ring[(sequence+1)%16];
            if(ms>0 && (next.sequence!=s.sequence+1 || next.play!=play || ms>(next.at-s.at)*1000+8))return false;
            lead=s.lead-ms*.001f;
            return true;
        }
    }
}

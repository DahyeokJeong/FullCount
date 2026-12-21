using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace FullCount
{
    internal sealed class TutorialFocus
    {
        readonly HitterUIController h;
        readonly PitcherUIController p;
        readonly SubstitutionMenu sub;
        readonly Dictionary<GameObject,CanvasGroup> gates = new();
        readonly Dictionary<GameObject,Outline> rings = new();
        public TutorialFocus(HitterUIController hit,PitcherUIController pitch,SubstitutionMenu menu)
        {
            h=hit; p=pitch; sub=menu;
            foreach(var b in new[]{h.Previous,h.Next,h.SwingKey,p.Previous,p.Next,p.ForkKey,p.Slider,p.Throw,
                menu.batters,menu.pitchers,menu.confirm}) Gate(b);
            foreach(var b in menu.bench) Gate(b);
            foreach(var b in menu.field) Gate(b);
            foreach(var b in menu.quick) Gate(b);
        }
        void Gate(Button button)
        {
            if (!button) return;
            var holder = button.gameObject;
            if (!holder.TryGetComponent(out CanvasGroup group)) group=holder.AddComponent<CanvasGroup>();
            gates[holder]=group;
        }
        void Gold(GameObject target)
        {
            if (!target) return;
            if (!rings.TryGetValue(target,out var rim))
            {
                var graphic = target.GetComponent<Graphic>() ?? target.GetComponentInChildren<Graphic>(true);
                if (!graphic) return;
                rim=graphic.gameObject.AddComponent<Outline>();
                rim.effectDistance=new Vector2(5,-5);
                rings[target]=rim;
            }
            rim.enabled=true;
            rim.effectColor=new Color(1,.72f,.04f,.8f+.2f*Mathf.Sin(Time.unscaledTime*7));
        }
        void Cue(Button b)
        {
            if (!b) return;
            if(gates.TryGetValue(b.gameObject,out var g)) g.blocksRaycasts=true;
            Gold(b.gameObject);
        }
        void Reset(bool open)
        {
            foreach(var gate in gates.Values) if(gate)gate.blocksRaycasts=open;
            foreach(var rim in rings.Values) if(rim)rim.enabled=false;
        }
        public void Lock()=>Reset(false);
        public void Clear()=>Reset(true);
        public void Apply(Lesson step,bool paused,bool canThrow,bool fork,bool slider,Button pause,GameObject gauge)
        {
            if(step==Lesson.Bat || step==Lesson.FinishBatter || step==Lesson.FreePitch){ Clear();return; }
            Lock();
            switch(step)
            {
                case Lesson.Predict: Cue(h.Previous);Cue(h.Next);Gold(h.PredictionArea.gameObject);break;
                case Lesson.Swing:
                    // The root image is a transparent hit target. The separate halo draws above the artwork.
                    gates[h.SwingKey.gameObject].blocksRaycasts = true;
                    break;
                case Lesson.Gauge: Gold(gauge);break;
                case Lesson.Aim: case Lesson.Fastball: Cue(p.Previous);Cue(p.Next);break;
                case Lesson.Fork: if(!fork)Cue(p.ForkKey);break;
                case Lesson.Slider: Cue(p.Slider); if(slider){ Cue(p.Previous); Cue(p.Next); }break;
                case Lesson.Replace:
                    if(!paused)Cue(pause);
                    else if(!sub.popup.activeSelf)Cue(sub.open);
                    else if(sub.SelectedReserve!=13)Cue(sub.bench[3]);
                    else Cue(sub.confirm);
                    break;
            }
            if(canThrow)Cue(p.Throw);
        }
    }
}

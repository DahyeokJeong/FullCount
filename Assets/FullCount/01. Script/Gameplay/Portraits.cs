using UnityEngine;
using UnityEngine.UI;

namespace FullCount
{
    public static class Portraits
    {
        public static bool Red
        {
            get=>PlayerPrefs.GetInt("FullCount.Red",0)!=0;
            set{PlayerPrefs.SetInt("FullCount.Red",value?1:0);PlayerPrefs.Save();}
        }
        internal static bool IsRed(bool home)
        {
            if(TutorialSession.Active)return Red;
            if(!NetworkGameSession.IsActive)return home==Red;
            var net=NetworkGameSession.Instance;
            return home!=net.HostPlaysAway ? net.HostRed : net.GuestRed;
        }
        static readonly Sprite[] cache=new Sprite[4];
        public static void Set(Image image,bool pitcher,bool red)
        {
            if(!image)return;
            int id=(pitcher?2:0)+(red?1:0);
            if(!cache[id])cache[id]=Resources.Load<Sprite>("FullCount/Players/"+(pitcher?"Pitcher":"Batter")+(red?"Red":"Navy"));
            image.sprite=cache[id];
            image.preserveAspect=true;
        }
    }
}

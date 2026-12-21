using System;
using UnityEngine;
using UnityEngine.UI;

namespace FullCount {

public sealed class DoublePlayRoulette : MonoBehaviour
{
	[SerializeField]
	private GameObject panel;

	[SerializeField]
	private RectTransform wheel;

	[SerializeField]
	[Min(0.1f)]
	private float spinSeconds = 5f;

	private Action<bool> complete;

	private float beganAt;

	private float startAngle;

	private float endAngle;

	private RectTransform pointer;

	private bool sacrificeFly;
    private byte mask, step, attackMask, finalMask;
    private float attackTime, defenseTime;
    private BonusDirector bonus;
    private RouletteWheelGraphic face;
    private byte changed;
    private float pulseStart;
    private const float StageSeconds = .4f;
    public GameObject centerLogo;
    public Text stageTitle, sectorCount;
    private readonly Vector2[] labelRest=new Vector2[SectorCount];
    private readonly Vector3[] labelScale=new Vector3[SectorCount];
    private bool previewing;
    private float duration;
    private void Awake()=>bonus=FindFirstObjectByType<BonusDirector>();
    private bool Success(int i)=>(mask & (1<<i))!=0;
    private static byte Change(byte original,int count,bool success,byte prefer=0)
    {
        int value=original;
        for(int pass=0;pass<2;pass++)for(int i=0;i<8 && count>0;i++){
            int bit=1<<i;
            if(((prefer&bit)!=0)!=(pass==0) || ((value&bit)!=0)==success)continue;
            value^=bit;
            count--;
        }
        return (byte)value;
    }
    private void SetMask(byte value,byte next)
    {
        if(changed!=0)Pulse(1f);
        changed=next==1 || next==2 ? (byte)(mask^value) : (byte)0;
        mask=value;
        for(int i=0;i<8;i++){
            if(!sectorLabels[i])continue;
            sectorLabels[i].sprite=sacrificeFly ? (Success(i)?sacrificeLabel:holdLabel) : doublePlayLabels[Success(i)?0:1];
            sectorLabels[i].rectTransform.localScale=labelScale[i];
        }
        if(!face)face=wheel.GetComponent<RouletteWheelGraphic>();
        face.SetSectors(sacrificeFly,value);
        if(changed!=0){
            pulseStart=Time.time;
            bonus?.PlaySound(next==1?2:3);
        }
        step=next;
        if(stageTitle && sectorCount && centerLogo){
            int favorable=0;
            for(int i=0;i<SectorCount;i++)if(Success(i)==sacrificeFly)favorable++;
            stageTitle.text=next==0?(sacrificeFly?"희생플라이":"병살 회피"):
                next==1?"+주루 보너스!":"+수비 보너스!";
            stageTitle.color=next==1?new Color32(0,117,77,255):
                next==2?new Color32(25,78,178,255):new Color32(13,30,54,255);
            sectorCount.text=(sacrificeFly?"희생플라이 ":"병살 회피 ")+favorable+" / 8";
            if(next==0)sectorCount.text=favorable+" / 8";
            stageTitle.rectTransform.localScale=Vector3.one;
            CenterInfo(next!=3);
        }
    }

    private void CenterInfo(bool show)
    {
        if(!stageTitle || !sectorCount || !centerLogo)return;
        centerLogo.SetActive(!show);
        stageTitle.gameObject.SetActive(show);
        sectorCount.gameObject.SetActive(show);
    }
    private void Pulse(float progress)
    {
        float pulse=progress>=1?0:Mathf.Sin(progress*Mathf.PI);
        for(int i=0;i<SectorCount;i++){
            if((changed & (1<<i))==0 || !sectorLabels[i])continue;
            var rect=sectorLabels[i].rectTransform;
            float direction=step==1?1f:-1f;
            rect.localScale=labelScale[i]*(1f+direction*.13f*pulse);
            rect.anchoredPosition=labelRest[i]+labelRest[i].normalized*(direction*6f*pulse);
        }
        if(stageTitle)stageTitle.rectTransform.localScale=Vector3.one*(1f+.12f*pulse);
        if(progress>=1)changed=0;
        face.Highlight(changed,pulse);
    }
    private void Plan(int runnerBase)
    {
        var data=bonus?.Packet;
        int origin=sacrificeFly ? (Managers.GameState.State.ThirdBase ? 3:2) : runnerBase;
        int run=data==null?0:LineupPlayer.Tier(origin>0 ? data[data.Length-9+(origin-1)*3+2] : data[2]);
        int defense=data==null?0:LineupPlayer.Tier(data[3]);
        PlanTiers(run,defense);
    }
    private void PlanTiers(int run,int defense)
    {
        attackMask=Change(mask,run==3?4:run,sacrificeFly);
        finalMask=Change(attackMask,defense==3?4:defense,!sacrificeFly,(byte)(mask^attackMask));
        attackTime=attackMask==mask?0:StageSeconds;
        defenseTime=finalMask==attackMask?0:StageSeconds;
    }

	private readonly Image[] sectorLabels = new Image[8];

	private readonly Sprite[] doublePlayLabels = new Sprite[8];

	private Sprite sacrificeLabel;

	private Sprite holdLabel;

	public const int SectorCount = 8;

	internal const float SectorAngle = 45f;

	internal const int PegCount = 16;

	internal const float PegAngle = 22.5f;

	public bool IsActive => complete != null;

	internal bool IsVisible
	{
		get
		{
			if (panel != null)
			{
				return panel.activeSelf;
			}
			return false;
		}
	}

	public int SelectedSector { get; private set; }

	public void CaptureNetwork(ref GameFrameMessage frame)
	{
		frame.wheelStep=step;frame.wheelMask=mask;
        frame.rouletteVisible = panel.activeSelf;
		frame.rouletteAngle = wheel.localEulerAngles.z;
		frame.sacrificeFlyRoulette = sacrificeFly;
	}

	public void ApplyNetwork(GameFrameMessage frame)
	{
		if (frame.rouletteVisible)
		{
			if (!panel.activeSelf || sacrificeFly!=frame.sacrificeFlyRoulette)SetMode(frame.sacrificeFlyRoulette);
            if(step!=frame.wheelStep || mask!=frame.wheelMask)SetMask(frame.wheelMask,frame.wheelStep);
		}
		panel.SetActive(frame.rouletteVisible);
        DisplayAngle(frame.rouletteAngle);
	}

	public static bool IsDoublePlaySector(int sector)
	{
		return sector % 2 == 0;
	}

	public static bool IsSacrificeFlySector(int sector)
	{
		return IsDoublePlaySector(sector);
	}

	public void Configure(GameObject view, RectTransform disc)
	{
		panel = view;
		wheel = disc;
	}

	public bool Show(Action<bool> onComplete, bool useSacrificeFly = false,int runnerBase=0)
	{
		if (IsActive || onComplete == null)
		{
			return false;
		}
		SetMode(useSacrificeFly);
        Plan(runnerBase);
		return BeginSpin(onComplete,false);
	}

	internal bool Preview(bool fly,int run,int defense,Action<bool> done)
	{
		if(IsActive || NetworkGameSession.IsActive || done==null)return false;
		SetMode(fly);
		PlanTiers(run,defense);
		return BeginSpin(done,true);
	}

	private bool BeginSpin(Action<bool> onComplete,bool demo)
	{
		previewing=demo;
		duration=demo?1.6f:spinSeconds;
		SelectedSector = demo ? 0 : UnityEngine.Random.Range(0, SectorCount);
		complete = onComplete;
		beganAt = Time.time;
		startAngle = demo ? 0 : wheel.localEulerAngles.z;
		DisplayAngle(startAngle);
		float num = Mathf.Repeat(90f - ((float)SelectedSector + 0.5f) * 45f, 360f);
		endAngle = startAngle + (demo?720f:1800f) + Mathf.Repeat(num - startAngle, 360f);
		panel.SetActive(value: true);
		return true;
	}

	private void Update()
	{
		if(changed!=0)Pulse((Time.time-pulseStart)/StageSeconds);
		if (IsActive)
		{
			float elapsed=Time.time-beganAt;
            elapsed-=previewing?.6f:.2f;
            if(elapsed<0)return;
            if(attackTime>0 && step==0)SetMask(attackMask,1);
            if(elapsed<attackTime)return;
            if(defenseTime>0 && step<2)SetMask(finalMask,2);
            float spinTime=elapsed-attackTime-defenseTime-(previewing?.6f:0);
            if(spinTime<0)return;
            if(step!=3){
                step=3;
                CenterInfo(false);
            }
            float num=Mathf.Clamp01(spinTime/duration);
			float f = 1f - num;
			float t = 1f - 0.5f * (Mathf.Pow(f, 3f) + Mathf.Pow(f, 7f));
			DisplayAngle(Mathf.Lerp(startAngle, endAngle, t));
			if (spinTime>=duration+(previewing?.45f:0))
			{
				Action<bool> action = complete;
				bool obj = Success(SelectedSector);
				complete = null;
				panel.SetActive(value: false);
				action(obj);
			}
		}
	}

	public void Cancel()
	{
		if(changed!=0)Pulse(1f);
		complete = null;
		if (panel != null)
		{
			panel.SetActive(value: false);
		}
	}

	private void SetMode(bool useSacrificeFly)
	{
		sacrificeFly=useSacrificeFly;
        if (sectorLabels[0]==null)
		{
			sacrificeLabel = Resources.Load<Sprite>("FullCount/PlayResults/SacrificeFly");
			holdLabel = Resources.Load<Sprite>("FullCount/PlayResults/RunnersHold");
			for (int i = 0; i < 8; i++)
			{
				sectorLabels[i] = wheel.Find($"Sector_{i + 1}")?.GetComponent<Image>();
				if (sectorLabels[i] != null)
				{
					doublePlayLabels[i] = sectorLabels[i].sprite;
                    labelRest[i]=sectorLabels[i].rectTransform.anchoredPosition;
                    labelScale[i]=sectorLabels[i].rectTransform.localScale*.86f;
				}
			}
		}
		SetMask(0x55,0);
	}

	private void DisplayAngle(float angle)
	{
		wheel.localEulerAngles = Vector3.forward * angle;
		if (pointer == null)
		{
			pointer = panel.transform.Find("Pointer") as RectTransform;
		}
		if (!(pointer == null))
		{
			float f = Mathf.Repeat(angle, 22.5f) - 11.25f;
			float num = Mathf.SmoothStep(0f, 1f, 1f - Mathf.Abs(f) / 6f);
			pointer.localEulerAngles = Vector3.forward * (num * 13f);
		}
	}

	private void OnDisable()
	{
		Cancel();
	}
}

}

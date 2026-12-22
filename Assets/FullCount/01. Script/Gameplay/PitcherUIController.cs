using UnityEngine;
using UnityEngine.UI;

namespace FullCount {

public sealed class PitcherUIController : MonoBehaviour
{
	[SerializeField]
	private PlayerController flow;

	[SerializeField]
	private Button pitch;
	internal Button Throw => pitch;
	internal Button Previous => left;
	internal Button Next => right;
	internal Button Slider => type;
	internal Button ForkKey => fork;

	[SerializeField]
	private Button left;

	[SerializeField]
	private Button right;

	[SerializeField]
	private Button fork;

	[SerializeField]
	private Button type;

	private CanvasGroup group;

	private PitchTrapdoor trap;

	private bool wasActive;

	private ToyButtonFeedback typeFeedback;

	private Text typeLabel;

	public void ConfigureType(Button button)
	{
		type = button;
	}

	public void Configure(PlayerController player, Button pitchButton, Button a, Button b, Button trapButton)
	{
		flow = player;
		pitch = pitchButton;
		left = a;
		right = b;
		fork = trapButton;

	}

	private void Awake()
	{
		group = GetComponent<CanvasGroup>();
		trap = flow.GetComponent<PitchTrapdoor>();
		if (type != null)
		{
			typeFeedback = type.GetComponent<ToyButtonFeedback>();
			typeLabel = type.GetComponentInChildren<Text>(includeInactive: true);
		}
	}

	private PressAction pressInput;

	private void OnEnable()
	{
		pressInput = PressAction.Bind(fork, Fork);
		if (type != null)
		{
			type.onClick.AddListener(Type);
		}
	}

	private void OnDisable()
	{
		if (pressInput) pressInput.Unbind();
		if (type != null)
		{
			type.onClick.RemoveListener(Type);
		}
	}

	private TapGuard typeGuard, forkGuard;

	private void Type()
	{
		if (!PauseMenuUI.IsPaused && typeGuard.Accept())
		{
			flow.Aim.ToggleType();
		}
	}

	private void Fork()
	{
		if (!PauseMenuUI.IsPaused && forkGuard.Accept())
		{
			MatchAudio.ForkPress();
			trap.ToggleManual();
		}
	}

	[Header("Pitcher stamina")]
    public Text staminaWarning;
    public AudioClip fatigueSound, criticalSound;
    public Color fatigueColor=new Color32(255,200,34,255), criticalColor=new Color32(255,65,52,255);
    private FieldCameraDirector director;
    private StaminaTriangle icon;
    private PitchStamina stamina;
    private AudioSource alert;
    private int announced;
    private float elapsed, duration;
    private Vector3 originalScale;

    private void Start()
    {
        if(!staminaWarning)return;
        originalScale=staminaWarning.transform.localScale;
        icon=staminaWarning.GetComponentInChildren<StaminaTriangle>(true);
        stamina=flow.Stamina;
        staminaWarning.gameObject.SetActive(false);
        director=FindFirstObjectByType<FieldCameraDirector>();
        alert=gameObject.AddComponent<AudioSource>();
        alert.playOnAwake=false;
    }

    private void UpdateWarning(bool pitcher)
    {
        if(!staminaWarning || !stamina)return;
        int level=PitchStamina.WarningLevel(stamina.Remaining);
        if(level==0){
            announced=0;
            duration=0;
        }
        if(level<=announced && elapsed>=duration && !staminaWarning.gameObject.activeSelf)return;
        bool allowed=pitcher && director && director.ShowsPlate && !flow.ReturningToPlay &&
            !flow.EffectsPreview && !Managers.GameState.IsFinished;
        if(!allowed || level==0){
            if(!PauseMenuUI.IsPaused)duration=0;
            if(staminaWarning.gameObject.activeSelf)staminaWarning.gameObject.SetActive(false);
            return;
        }
        if(level>announced && flow.IsReady){
            announced=level;
            elapsed=0;
            bool critical=level==2;
            duration=critical?2f:1.5f;
            var game=flow.GetComponent<GameController>();
            bool canReplace=!NetworkGameSession.IsActive && GameModeSelection.IsSingleMatch &&
                (game.Available(12) || game.Available(13));
            staminaWarning.text=!critical?"투수의 체력이 부족합니다!":
                canReplace?"선수 교체가 필요합니다!":"투수의 체력이 한계에 도달했습니다!";
            staminaWarning.color=critical?criticalColor:fatigueColor;
            if(icon){
                icon.color=staminaWarning.color;
                icon.rectTransform.anchoredPosition=new Vector2(-staminaWarning.preferredWidth*.5f-40,0);
            }
            var clip=critical?criticalSound:fatigueSound;
            if(clip)alert.PlayOneShot(clip,.5f * GameSettingsPanel.EffectsVolume);
        }
        if(elapsed>=duration){
            if(staminaWarning.gameObject.activeSelf)staminaWarning.gameObject.SetActive(false);
            return;
        }
        staminaWarning.gameObject.SetActive(true);
        float scale=elapsed<.13f?Mathf.Lerp(.7f,1.15f,elapsed/.13f):
            Mathf.SmoothStep(1.15f,1f,(elapsed-.13f)/.16f);
        staminaWarning.transform.localScale=originalScale*scale;
        float opacity=Mathf.Clamp01((duration-elapsed)/.2f);
        staminaWarning.canvasRenderer.SetAlpha(opacity);
        if(icon)icon.canvasRenderer.SetAlpha(opacity);
        elapsed+=Time.deltaTime;
    }

    private void LateUpdate()
	{
		bool flag = (NetworkGameSession.IsActive ? (!NetworkGameSession.LocalIsBatter) : (GameModeSelection.ComputerIsBatting || GameModeSelection.Current == GameMode.LocalMultiplayer || GameModeSelection.Current == GameMode.PitchingTest));
		flag &= !flow.RollingSlots;
		bool flag2 = flag && !PauseMenuUI.IsPaused && (!NetworkGameSession.IsActive || NetworkGameSession.Instance.MatchReady);
		UpdateWarning(flag2);
        if (wasActive && !flag2)
		{
			flow.Aim.ReleaseAxis();
		}
		wasActive = flag2;
		group.alpha = (flag ? 1 : 0);
		CanvasGroup canvasGroup = group;
		bool interactable = (group.blocksRaycasts = flag2);
		canvasGroup.interactable = interactable;
		pitch.interactable = flag2 && flow.CanPitch;
		Button button = left;
		interactable = (right.interactable = flag2 && flow.CanChoosePitchCurve);
		button.interactable = interactable;
		fork.interactable = flag2 && trap.CanOperate;
		if (type != null)
		{
			type.interactable = flag2 && flow.CanChoosePitchCurve;
		}
		if (typeFeedback != null)
		{
			typeFeedback.SetSelected(flow.Aim.Slider);
		}
		if (typeLabel != null)
		{
			typeLabel.text = (flow.Aim.Slider ? "슬라이더 ON" : "슬라이더");
		}

	}
}

}



using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

namespace FullCount {

public sealed class PitchResultHud : MonoBehaviour
{
	[SerializeField]
	private RectTransform marker;

	

	[SerializeField]
	private Text speed;

	private Image markerImage;
    private FieldCameraDirector director;
    private bool placed;
    private int lastSpeed=-1;
    internal void Refresh(PlayerController flow, bool visible)
    {
        if(visible && !director)director=FindFirstObjectByType<FieldCameraDirector>();
        visible=visible && director && director.ShowsPlate;
        if(visible)Show(flow);
        SetVisible(visible);
    }
    private void Place(PlayerController flow,float x,bool fork)
    {
        Vector2 point=new Vector2(x*74f,fork?-54:0);
        if(!director)director=FindFirstObjectByType<FieldCameraDirector>();
        if(director && director.Output && flow.TryGetStrikeZone(out var center,out float half)){
            var screen=director.Output.WorldToScreenPoint(center+Vector3.right*(x*half));
            var parent=(RectTransform)marker.parent;
            var canvas=parent.GetComponentInParent<Canvas>(true).rootCanvas;
            var camera=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
            if(screen.z>0 && RectTransformUtility.ScreenPointToLocalPointInRectangle(parent,screen,camera,out var local)){
                point.x=Mathf.Clamp(local.x,-780,780);
                point.y=Mathf.Clamp(local.y-(fork?40:0),-290,490);
            }
        }
        marker.anchoredPosition=point;
        speed.rectTransform.anchoredPosition=point+Vector2.right*(point.x>400?-49:49);
        placed=true;
    }

	

	public static bool IsPitchCall(PlayResult? result)
	{
		if (result.HasValue)
		{
			PlayResult valueOrDefault = result.GetValueOrDefault();
			if ((uint)(valueOrDefault - 3) <= 3u)
			{
				return true;
			}
		}
		return false;
	}

	public void Show(PlayerController flow)
    {
        if(!markerImage)markerImage=marker.GetComponent<Image>();
        bool fork=flow.PitchReviewIsFork;
        bool strike=!fork && flow.PitchReviewIsStrike;
        float x=Mathf.Clamp(flow.PitchReviewX,-1.65f,1.65f);
        if(!placed)Place(flow,x,fork);
        markerImage.color=strike ? new Color32(26,137,255,255) : new Color32(255,52,70,255);
        int value=Mathf.RoundToInt(flow.PitchReviewSpeed);
        if(lastSpeed!=value){speed.text=value.ToString(CultureInfo.InvariantCulture);lastSpeed=value;}
        marker.gameObject.SetActive(true);
    }

    public void SetVisible(bool visible)
	{
		if(!visible)placed=false;
        if(gameObject.activeSelf!=visible)gameObject.SetActive(visible);
	}
}

}

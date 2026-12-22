using UnityEngine;

namespace FullCount {

[RequireComponent(typeof(PlayerController))]
public sealed class TeamUniforms : MonoBehaviour
{
	[SerializeField]
	private Transform fielders;

	[SerializeField]
	private Transform pitcher;

	[SerializeField]
	private Material homeFielder;

	[SerializeField]
	private Material awayFielder;

	[SerializeField]
	private Material homePitcher;

	[SerializeField]
	private Material awayPitcher;

	[SerializeField]
	private Material homeRunner;

	[SerializeField]
	private Material awayRunner;

	private PlayerController flow;

	private Renderer[] fielderRenderers;

	private Renderer[] pitcherRenderers;

	private bool battingHome;

	private void Awake()
	{
		flow = GetComponent<PlayerController>();
		fielderRenderers = fielders.GetComponentsInChildren<Renderer>(includeInactive: true);
		pitcherRenderers = pitcher.GetComponentsInChildren<Renderer>(includeInactive: true);
	}

	private void OnEnable()
	{
		flow.PlayReset += RefreshTeams;
		RefreshTeams();
	}

	private void OnDisable()
	{
		flow.PlayReset -= RefreshTeams;
	}

	private void RefreshTeams()
	{
		battingHome = !Managers.GameState.State.IsTop;
		Apply(fielderRenderers, homeFielder, awayFielder, !battingHome);
		Apply(pitcherRenderers, homePitcher, awayPitcher, !battingHome);
	}

	internal void ApplyRunner(GameObject model, bool? home = null)
	{
		Apply(model.GetComponentsInChildren<Renderer>(includeInactive: true), homeRunner, awayRunner, home ?? battingHome);
	}

	internal void DressDefense(Renderer[] models,bool isPitcher,bool home)
	{
		Apply(models,isPitcher?homePitcher:homeFielder,isPitcher?awayPitcher:awayFielder,home);
	}

	private static void Apply(Renderer[] renderers, Material home, Material away, bool useHome)
	{
        ApplyColors(renderers,home,away,useHome,Portraits.Team(useHome),Portraits.Team(false));
    }

    private static void ApplyColors(Renderer[] renderers, Material home, Material away, bool useHome,
        byte uniform, byte awayColor)
    {
        bool red = uniform == 1;
        bool white=useHome && uniform == awayColor;
        Material material=red?away:home;
        Material material2=red?home:away;
        var block=new MaterialPropertyBlock();
		foreach (Renderer renderer in renderers)
		{
			renderer.GetPropertyBlock(block);
            Portraits.Tint(block, uniform);
            block.SetFloat("_WhiteShirt",white?1f:0);
            renderer.SetPropertyBlock(block);
            Material[] sharedMaterials = renderer.sharedMaterials;
			bool flag = false;
			for (int j = 0; j < sharedMaterials.Length; j++)
			{
				if (!(sharedMaterials[j] != material2))
				{
					sharedMaterials[j] = material;
					flag = true;
				}
			}
			if (flag)
			{
				renderer.sharedMaterials = sharedMaterials;
			}
		}
	}
}

}

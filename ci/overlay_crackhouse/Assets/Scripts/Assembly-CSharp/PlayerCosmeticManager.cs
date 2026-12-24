using UnityEngine;
using UnityEngine.UI;

// Optimized replacement: no per-frame FindObjectOfType<PlayerStats>() and no
// per-frame material allocation/leak. One material instance is created and
// reused; colors are updated only when the saved RGB values change.
public class PlayerCosmeticManager : MonoBehaviour
{
	public MeshRenderer[] shirt;

	public Shader defaultS;

	public Image healthbarcolor;

	private PlayerStats stats;
	private Material sharedMat;
	private Shader matShader;
	private float lastR = -999f;
	private float lastG = -999f;
	private float lastB = -999f;
	private bool applied;

	public void Start()
	{
		stats = CrackHouseFastFind.PlayerStats();
		if (stats != null) stats.TryLoad();
	}

	public void Update()
	{
		if (stats == null)
		{
			stats = CrackHouseFastFind.PlayerStats();
			if (stats != null) stats.TryLoad();
		}
		if (stats == null || stats.data == null) return;
		float r = stats.data.playercolor_r;
		float g = stats.data.playercolor_g;
		float b = stats.data.playercolor_b;
		if (applied && r == lastR && g == lastG && b == lastB) return;
		lastR = r;
		lastG = g;
		lastB = b;
		applied = true;

		Color col = new Color(r / 255f, g / 255f, b / 255f);
		if (healthbarcolor != null)
		{
			healthbarcolor.color = new Color(col.r, col.g, col.b, 0.5f);
		}
		if (defaultS != null)
		{
			if (sharedMat == null || matShader != defaultS)
			{
				if (sharedMat != null) Destroy(sharedMat);
				sharedMat = new Material(defaultS);
				matShader = defaultS;
			}
			sharedMat.color = col;
			if (shirt != null)
			{
				for (int i = 0; i < shirt.Length; i++)
				{
					if (shirt[i] != null) shirt[i].sharedMaterial = sharedMat;
				}
			}
		}
	}

	private void OnDestroy()
	{
		if (sharedMat != null)
		{
			Destroy(sharedMat);
			sharedMat = null;
		}
	}
}

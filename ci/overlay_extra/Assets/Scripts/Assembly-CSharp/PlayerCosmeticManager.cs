using UnityEngine;
using UnityEngine.UI;

// Optimized replacement for Extra's PlayerCosmeticManager: keeps all Extra
// serialized fields, caches PlayerStats, reuses shared materials instead of
// leaking a new Material on every UpdatePlayerColor call, and only updates
// when a color/cosmetic actually changes. Extra stores settings as ints
// (0-255) and PlayerColorsUtil tables as PlayerRGBValue[].
public class PlayerCosmeticManager : MonoBehaviour
{
	public MeshRenderer[] shirt;

	public MeshRenderer[] pants;

	public MeshRenderer[] eyes;

	public Shader defaultS;

	public Image healthbarcolor;

	public bool fullHBColor;

	public GameObject hair;

	private PlayerStats save;
	private Material shirtMat;
	private Material pantsMat;
	private Material eyeMat;
	private Material hairMat;
	private Shader matShader;
	private float lastR = -999f;
	private float lastG = -999f;
	private float lastB = -999f;
	private float lastPR = -999f;
	private float lastPG = -999f;
	private float lastPB = -999f;
	private int lastEye = -999;
	private int lastHair = -999;
	private bool lastBald;
	private bool lastHBFull;
	private bool applied;

	private void Start()
	{
		save = CrackHouseFastFind.CachedPlayerStats();
		if (save != null)
		{
			save.TryLoad();
		}
		if (defaultS != null)
		{
			UpdatePlayerColor();
		}
	}

	private void Update()
	{
		if (save == null)
		{
			save = CrackHouseFastFind.CachedPlayerStats();
			if (save != null) save.TryLoad();
		}
		if (save == null || save.data == null) return;
		if (save.data.playerPants == null)
		{
			save.data.playerPants = new PlayerRGBValue(124f, 217f, 150f);
		}
		float r = save.data.playercolor_r;
		float g = save.data.playercolor_g;
		float b = save.data.playercolor_b;
		float pr = save.data.playerPants.r;
		float pg = save.data.playerPants.g;
		float pb = save.data.playerPants.b;
		int eye = save.data.playerEye;
		int hairIdx = save.data.playerHair;
		bool bald = save.data.bald;
		if (applied && r == lastR && g == lastG && b == lastB &&
			pr == lastPR && pg == lastPG && pb == lastPB &&
			eye == lastEye && hairIdx == lastHair && bald == lastBald &&
			lastHBFull == fullHBColor)
		{
			return;
		}
		UpdateColors(r, g, b, pr, pg, pb, eye, hairIdx, bald);
	}

	public void UpdatePlayerColor()
	{
		if (save == null)
		{
			save = CrackHouseFastFind.CachedPlayerStats();
			if (save != null) save.TryLoad();
		}
		if (save == null || save.data == null) return;
		if (save.data.playerPants == null)
		{
			save.data.playerPants = new PlayerRGBValue(124f, 217f, 150f);
		}
		UpdateColors(save.data.playercolor_r, save.data.playercolor_g, save.data.playercolor_b,
			save.data.playerPants.r, save.data.playerPants.g, save.data.playerPants.b,
			save.data.playerEye, save.data.playerHair, save.data.bald);
	}

	private void UpdateColors(float r, float g, float b, float pr, float pg, float pb, int eye, int hairIdx, bool bald)
	{
		lastR = r; lastG = g; lastB = b;
		lastPR = pr; lastPG = pg; lastPB = pb;
		lastEye = eye; lastHair = hairIdx; lastBald = bald;
		lastHBFull = fullHBColor;
		applied = true;

		float a = fullHBColor ? 1f : 0.5f;
		if (healthbarcolor != null)
		{
			healthbarcolor.color = new Color(r / 255f, g / 255f, b / 255f, a);
		}
		if (hair != null)
		{
			bool hActive = !bald;
			if (hair.activeSelf != hActive) hair.SetActive(hActive);
		}
		ApplyMaterial(ref shirtMat, new Color(r / 255f, g / 255f, b / 255f), shirt);
		ApplyMaterial(ref pantsMat, new Color(pr / 255f, pg / 255f, pb / 255f), pants);
		PlayerRGBValue eyeCol = null;
		if (PlayerColorsUtil.eyeColors != null && eye >= 0 && eye < PlayerColorsUtil.eyeColors.Length)
		{
			eyeCol = PlayerColorsUtil.eyeColors[eye];
		}
		Color ec = eyeCol != null ? new Color(eyeCol.r / 255f, eyeCol.g / 255f, eyeCol.b / 255f) : Color.white;
		ApplyMaterial(ref eyeMat, ec, eyes);
		if (hair != null)
		{
			PlayerRGBValue hc = null;
			if (PlayerColorsUtil.hairColors != null && hairIdx >= 0 && hairIdx < PlayerColorsUtil.hairColors.Length)
			{
				hc = PlayerColorsUtil.hairColors[hairIdx];
			}
			Color hcol = hc != null ? new Color(hc.r / 255f, hc.g / 255f, hc.b / 255f) : new Color(124f / 255f, 217f / 255f, 150f / 255f);
			MeshRenderer hr = hair.GetComponent<MeshRenderer>();
			if (hr != null)
			{
				ApplySingle(ref hairMat, hcol, hr);
			}
		}
	}

	private void ApplyMaterial(ref Material mat, Color col, MeshRenderer[] targets)
	{
		if (defaultS == null || targets == null) return;
		if (mat == null || matShader != defaultS)
		{
			if (mat != null) Destroy(mat);
			mat = new Material(defaultS);
			matShader = defaultS;
		}
		mat.color = col;
		for (int i = 0; i < targets.Length; i++)
		{
			if (targets[i] != null) targets[i].sharedMaterial = mat;
		}
	}

	private void ApplySingle(ref Material mat, Color col, MeshRenderer target)
	{
		if (defaultS == null || target == null) return;
		if (mat == null || matShader != defaultS)
		{
			if (mat != null) Destroy(mat);
			mat = new Material(defaultS);
			matShader = defaultS;
		}
		mat.color = col;
		target.sharedMaterial = mat;
	}

	public void UpdateSpecific(float[] rgb, MeshRenderer[] targRender)
	{
		if (rgb == null || rgb.Length < 3 || defaultS == null || targRender == null) return;
		Material mat = new Material(defaultS);
		mat.color = new Color(rgb[0] / 255f, rgb[1] / 255f, rgb[2] / 255f);
		for (int i = 0; i < targRender.Length; i++)
		{
			if (targRender[i] != null)
			{
				targRender[i].sharedMaterial = mat;
			}
		}
	}

	private void OnDestroy()
	{
		if (shirtMat != null) Destroy(shirtMat);
		if (pantsMat != null) Destroy(pantsMat);
		if (eyeMat != null) Destroy(eyeMat);
		if (hairMat != null) Destroy(hairMat);
	}
}

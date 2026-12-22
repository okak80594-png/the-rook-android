using UnityEngine;

public class FunSettingsGameOver : MonoBehaviour
{
	private FunSettingsGetter ffs;

	private void Awake()
	{
		ffs = FindObjectOfType<FunSettingsGetter>();
	}

	public void EnableFunSettings()
	{
		if (ffs != null && ffs.funSettings != null)
		{
			ffs.funSettings.SetActive(true);
		}
	}

	public void DisableFunSettings()
	{
		if (ffs != null && ffs.funSettings != null)
		{
			ffs.funSettings.SetActive(false);
		}
	}

	public void EnableCheats()
	{
		if (ffs != null && ffs.cheats != null)
		{
			ffs.cheats.SetActive(true);
		}
	}

	public void DisableCheats()
	{
		if (ffs != null && ffs.cheats != null)
		{
			ffs.cheats.SetActive(false);
		}
	}

	public void EnableNPCs()
	{
		if (ffs != null && ffs.npcs != null)
		{
			ffs.npcs.SetActive(true);
		}
	}

	public void DisableNPCs()
	{
		if (ffs != null && ffs.npcs != null)
		{
			ffs.npcs.SetActive(false);
		}
	}
}

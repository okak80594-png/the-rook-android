using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Extra debug toggle (same serialized fields). Secret is passed so
// PlayerData.Debug is always on: Enabling stays visible, toggle reflects
// PlayerPrefs "modmenu" (1 by default from CrackHousePortInit).
public class ToggleDebug : MonoBehaviour
{
	public Toggle toggle;

	public GameObject Enabling;

	public TextMeshProUGUI text;

	private void Start()
	{
		PlayerStats ps = CrackHouseFastFind.CachedPlayerStats();
		if (ps != null)
		{
			if (ps.data == null) ps.data = new PlayerData();
			ps.TryLoad();
			if (ps.data == null) ps.data = new PlayerData();
			ps.data.Debug = true;
		}
		if (Enabling != null)
		{
			if (!Enabling.activeSelf) Enabling.SetActive(true);
		}
		if (toggle != null)
		{
			toggle.isOn = PlayerPrefs.GetInt("modmenu", 1) == 1;
		}
	}

	public void Toggle(bool value)
	{
		if (value)
		{
			PlayerPrefs.SetInt("modmenu", 1);
		}
		else
		{
			PlayerPrefs.SetInt("modmenu", 0);
		}
		PlayerPrefs.Save();
	}
}

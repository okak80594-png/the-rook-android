using UnityEngine;

public class GiveDebug : MonoBehaviour
{
	private void Start()
	{
		PlayerStats ps = CrackHouseFastFind.PlayerStats();
		if (ps != null)
		{
			if (ps.data == null) ps.data = new PlayerData();
			ps.data.Debug = true;
			PlayerPrefs.SetInt("modmenu", 1);
		}
	}
}

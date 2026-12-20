using UnityEngine;

public class primePosterPLEASEFUCKINGWORK : MonoBehaviour
{
	public GameControllerScript gc;

	public Material poser;

	public MeshRenderer wal;

	private void Start()
	{
		if (PlayerPrefs.GetString("CurrentMode", "") == "Prime" && wal != null)
		{
			wal.material = poser;
		}
	}
}

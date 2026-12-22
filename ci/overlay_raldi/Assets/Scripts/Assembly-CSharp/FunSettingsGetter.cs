using UnityEngine;

public class FunSettingsGetter : MonoBehaviour
{
	public GameObject funSettings;

	public GameObject cheats;

	public GameObject eror;

	public GameObject npcs;

	private void Awake()
	{
		DontDestroyOnLoad(base.gameObject);
		if (funSettings != null) DontDestroyOnLoad(funSettings);
		if (cheats != null) DontDestroyOnLoad(cheats);
		if (npcs != null) DontDestroyOnLoad(npcs);
		if (eror != null) DontDestroyOnLoad(eror);
		if (funSettings != null) funSettings.SetActive(false);
		if (cheats != null) cheats.SetActive(false);
		if (npcs != null) npcs.SetActive(false);
	}
}

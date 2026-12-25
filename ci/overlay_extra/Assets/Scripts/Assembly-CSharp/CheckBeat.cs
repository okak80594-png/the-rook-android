using UnityEngine;

// Android port: Secret is passed, never reset the debug/modmenu flags.
public class CheckBeat : MonoBehaviour
{
	private void Start()
	{
		PlayerPrefs.SetInt("modmenu", 1);
	}
}

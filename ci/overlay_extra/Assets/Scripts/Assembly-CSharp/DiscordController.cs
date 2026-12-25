using UnityEngine;

// Android port: no Discord Game SDK native library on the phone. Keep the
// component and UpdateStatus signature (called from several scenes) as a
// managed no-op; keeps current alive across scenes.
public class DiscordController : MonoBehaviour
{
	public static DiscordController current;

	public long applicationID;

	private void Awake()
	{
		if (current == null)
		{
			current = this;
			Object.DontDestroyOnLoad(base.gameObject);
		}
		else if (current != this)
		{
			Object.Destroy(base.gameObject);
		}
	}

	public void UpdateStatus(string details = "", string state = "", string largeImage = "", string largeText = "")
	{
	}

	public void ClearStatus()
	{
	}
}

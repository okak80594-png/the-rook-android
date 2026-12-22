using UnityEngine;

public class SubtitleSpawner : MonoBehaviour
{
	public string text;

	public Color color = Color.white;

	private AudioSource audDevice;

	private SubtitleManager sm;

	private void Start()
	{
		audDevice = GetComponent<AudioSource>();
		sm = FindObjectOfType<SubtitleManager>();
	}

	private void OnEnable()
	{
		if (audDevice == null)
		{
			audDevice = GetComponent<AudioSource>();
		}
		if (sm == null)
		{
			sm = FindObjectOfType<SubtitleManager>();
		}
		if (sm != null)
		{
			float duration = (audDevice != null && audDevice.clip != null) ? audDevice.clip.length : 2f;
			sm.Add3DSubtitle(text, duration, color, base.transform, audDevice);
		}
	}

	private void OnDisable()
	{
		if (sm != null)
		{
			sm.RemoveSubtitle(text);
		}
	}
}

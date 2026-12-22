using UnityEngine;

public class ExitButtonScript : MonoBehaviour
{
	public bool quitQueued;

	private AudioSource audioDevice;

	private SubtitleManager sm;

	private void Start()
	{
		audioDevice = GetComponent<AudioSource>();
		sm = FindObjectOfType<SubtitleManager>();
	}

	public void ExitGame()
	{
		if (quitQueued)
		{
			return;
		}
		if (audioDevice != null)
		{
			audioDevice.Play();
			if (audioDevice.clip != null && sm != null)
			{
				sm.Add2DSubtitle("Thanks for playing, come back soon!", audioDevice.clip.length, Color.green);
			}
		}
		quitQueued = true;
	}

	private void Update()
	{
		if (quitQueued && (audioDevice == null || !audioDevice.isPlaying))
		{
			Application.Quit();
		}
	}

	private void OnDisable()
	{
		if (quitQueued)
		{
			quitQueued = false;
		}
	}
}

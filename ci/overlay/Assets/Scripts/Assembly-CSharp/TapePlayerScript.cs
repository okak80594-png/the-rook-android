using UnityEngine;

public class TapePlayerScript : MonoBehaviour
{
	public Sprite closedSprite;

	public SpriteRenderer sprite;

	public BaldiScript baldi;

	private AudioSource audioDevice;

	private void Start()
	{
		audioDevice = GetComponent<AudioSource>();
	}

	private void Update()
	{
		if (audioDevice != null)
		{
			if (audioDevice.isPlaying && Time.timeScale == 0f)
			{
				audioDevice.Pause();
			}
			else
			{
				bool shouldPause = baldi != null && baldi.isActiveAndEnabled && baldi.antiHearingTime > 0f && Time.timeScale == 0f;
				if (shouldPause)
				{
					audioDevice.UnPause();
				}
				else if (audioDevice.isPlaying && Time.timeScale != 0f)
				{
					audioDevice.UnPause();
				}
			}
		}
	}

	public void Play()
	{
		if (sprite != null)
		{
			sprite.sprite = closedSprite;
		}
		if (audioDevice != null)
		{
			audioDevice.Play();
		}
		if (baldi != null && baldi.isActiveAndEnabled)
		{
			baldi.ActivateAntiHearing(30f);
		}
	}
}

using UnityEngine;

public class AudioQueueScript : MonoBehaviour
{
	private AudioSource audioDevice;
	private int audioInQueue;
	private AudioClip[] audioQueue;

	public AudioQueueScript()
	{
		audioQueue = new AudioClip[100];
	}

	private void Start()
	{
		audioDevice = GetComponent<AudioSource>();
	}

	private void Update()
	{
		if (audioDevice != null && !audioDevice.isPlaying && audioInQueue > 0)
		{
			PlayQueue();
		}
	}

	public void QueueAudio(AudioClip sound)
	{
		if (audioQueue != null && audioInQueue < audioQueue.Length)
		{
			audioQueue[audioInQueue] = sound;
			audioInQueue++;
		}
	}

	private void PlayQueue()
	{
		if (audioDevice == null || audioQueue == null || audioQueue.Length == 0) return;
		audioDevice.PlayOneShot(audioQueue[0]);
		if (audioInQueue > 1)
		{
			for (int i = 1; i < audioInQueue; i++)
			{
				audioQueue[i - 1] = audioQueue[i];
			}
		}
		audioInQueue--;
	}

	private void UnqueueAudio()
	{
		if (audioInQueue > 1)
		{
			for (int i = 1; i < audioInQueue; i++)
			{
				audioQueue[i - 1] = audioQueue[i];
			}
		}
		audioInQueue--;
		if (audioInQueue < 0) audioInQueue = 0;
	}

	public void ClearAudioQueue()
	{
		audioInQueue = 0;
	}
}

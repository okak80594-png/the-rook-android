using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Video;

public class VideoScript : MonoBehaviour
{
	private VideoPlayer videoPlayer;

	private bool videoFinished;
	private bool leaving;
	private bool sawPlaying;
	private float startedAt;
	private float fallbackAt = -1f;

	[Tooltip("List of keys that can skip the video")]
	public List<KeyCode> skipKeys = new List<KeyCode>
	{
		KeyCode.Return,
		KeyCode.KeypadEnter
	};

	private void Start()
	{
		startedAt = Time.unscaledTime;
		videoPlayer = GetComponent<VideoPlayer>();
		if (videoPlayer != null)
		{
			videoPlayer.loopPointReached += OnVideoFinished;
			bool hasClip = videoPlayer.clip != null || !string.IsNullOrEmpty(videoPlayer.url);
			if (hasClip)
			{
				videoPlayer.Play();
			}
			else
			{
				Debug.LogWarning("VideoScript: no video clip assigned, skipping black screen.");
				fallbackAt = Time.unscaledTime + 1.2f;
			}
		}
		else
		{
			Debug.LogWarning("No VideoPlayer component found! Falling back to timer.");
			fallbackAt = Time.unscaledTime + 1.2f;
		}
	}

	private void Update()
	{
		foreach (KeyCode skipKey in skipKeys)
		{
			if (NewmodMobileInput.GetKeyDown(skipKey))
			{
				SkipVideo();
				return;
			}
		}
		if (videoFinished || leaving)
		{
			return;
		}
		float elapsed = Time.unscaledTime - startedAt;
		if (fallbackAt > 0f && Time.unscaledTime >= fallbackAt)
		{
			LoadMainMenu();
			return;
		}
		if (videoPlayer != null)
		{
			if (videoPlayer.isPlaying)
			{
				sawPlaying = true;
			}
			if (!sawPlaying && elapsed > 5f)
			{
				Debug.LogWarning("VideoScript: video did not start, returning to menu.");
				LoadMainMenu();
			}
			else if (elapsed > 60f)
			{
				LoadMainMenu();
			}
		}
	}

	private void OnVideoFinished(VideoPlayer vp)
	{
		videoFinished = true;
		LoadMainMenu();
	}

	private void SkipVideo()
	{
		if (videoFinished || leaving)
		{
			return;
		}
		if (videoPlayer != null)
		{
			videoPlayer.Stop();
		}
		LoadMainMenu();
	}

	private void LoadMainMenu()
	{
		if (leaving)
		{
			return;
		}
		leaving = true;
		SceneManager.LoadScene("MainMenu");
	}

	private void OnDestroy()
	{
		if (videoPlayer != null)
		{
			videoPlayer.loopPointReached -= OnVideoFinished;
		}
	}
}

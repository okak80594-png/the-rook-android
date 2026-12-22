using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Video;

public class GameOverYeah : MonoBehaviour
{
	public VideoPlayer videoPlayer;

	private void Start()
	{
		if (videoPlayer != null)
		{
			videoPlayer.loopPointReached += OnVideoEnd;
		}
	}

	private void OnVideoEnd(VideoPlayer vp)
	{
		SceneManager.LoadScene("MainMenu");
	}
}

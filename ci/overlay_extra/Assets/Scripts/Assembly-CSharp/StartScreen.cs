using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

// Fast Android replacement for Extra's StartScreen (same serialized fields).
// Keeps BootSound/Neil flow but shortens waits, skips the random 15s secret
// video detour, null-safely loads PlayerStats and forces the debug unlock.
public class StartScreen : MonoBehaviour
{
	public GameObject startup;

	public GameObject startupSecret;

	public VideoPlayer secretVideo;

	private bool isSecret;

	private bool isNeil;

	[SerializeField]
	private AudioClip staticNoise;

	[SerializeField]
	private GameObject neilScreen;

	[SerializeField]
	private AudioClip prebootSound;

	[SerializeField]
	private AudioClip jeopardyTheme;

	[SerializeField]
	private Sprite impatientNeil;

	[SerializeField]
	private Image neil;

	private string LoadScene = "Warning";

	private IEnumerator BootSound()
	{
		AudioSource src = GetComponent<AudioSource>();
		if (src != null && prebootSound != null)
		{
			src.PlayOneShot(prebootSound);
		}
		yield return new WaitForSeconds(0.25f);
		if (src != null)
		{
			src.Stop();
		}
	}

	private void Start()
	{
		StartCoroutine(BootSound());
		PlayerStats ps = PlayerStats.current;
		if (ps == null)
		{
			ps = FindObjectOfType<PlayerStats>();
		}
		if (ps != null)
		{
			if (ps.data == null)
			{
				ps.data = new PlayerData();
			}
			ps.TryLoad();
			if (ps.data == null)
			{
				ps.data = new PlayerData();
			}
			ps.data.Debug = true;
			PlayerPrefs.SetInt("modmenu", 1);
			PlayerPrefs.Save();
		}
		Time.timeScale = 1f;
		isNeil = ps != null && ps.data != null && ps.data.interactedWithNeil && PlayerPrefs.GetInt("DiedToNeil") == 1;
		isSecret = false;
		if (startupSecret != null)
		{
			if (startupSecret.activeSelf) startupSecret.SetActive(false);
		}
		if (startup != null && !startup.activeSelf)
		{
			startup.SetActive(true);
		}
		PlayerPrefs.SetFloat("DeletedSaveThisGame", 0f);
		StartCoroutine(WaitTime());
	}

	private IEnumerator WaitTime()
	{
		yield return new WaitForSeconds(0.3f);
		AudioSource src = GetComponent<AudioSource>();
		if (src != null)
		{
			src.Play();
		}
		if (!isNeil)
		{
			yield return new WaitForSeconds(0.35f);
			if (PlayerPrefs.GetInt("WarningDisable1") == 1)
			{
				LoadScene = "MainMenu";
			}
			else
			{
				LoadScene = "Warning";
			}
			SceneManager.LoadSceneAsync(LoadScene);
		}
		else
		{
			yield return new WaitForSeconds(0.15f);
			LoadScene = "School";
			SceneManager.LoadSceneAsync(LoadScene);
		}
	}

	public void OnSecretVideoEnd(VideoPlayer vp)
	{
		if (PlayerPrefs.GetInt("WarningDisable1") == 1)
		{
			LoadScene = "MainMenu";
		}
		else
		{
			LoadScene = "Warning";
		}
		SceneManager.LoadSceneAsync(LoadScene);
	}
}

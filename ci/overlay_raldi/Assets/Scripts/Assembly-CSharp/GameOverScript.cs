using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameOverScript : MonoBehaviour
{
	public enum ButtonAction
	{
		Retry = 0,
		Quit = 1
	}

	private Image image;

	public Sprite[] images;

	public GameObject load;

	private Image[] allImages;

	private TMP_Text[] allTMPTexts;

	private AudioSource audioDevice;

	public Image rank;

	public Sprite[] ranks;

	public TMP_Text noteboos;

	public TMP_Text dots;

	private void Awake()
	{
		image = GetComponent<Image>();
		audioDevice = GetComponent<AudioSource>();
		allImages = FindObjectsOfType<Image>();
		allTMPTexts = FindObjectsOfType<TMP_Text>();
		if (images != null && images.Length > 0 && image != null)
		{
			image.sprite = images[Random.Range(0, images.Length)];
		}
		if (ranks != null && ranks.Length > 0 && rank != null)
		{
			rank.sprite = ranks[Random.Range(0, ranks.Length)];
		}
		if (noteboos != null) noteboos.text = PlayerPrefs.GetInt("Notebooks", 0).ToString();
		if (dots != null) dots.text = PlayerPrefs.GetInt("Dots", 0).ToString();
	}

	public void OnRetryButtonClicked()
	{
		PressButton(ButtonAction.Retry);
	}

	public void OnQuitButtonClicked()
	{
		PressButton(ButtonAction.Quit);
	}

	private void PressButton(ButtonAction action)
	{
		if (audioDevice != null) audioDevice.Play();
		if (action == ButtonAction.Retry)
		{
			SceneManager.LoadScene("School");
		}
		else
		{
			SceneManager.LoadScene("MainMenu");
		}
	}
}

using UnityEngine;
using UnityEngine.UI;

public class GayTitle : MonoBehaviour
{
	public RawImage title;

	public Texture gayTitle;

	public AudioClip aud_Gay;

	public GameObject menuController;

	public GameObject oldTitle;

	private void Start()
	{
		System.DateTime now = System.DateTime.Now;
		if (now.Month == 4 && now.Day == 1)
		{
			if (title != null) title.texture = gayTitle;
			if (menuController != null)
			{
				Transform t = menuController.transform.Find("AudioSource");
				AudioSource src = t != null ? t.GetComponent<AudioSource>() : menuController.GetComponent<AudioSource>();
				if (src != null && aud_Gay != null)
				{
					src.Stop();
					src.clip = aud_Gay;
					src.Play();
				}
			}
		}
		else if (Random.Range(1f, 99f) >= 98.5f)
		{
			if (oldTitle != null) oldTitle.SetActive(false);
			if (title != null) title.texture = gayTitle;
		}
	}
}

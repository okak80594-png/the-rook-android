using UnityEngine;

public class PauseYCTP : MonoBehaviour
{
	public GameObject[] pauseShit;

	public GameObject[] holyShit;

	private void EnableShit()
	{
		if (pauseShit != null)
		{
			for (int i = 0; i < pauseShit.Length; i++)
			{
				if (pauseShit[i] != null)
				{
					pauseShit[i].SetActive(true);
				}
			}
		}
	}

	private void OnEnable()
	{
		EnableShit();
		if (holyShit != null)
		{
			for (int i = 0; i < holyShit.Length; i++)
			{
				if (holyShit[i] != null)
				{
					holyShit[i].SetActive(false);
				}
			}
		}
	}
}

using UnityEngine;
using UnityEngine.Events;

public class menuFadeScript : MonoBehaviour
{
	public GameObject menu1;

	public GameObject menu2;

	public transitionScript ts;

	public void Fade()
	{
		UnityEvent unityEvent = new UnityEvent();
		unityEvent.AddListener(delegate
		{
			if (menu1 != null)
			{
				menu1.SetActive(false);
			}
		});
		unityEvent.AddListener(delegate
		{
			if (menu2 != null)
			{
				menu2.SetActive(true);
			}
		});
		if (ts != null)
		{
			StartCoroutine(ts.screenFade(unityEvent));
		}
	}

	public void SetMenu1(GameObject menu)
	{
		menu1 = menu;
	}

	public void SetMenu2(GameObject menu)
	{
		menu2 = menu;
	}
}

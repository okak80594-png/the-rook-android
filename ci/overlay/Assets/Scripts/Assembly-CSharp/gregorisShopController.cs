using System.Collections;
using UnityEngine;
using UnityEngine.Events;

public class gregorisShopController : MonoBehaviour
{
	public GameObject shopMenu;
	public transitionScript ts;
	public GameControllerScript gc;
	public AudioSource aud;
	public AudioClip hello;
	private bool saidHello;

	private void OnTriggerEnter(Collider other)
	{
		if (other != null && other.CompareTag("Player") && !saidHello && aud != null)
		{
			aud.PlayOneShot(hello);
			saidHello = true;
		}
	}

	private void OnTriggerStay(Collider other)
	{
		if (Time.timeScale != 0f && other != null && other.CompareTag("Player") && DaldiMobileInput.PrimaryClickDown())
		{
			OpenShop();
		}
	}

	public void OpenShop()
	{
		UnityEvent evt = new UnityEvent();
		evt.AddListener(ShowShopMenu);
		if (ts != null)
		{
			StartCoroutine(ts.screenFade(evt));
		}
		else
		{
			ShowShopMenu();
		}
		if (gc != null)
		{
			gc.learningActive = true;
			if (gc.cursorController != null)
			{
				gc.cursorController.UnlockCursor();
			}
			gc.mouseLocked = false;
			if (gc.reticle != null)
			{
				gc.reticle.SetActive(false);
			}
		}
	}

	public void ExitShop()
	{
		UnityEvent evt = new UnityEvent();
		evt.AddListener(HideShopMenu);
		if (ts != null)
		{
			StartCoroutine(ts.screenFade(evt));
		}
		else
		{
			HideShopMenu();
		}
		if (gc != null)
		{
			gc.learningActive = false;
			if (!gc.learningActive)
			{
				if (gc.cursorController != null)
				{
					gc.cursorController.LockCursor();
				}
				gc.mouseLocked = true;
				if (gc.reticle != null)
				{
					gc.reticle.SetActive(true);
				}
			}
		}
	}

	private void ShowShopMenu()
	{
		if (shopMenu != null)
		{
			shopMenu.SetActive(true);
		}
	}

	private void HideShopMenu()
	{
		if (shopMenu != null)
		{
			shopMenu.SetActive(false);
		}
	}
}

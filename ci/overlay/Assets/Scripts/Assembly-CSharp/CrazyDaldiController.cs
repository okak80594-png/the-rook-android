using System.Collections;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CrazyDaldiController : MonoBehaviour
{
	public GameControllerScript gc;
	public GameObject CrazyDaldiUI;
	public Transform ArrowUI;
	public GameObject CurNotebook;
	public TMP_Text timerText;
	public RectTransform SpamtonFly;
	public Image CountdownMask;
	public Sprite[] CountdownMaskSprites;
	public float gameTime;
	public bool CrazyDaldiActive;

	public void StartCrazyDaldi()
	{
		StartCoroutine(Countdown());
		if (gc != null && gc.notebookScripts != null)
		{
			for (int i = 0; i < gc.notebookScripts.Length; i++)
			{
				if (gc.notebookScripts[i] != null)
				{
					gc.notebookScripts[i].Despawn();
				}
			}
		}
		RespawnNotebook();
	}

	public IEnumerator Countdown()
	{
		if (SpamtonFly != null)
		{
			DOTween.To(() => SpamtonFly.anchoredPosition.x, delegate(float x)
			{
				Vector2 p = SpamtonFly.anchoredPosition;
				p.x = x;
				SpamtonFly.anchoredPosition = p;
			}, -85f, 0.5f);
		}
		if (gc != null && gc.player != null)
		{
			gc.player.locked = true;
		}
		for (int i = 3; i >= 0; i--)
		{
			if (CountdownMask != null && CountdownMaskSprites != null && i < CountdownMaskSprites.Length)
			{
				CountdownMask.sprite = CountdownMaskSprites[i];
			}
			yield return new WaitForSeconds(1f);
		}
		if (CountdownMask != null)
		{
			CountdownMask.enabled = false;
		}
		if (gc != null)
		{
			if (gc.player != null)
			{
				gc.player.locked = false;
			}
			gc.ActivateSpoopMode();
		}
		CrazyDaldiActive = true;
		if (CrazyDaldiUI != null)
		{
			CrazyDaldiUI.SetActive(true);
		}
		yield return new WaitForSeconds(1f);
		if (SpamtonFly != null)
		{
			DOTween.To(() => SpamtonFly.anchoredPosition.x, delegate(float x)
			{
				Vector2 p = SpamtonFly.anchoredPosition;
				p.x = x;
				SpamtonFly.anchoredPosition = p;
			}, 275f, 0.5f);
		}
	}

	private void Update()
	{
		if (!CrazyDaldiActive)
		{
			return;
		}
		if (gameTime > 0f)
		{
			gameTime -= Time.deltaTime;
			if (timerText != null)
			{
				timerText.text = Mathf.RoundToInt(gameTime).ToString();
			}
		}
		if (gc == null || gc.cameraTransform == null || CurNotebook == null || ArrowUI == null)
		{
			return;
		}
		Vector3 dir = CurNotebook.transform.position - gc.cameraTransform.position;
		dir = gc.cameraTransform.InverseTransformDirection(dir);
		float angle = Mathf.Atan2(-dir.x, dir.z) * 57.29578f;
		ArrowUI.eulerAngles = new Vector3(0f, 0f, angle);
	}

	public void RespawnNotebook()
	{
		if (gc == null || gc.notebookScripts == null || gc.notebookScripts.Length == 0)
		{
			return;
		}
		int attempts = 0;
		NotebookScript ns = gc.notebookScripts[Random.Range(0, gc.notebookScripts.Length)];
		while (ns != null && gc.player != null && Vector3.Distance(ns.transform.position, gc.player.transform.position) <= 50f && attempts < 1000)
		{
			ns = gc.notebookScripts[Random.Range(0, gc.notebookScripts.Length)];
			attempts++;
		}
		if (ns != null)
		{
			ns.Respawn();
			CurNotebook = ns.gameObject;
		}
	}
}

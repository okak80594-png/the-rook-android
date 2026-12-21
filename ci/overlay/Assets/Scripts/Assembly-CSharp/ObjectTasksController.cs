using System.Collections;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ObjectTasksController : MonoBehaviour
{
	public GameControllerScript gc;
	private InputManager _input;
	public GameObject[] portraits;
	public GameObject infoBox;
	public TMP_Text infoText;
	public Sprite[] portraitsSelect;
	public Sprite[] portraitsDeselect;
	private bool allDone;
	private bool[] doneTasks;
	private Image[] portraitImages;
	private float selectTimer;
	private int curSelect;
	private bool selecting;
	public GameObject primeRoom;
	public GameObject school;
	public Transform player;
	public CanvasGroup Unlock;
	public AudioSource music;

	private void Start()
	{
		_input = FindObjectOfType<InputManager>();
		if (portraits == null)
		{
			portraits = new GameObject[0];
		}
		if (portraitImages == null || portraitImages.Length < portraits.Length)
		{
			portraitImages = new Image[portraits.Length];
		}
		for (int i = 0; i < portraits.Length; i++)
		{
			if (portraits[i] != null)
			{
				portraitImages[i] = portraits[i].GetComponent<Image>();
			}
		}
	}

	private void OnEnable()
	{
		if (gc != null)
		{
			gc.UnlockMouse();
		}
		SaveLoadSystem sls = FindObjectOfType<SaveLoadSystem>();
		if (sls == null || sls.Data == null)
		{
			return;
		}
		doneTasks = sls.Data.objectasks;
		if (doneTasks != null)
		{
			int count = 0;
			for (int i = 0; i < doneTasks.Length && i < 6; i++)
			{
				if (doneTasks[i])
				{
					if (portraits != null && i < portraits.Length && portraits[i] != null)
					{
						portraits[i].SetActive(false);
						count++;
					}
				}
			}
			if (count == 6)
			{
				allDone = true;
			}
		}
		if (portraits != null && portraits.Length > 6)
		{
			SaveLoadSystem sls2 = FindObjectOfType<SaveLoadSystem>();
			if (sls2 != null && sls2.Data != null && portraits[6] != null)
			{
				portraits[6].SetActive(!sls2.Data.daldiPrimeUnlocked);
			}
		}
	}

	private void Update()
	{
		if (_input != null && _input.GetActionDown("Pause") && gc != null)
		{
			gc.toggleGameboy();
		}
		if (!selecting)
		{
			return;
		}
		if (selectTimer > 0f)
		{
			selectTimer -= Time.unscaledDeltaTime;
			return;
		}
		if (portraitImages != null && curSelect >= 0 && curSelect < portraitImages.Length && portraitImages[curSelect] != null && portraitsSelect != null && portraitsDeselect != null && curSelect < portraitsSelect.Length && curSelect < portraitsDeselect.Length)
		{
			Sprite next = portraitImages[curSelect].sprite == portraitsSelect[curSelect] ? portraitsDeselect[curSelect] : portraitsSelect[curSelect];
			portraitImages[curSelect].sprite = next;
		}
		selectTimer = 0.5f;
	}

	public void HoverUpdate(int ID)
	{
		selecting = true;
		curSelect = ID;
		selectTimer = 0.5f;
		if (portraitImages != null && ID >= 0 && ID < portraitImages.Length && portraitImages[ID] != null && portraitsSelect != null && ID < portraitsSelect.Length)
		{
			portraitImages[ID].sprite = portraitsSelect[ID];
		}
	}

	public void UnHover()
	{
		selecting = false;
	}

	public void question()
	{
		if (allDone)
		{
			StartCoroutine(Fade());
		}
	}

	public IEnumerator Fade()
	{
		if (music != null)
		{
			music.Stop();
		}
		if (Unlock != null)
		{
			Unlock.gameObject.SetActive(true);
			Unlock.alpha = 0f;
			DOTween.To(() => Unlock.alpha, delegate(float a) { Unlock.alpha = a; }, 1f, 0.5f);
		}
		yield return new WaitForSecondsRealtime(3f);
		if (gc != null)
		{
			gc.toggleGameboy();
		}
		if (player != null)
		{
			player.position += new Vector3(0f, 160f, 0f);
		}
		if (gc != null)
		{
			gc.canPause = false;
			if (primeRoom != null) primeRoom.SetActive(true);
			if (school != null) school.SetActive(false);
			if (gc.DaldiTuter != null && gc.DaldiTuter.Length > 0 && gc.DaldiTuter[0] != null)
			{
				gc.DaldiTuter[0].SetActive(false);
			}
			if (gc.player != null && gc.player.hud != null)
			{
				gc.player.hud.enabled = false;
			}
			if (gc.schoolMusic != null)
			{
				gc.schoolMusic.Stop();
			}
			if (gc.characters != null)
			{
				for (int i = 0; i < gc.characters.Length; i++)
				{
					if (gc.characters[i] != null) gc.characters[i].SetActive(false);
				}
			}
		}
		yield return true;
	}

	public void moreInfo(string text)
	{
		if (infoBox != null) infoBox.SetActive(true);
		if (infoText != null) infoText.text = text;
	}
}

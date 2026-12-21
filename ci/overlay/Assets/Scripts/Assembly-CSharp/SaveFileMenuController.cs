using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SaveFileMenuController : MonoBehaviour
{
	[Header("ints/floats/bools")]
	public int saveSelected;

	private float Rotation;

	private bool start = true;

	private bool changed;

	private bool inSelect = true;

	private bool naming;

	[Header("game objects/transforms")]
	public GameObject namer;

	public GameObject warning;

	public GameObject arrowHint;

	public GameObject BaddThingy;

	public Transform characterHolder;

	public Transform Curtain1;

	public Transform Curtain2;

	public RectTransform InfoBoard;

	[Header("text")]
	public TMP_Text saveNameText;

	public TMP_Text saveTimeText;

	public TMP_Text saveSlotText;

	public TMP_InputField nam;

	[Header("sound")]
	public AudioSource aud;

	public AudioSource music;

	public AudioSource musicMelody;

	public AudioClip select;

	public AudioClip Mus_Curtains;

	public AudioClip Mus_FileStartup;

	public AudioClip Mus_Baseline;

	public AudioClip[] Mus_SlotMelodys;

	[Header("other")]
	public SaveFileCharacter[] characters;

	public badgeController bc;

	private List<PlayerData> files;

	private InputManager _Input;

	public string[] blockedNames;

	private bool disable;

	private GameObject mobileBar;

	private RectTransform mobileBarRect;

	private static SaveLoadSystem cachedSaveSystem;

	private static SaveLoadSystem GetSaveSystem()
	{
		if (cachedSaveSystem != null)
		{
			return cachedSaveSystem;
		}
		cachedSaveSystem = SaveLoadSystem.Instance;
		if (cachedSaveSystem == null)
		{
			cachedSaveSystem = UnityEngine.Object.FindObjectOfType<SaveLoadSystem>();
		}
		if (cachedSaveSystem == null)
		{
			GameObject go = new GameObject("SaveLoadSystem");
			UnityEngine.Object.DontDestroyOnLoad(go);
			cachedSaveSystem = go.AddComponent<SaveLoadSystem>();
		}
		return cachedSaveSystem;
	}

	private void Start()
	{
		cachedSaveSystem = null;
		start = true;
		inSelect = true;
		naming = false;
		changed = false;
		disable = false;
		files = new List<PlayerData>();
		_Input = InputManager.Current;
		if (_Input == null)
		{
			_Input = UnityEngine.Object.FindObjectOfType<InputManager>();
		}
		if (aud == null)
		{
			aud = GetComponent<AudioSource>();
		}
		for (int i = 0; i < 4; i++)
		{
			PlayerPrefs.SetInt("SelectedFile", i + 1);
			SaveLoadSystem sls = GetSaveSystem();
			sls.Load("Save", true);
			files.Add(sls.Data);
			CheckSaveColor(i);
		}
		if (music != null)
		{
			if (Mus_Curtains != null)
			{
				music.clip = Mus_Curtains;
			}
			music.Play();
		}
		PlayerPrefs.SetInt("SelectedFile", saveSelected + 1);
		BuildMobileUI();
	}

	private void Update()
	{
		if (disable)
		{
			return;
		}
		if (!start)
		{
			if (!inSelect)
			{
				if (!naming)
				{
					if (Input.GetKeyDown("enter") || Input.GetKeyDown("return"))
					{
						SaveLoadSystem sls = GetSaveSystem();
						sls.Save("Save", true);
						StartCoroutine(MenuDelay(saveSelected, false));
					}
				}
				else if (Input.GetKeyDown("enter") || Input.GetKeyDown("return"))
				{
					nameEntered();
				}
			}
			else
			{
				if (Input.GetKeyDown("enter") || Input.GetKeyDown("return"))
				{
					PlayerPrefs.SetInt("SelectedFile", saveSelected + 1);
					SelectFile();
				}
				else if (Input.GetKeyDown("backspace"))
				{
					DeleteSelectedSlot();
				}
			}
			if (Input.GetAxisRaw("Strafe") == 0f || !changed)
			{
				saveSelected = (int)Mathf.Repeat((float)((int)Input.GetAxisRaw("Strafe") + saveSelected), 4f);
				Rotation = Mathf.Repeat(Rotation + Input.GetAxisRaw("Strafe") * 90f, 360f);
				changed = false;
				if (Input.GetAxisRaw("Strafe") != 0f)
				{
					ChangeSelection();
				}
			}
		}
		else if (Input.anyKeyDown || Input.touchCount > 0 || Input.GetMouseButtonDown(0) || DaldiMobileInput.PrimaryClickFrame())
		{
			Intro();
		}
	}

	private void Intro()
	{
		if (!start)
		{
			return;
		}
		if (PlayerPrefs.GetInt("seenArrow", 0) == 0 && arrowHint != null)
		{
			arrowHint.SetActive(true);
		}
		StartCoroutine(SwapBoard(files[saveSelected]));
		if (mobileBar != null)
		{
			mobileBar.SetActive(true);
		}
		OpenCurtains();
		if (music != null)
		{
			if (Mus_Baseline != null)
			{
				music.clip = Mus_Baseline;
			}
			music.Play();
		}
		start = false;
	}

	private void DeleteSelectedSlot()
	{
		PlayerPrefs.SetInt("SelectedFile", saveSelected + 1);
		GetSaveSystem().Load("Save", true);
		string path = Application.persistentDataPath + "/Save" + PlayerPrefs.GetInt("SelectedFile", 0).ToString();
		if (!File.Exists(path))
		{
			Debug.Log("cant delete BECAUSE ITS NOT THERE");
		}
		else
		{
			File.Delete(path);
		}
		ChangeSelection();
		CheckSaveColor(saveSelected);
		PlayerData empty = new PlayerData();
		if (files != null && saveSelected >= 0 && saveSelected < files.Count)
		{
			files[saveSelected] = empty;
		}
		if (bc != null)
		{
			bc.CheckBadges(empty);
		}
	}

	public void ChangeSelection()
	{
		PlayerPrefs.SetInt("seenArrow", 1);
		if (arrowHint != null)
		{
			arrowHint.SetActive(false);
		}
		PlayerPrefs.SetInt("SelectedFile", saveSelected + 1);
		if (characterHolder != null)
		{
			StartCoroutine(RotateHolder(Quaternion.Euler(0f, Rotation, 0f), 1f));
		}
		StopCoroutine("SwapBoard");
		if (files != null && saveSelected >= 0 && saveSelected < files.Count)
		{
			StartCoroutine(SwapBoard(files[saveSelected]));
		}
		if (aud != null && select != null)
		{
			aud.PlayOneShot(select);
		}
		if (Mus_SlotMelodys != null && saveSelected >= 0 && saveSelected < Mus_SlotMelodys.Length && musicMelody != null)
		{
			musicMelody.clip = Mus_SlotMelodys[saveSelected];
			musicMelody.Play();
			if (music != null)
			{
				musicMelody.time = music.time;
			}
		}
		changed = true;
	}

	public void GetFileInfo(PlayerData data)
	{
		string path = Application.persistentDataPath + "/Save" + (saveSelected + 1);
		if (File.Exists(path))
		{
			if (data == null)
			{
				data = new PlayerData();
			}
			if (saveNameText != null)
			{
				saveNameText.text = data.name;
			}
			if (saveSlotText != null)
			{
				saveSlotText.text = "SLOT: " + (saveSelected + 1);
			}
			if (saveTimeText != null)
			{
				TimeSpan ts = TimeSpan.FromSeconds(data.time);
				saveTimeText.text = "TIME: " + string.Format("{0:D2}:{1:D2}:{2:D2}", ts.Hours, ts.Minutes, ts.Seconds);
			}
		}
		else
		{
			if (saveNameText != null)
			{
				saveNameText.text = "Empty Save File";
			}
			if (saveSlotText != null)
			{
				saveSlotText.text = "SLOT: " + (saveSelected + 1);
			}
			if (saveTimeText != null)
			{
				saveTimeText.text = "TIME: none";
			}
		}
	}

	public void CheckSaveColor(int i)
	{
		if (characters == null || i < 0 || i >= characters.Length || characters[i] == null || characters[i].renderer == null)
		{
			return;
		}
		SaveFileCharacter c = characters[i];
		PlayerPrefs.SetInt("SelectedFile", i + 1);
		string path = Application.persistentDataPath + "/Save" + (i + 1);
		if (File.Exists(path))
		{
			SaveLoadSystem sls = GetSaveSystem();
			sls.Load("Save", true);
			PlayerData d = sls.Data;
			if (d != null)
			{
				c.renderer.material.SetColor("_TargetColor", new Color(d.playerColor_r, d.playerColor_g, d.playerColor_b, 1f));
			}
		}
		else
		{
			c.renderer.material.SetColor("_Color", new Color(0f, 0f, 0f, 1f));
		}
	}

	public void SelectFile()
	{
		string path = Application.persistentDataPath + "/Save" + (saveSelected + 1);
		if (File.Exists(path))
		{
			if (files == null || saveSelected < 0 || saveSelected >= files.Count)
			{
				return;
			}
			PlayerData d = files[saveSelected];
			if (d == null)
			{
				d = new PlayerData();
				files[saveSelected] = d;
			}
			if (d.version != Application.version)
			{
				if (warning != null)
				{
					warning.SetActive(true);
				}
				inSelect = false;
				SaveLoadSystem sls = GetSaveSystem();
				sls.Load("Save", true);
				if (sls.Data == null)
				{
					sls.Data = new PlayerData();
				}
				sls.Data.version = Application.version;
				if (files[saveSelected] != null)
				{
					files[saveSelected].version = Application.version;
				}
			}
			else
			{
				StartCoroutine(MenuDelay(saveSelected, false));
			}
		}
		else
		{
			if (namer != null)
			{
				namer.SetActive(true);
			}
			inSelect = false;
			naming = true;
			SetMobileBarTop(true);
			if (nam != null)
			{
				nam.text = "";
				nam.ActivateInputField();
			}
		}
	}

	public void nameEntered()
	{
		if (disable)
		{
			return;
		}
		string text = nam != null ? nam.text : "";
		if (text == null)
		{
			text = "";
		}
		string lower = text.ToLower();
		if (blockedNames != null && Array.Exists(blockedNames, delegate(string el)
		{
			return el == lower;
		}))
		{
			Application.Quit();
			return;
		}
		if (lower == "badd")
		{
			if (music != null)
			{
				music.Stop();
			}
			if (BaddThingy != null)
			{
				BaddThingy.SetActive(true);
			}
			StartCoroutine(baddQuit());
			return;
		}
		if (lower == "waster")
		{
			SceneManager.LoadScene("Warning");
			return;
		}
		if (nam != null)
		{
			nam.DeactivateInputField();
		}
		SaveLoadSystem sls = GetSaveSystem();
		sls.Data = new PlayerData();
		sls.Data.name = text;
		sls.Data.version = Application.version;
		sls.Save("Save", true);
		StartCoroutine(MenuDelay(saveSelected, true));
	}

	public IEnumerator SwapBoard(PlayerData NextData)
	{
		if (InfoBoard != null)
		{
			StartCoroutine(MoveAnchoredY(InfoBoard, -150f, 0.25f));
		}
		yield return new WaitForSeconds(0.25f);
		GetFileInfo(NextData);
		if (bc != null)
		{
			bc.CheckBadges(NextData);
		}
		if (InfoBoard != null)
		{
			StartCoroutine(MoveAnchoredY(InfoBoard, -20f, 0.25f));
		}
	}

	public void OpenCurtains()
	{
		if (Curtain1 != null)
		{
			StartCoroutine(MoveLocalX(Curtain1, -2.5f, 0.5f));
		}
		if (Curtain2 != null)
		{
			StartCoroutine(MoveLocalX(Curtain2, 2.5f, 0.5f));
		}
	}

	public void CloseCurtains()
	{
		if (Curtain1 != null)
		{
			StartCoroutine(MoveLocalX(Curtain1, -1f, 0.5f));
		}
		if (Curtain2 != null)
		{
			StartCoroutine(MoveLocalX(Curtain2, 1f, 0.5f));
		}
	}

	public IEnumerator MenuDelay(int i, bool newSave = false)
	{
		disable = true;
		if (arrowHint != null)
		{
			arrowHint.SetActive(false);
		}
		PlayerPrefs.SetInt("seenArrow", 1);
		if (InfoBoard != null)
		{
			StartCoroutine(MoveAnchoredY(InfoBoard, -150f, 0.5f));
		}
		if (namer != null)
		{
			namer.SetActive(false);
		}
		if (warning != null)
		{
			warning.SetActive(false);
		}
		if (musicMelody != null)
		{
			musicMelody.Stop();
		}
		if (music != null)
		{
			music.Stop();
		}
		float selectLen = 0f;
		if (characters != null && i >= 0 && i < characters.Length && characters[i] != null)
		{
			SaveFileCharacter c = characters[i];
			if (c.animator != null)
			{
				c.animator.SetTrigger("Select");
			}
			if (aud != null && c.SelectSound != null)
			{
				aud.PlayOneShot(c.SelectSound);
				selectLen = c.SelectSound.length;
			}
			if (newSave && c.renderer != null)
			{
				c.renderer.material.SetColor("_Color", new Color(1f, 1f, 1f, 1f));
				c.renderer.material.SetColor("_TargetColor", new Color(0.4784f, 0.7882f, 0.4235f, 1f));
			}
		}
		yield return new WaitForSeconds(selectLen);
		CloseCurtains();
		yield return new WaitForSeconds(0.5f);
		SceneManager.LoadSceneAsync("MainMenu");
	}

	public IEnumerator baddQuit()
	{
		yield return new WaitForSeconds(5f);
		Application.Quit();
	}

	private IEnumerator RotateHolder(Quaternion target, float duration)
	{
		if (characterHolder == null)
		{
			yield break;
		}
		Quaternion startRot = characterHolder.rotation;
		float elapsed = 0f;
		while (elapsed < duration)
		{
			elapsed += Time.unscaledDeltaTime;
			float k = Mathf.Clamp01(elapsed / duration);
			characterHolder.rotation = Quaternion.Slerp(startRot, target, k);
			yield return null;
		}
		characterHolder.rotation = target;
	}

	private IEnumerator MoveAnchoredY(RectTransform rt, float targetY, float duration)
	{
		if (rt == null)
		{
			yield break;
		}
		Vector2 start = rt.anchoredPosition;
		float elapsed = 0f;
		while (elapsed < duration)
		{
			elapsed += Time.unscaledDeltaTime;
			float k = Mathf.Clamp01(elapsed / duration);
			rt.anchoredPosition = new Vector2(start.x, Mathf.Lerp(start.y, targetY, k));
			yield return null;
		}
		rt.anchoredPosition = new Vector2(start.x, targetY);
	}

	private IEnumerator MoveLocalX(Transform tr, float targetX, float duration)
	{
		if (tr == null)
		{
			yield break;
		}
		Vector3 start = tr.localPosition;
		float elapsed = 0f;
		while (elapsed < duration)
		{
			elapsed += Time.unscaledDeltaTime;
			float k = Mathf.Clamp01(elapsed / duration);
			tr.localPosition = new Vector3(Mathf.Lerp(start.x, targetX, k), start.y, start.z);
			yield return null;
		}
		tr.localPosition = new Vector3(targetX, start.y, start.z);
	}

	// ---------------- Mobile touch UI ----------------

	private void BuildMobileUI()
	{
		Canvas canvas = UnityEngine.Object.FindObjectOfType<Canvas>();
		if (canvas == null)
		{
			return;
		}
		mobileBar = new GameObject("DaldiSaveMobileBar", new Type[] { typeof(RectTransform) });
		mobileBar.transform.SetParent(canvas.transform, false);
		mobileBarRect = mobileBar.GetComponent<RectTransform>();
		mobileBarRect.anchorMin = new Vector2(0.5f, 0f);
		mobileBarRect.anchorMax = new Vector2(0.5f, 0f);
		mobileBarRect.pivot = new Vector2(0.5f, 0f);
		mobileBarRect.anchoredPosition = new Vector2(0f, 12f);
		mobileBarRect.sizeDelta = new Vector2(760f, 56f);
		Image bg = mobileBar.AddComponent<Image>();
		bg.color = new Color(0f, 0f, 0f, 0.35f);
		bg.raycastTarget = false;

		int n = 8;
		float w = 84f;
		float gap = 9f;
		float total = (float)n * w + (float)(n - 1) * gap;
		float startX = -total * 0.5f + w * 0.5f;
		for (int i = 0; i < n; i++)
		{
			float x = startX + (float)i * (w + gap);
			string label;
			int captured = i;
			switch (i)
			{
			case 0:
				label = "<";
				break;
			case 1:
			case 2:
			case 3:
			case 4:
				label = (i).ToString();
				break;
			case 5:
				label = ">";
				break;
			case 6:
				label = "OK";
				break;
			default:
				label = "DEL";
				break;
			}
			CreateMobileButton(mobileBar.transform, label, x, delegate
			{
				OnMobileButton(captured);
			});
		}
		mobileBar.SetActive(false);
	}

	private void CreateMobileButton(Transform parent, string label, float x, Action onClick)
	{
		GameObject go = new GameObject("Btn_" + label, new Type[] { typeof(RectTransform) });
		go.transform.SetParent(parent, false);
		RectTransform rt = go.GetComponent<RectTransform>();
		rt.anchorMin = new Vector2(0.5f, 0.5f);
		rt.anchorMax = new Vector2(0.5f, 0.5f);
		rt.pivot = new Vector2(0.5f, 0.5f);
		rt.anchoredPosition = new Vector2(x, 0f);
		rt.sizeDelta = new Vector2(84f, 48f);
		Image img = go.AddComponent<Image>();
		img.color = new Color(0.13f, 0.14f, 0.22f, 0.94f);
		Button button = go.AddComponent<Button>();
		button.targetGraphic = img;
		ColorBlock cb = button.colors;
		cb.normalColor = Color.white;
		cb.highlightedColor = new Color(0.75f, 0.8f, 1f, 1f);
		cb.pressedColor = new Color(0.5f, 0.58f, 0.95f, 1f);
		cb.selectedColor = new Color(0.85f, 0.9f, 1f, 1f);
		cb.colorMultiplier = 1f;
		button.colors = cb;
		if (onClick != null)
		{
			button.onClick.AddListener(delegate
			{
				onClick();
			});
		}
		GameObject textGo = new GameObject("Text", new Type[] { typeof(RectTransform) });
		textGo.transform.SetParent(go.transform, false);
		RectTransform trt = textGo.GetComponent<RectTransform>();
		trt.anchorMin = Vector2.zero;
		trt.anchorMax = Vector2.one;
		trt.offsetMin = Vector2.zero;
		trt.offsetMax = Vector2.zero;
		Text text = textGo.AddComponent<Text>();
		text.font = GetUIFont();
		text.fontSize = 26;
		text.alignment = TextAnchor.MiddleCenter;
		text.color = Color.white;
		text.text = label;
		text.raycastTarget = false;
		text.resizeTextForBestFit = true;
		text.resizeTextMinSize = 14;
		text.resizeTextMaxSize = 26;
	}

	private static Font cachedFont;

	private static Font GetUIFont()
	{
		if (cachedFont != null)
		{
			return cachedFont;
		}
		try
		{
			cachedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
		}
		catch (Exception)
		{
		}
		if (cachedFont == null)
		{
			try
			{
				cachedFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
			}
			catch (Exception)
			{
			}
		}
		return cachedFont;
	}

	private void SetMobileBarTop(bool top)
	{
		if (mobileBarRect == null)
		{
			return;
		}
		if (top)
		{
			mobileBarRect.anchorMin = new Vector2(0.5f, 1f);
			mobileBarRect.anchorMax = new Vector2(0.5f, 1f);
			mobileBarRect.pivot = new Vector2(0.5f, 1f);
			mobileBarRect.anchoredPosition = new Vector2(0f, -8f);
		}
		else
		{
			mobileBarRect.anchorMin = new Vector2(0.5f, 0f);
			mobileBarRect.anchorMax = new Vector2(0.5f, 0f);
			mobileBarRect.pivot = new Vector2(0.5f, 0f);
			mobileBarRect.anchoredPosition = new Vector2(0f, 12f);
		}
	}

	private void OnMobileButton(int index)
	{
		if (disable || start)
		{
			return;
		}
		if (index == 6)
		{
			OnMobileConfirm();
			return;
		}
		if (index == 7)
		{
			if (inSelect && !naming)
			{
				DeleteSelectedSlot();
			}
			return;
		}
		if (!inSelect || naming)
		{
			return;
		}
		if (index == 0)
		{
			saveSelected = (saveSelected + 3) % 4;
			Rotation = Mathf.Repeat(Rotation - 90f, 360f);
			ChangeSelection();
		}
		else if (index == 5)
		{
			saveSelected = (saveSelected + 1) % 4;
			Rotation = Mathf.Repeat(Rotation + 90f, 360f);
			ChangeSelection();
		}
		else if (index >= 1 && index <= 4)
		{
			int target = index - 1;
			if (target != saveSelected)
			{
				saveSelected = target;
				Rotation = (float)target * 90f;
				ChangeSelection();
			}
		}
	}

	private void OnMobileConfirm()
	{
		if (!inSelect)
		{
			if (!naming)
			{
				GetSaveSystem().Save("Save", true);
				StartCoroutine(MenuDelay(saveSelected, false));
			}
			else
			{
				nameEntered();
			}
		}
		else
		{
			PlayerPrefs.SetInt("SelectedFile", saveSelected + 1);
			SelectFile();
		}
	}
}

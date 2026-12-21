using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.UI;

public class ModdyFightController : MonoBehaviour
{
	[Serializable]
	public class itermWtfIsAClass
	{
		public string LeName;
		public int healsCool;
		public string AfterIEatThisImmaSayThis;
	}

	public PlayableDirector dodge;
	public Rigidbody2D heart;
	public DiologScript speach;
	public DiologScript flavor;
	public itermWtfIsAClass[] items;
	private string[] FlavorText;
	private string StartText;
	private string CheckText;
	public float attackTime;
	public float heartSpeed;
	private float attackDelay;
	private int parrys;
	private int maxParrys;
	private int playerHealth;
	private int playerKarma;
	private bool isModdyTurn;
	public new TMP_Text name;
	public TMP_Text health;
	public Slider healthSlid;
	public Slider karmaSlid;
	public Image moddyHead;
	public Image moddyTorso;
	public Sprite[] headSprites;
	public Sprite[] torsoSprites;
	public GameObject buttons;
	public GameObject actMenu;
	public GameObject itemMenu;
	public GameObject itemTemplate;
	public Transform whereSpawnItem;
	public GameObject sasns;
	public GameObject attacks;
	public RectTransform box;
	public AudioClip txt_char;
	public AudioClip txt_txt;
	public AudioClip HurtSound;
	public AudioClip HeelSound;
	public AudioClip aud_switch;
	public AudioSource aud;
	public AudioSource music;
	private Vector2 nextBox;
	private Vector2 nextBoxPos;
	private float damageTimer;
	private int karmaCount;
	private bool fightActive;
	private float karmaTick;

	private void Start()
	{
		FlavorText = new string[]
		{
			"* Moddy blocks the way!",
			"* You feel your sins crawling on your back.",
			"* Smells like bones and bad decisions.",
			"* Moddy grins wider.",
			"* The air is heavy."
		};
		StartText = "* Moddy blocks the way!";
		CheckText = "* MODDY - ATK 10 DEF 10\n* A skeleton with a grudge.";
		heartSpeed = heartSpeed > 0f ? heartSpeed : 180f;
		attackTime = 10f;
		playerHealth = 20;
		playerKarma = 0;
		maxParrys = 3;
		karmaCount = 0;
		fightActive = false;
		if (box != null)
		{
			nextBox = box.sizeDelta;
			nextBoxPos = box.anchoredPosition;
		}
		if (buttons != null) buttons.SetActive(false);
		if (actMenu != null) actMenu.SetActive(false);
		if (itemMenu != null) itemMenu.SetActive(false);
		if (sasns != null) sasns.SetActive(false);
		if (attacks != null) attacks.SetActive(false);
		BuildItemButtons();
		UpdateUI();
	}

	private void BuildItemButtons()
	{
		if (whereSpawnItem == null || itemTemplate == null || items == null) return;
		for (int i = whereSpawnItem.childCount - 1; i >= 0; i--)
		{
			Destroy(whereSpawnItem.GetChild(i).gameObject);
		}
		for (int i = 0; i < items.Length; i++)
		{
			if (items[i] == null) continue;
			GameObject go = Instantiate(itemTemplate, whereSpawnItem);
			go.SetActive(true);
			TMP_Text label = go.GetComponentInChildren<TMP_Text>();
			if (label != null) label.text = items[i].LeName;
			Button btn = go.GetComponentInChildren<Button>();
			int idx = i;
			if (btn != null)
			{
				btn.onClick.AddListener(delegate { CONSUME(idx); });
			}
		}
	}

	private void UpdateUI()
	{
		if (healthSlid != null) healthSlid.value = Mathf.Clamp01(playerHealth / 20f);
		if (karmaSlid != null) karmaSlid.value = Mathf.Clamp01(playerKarma / 20f);
		if (health != null) health.text = "HP " + Mathf.Max(0, playerHealth) + " / 20";
	}

	private void Update()
	{
		if (!fightActive) return;
		handleTimers();
		if (heart != null)
		{
			Vector2 mv = DaldiMobileInput.Move;
			if (mv.sqrMagnitude < 0.01f)
			{
				mv = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
			}
			if (mv.sqrMagnitude > 1f) mv.Normalize();
			Vector2 pos = (Vector2)heart.transform.localPosition + mv * heartSpeed * Time.deltaTime;
			if (box != null)
			{
				Vector2 half = box.sizeDelta * 0.5f;
				pos.x = Mathf.Clamp(pos.x, -half.x + 8f, half.x - 8f);
				pos.y = Mathf.Clamp(pos.y, -half.y + 8f, half.y - 8f);
			}
			moveHeart(pos);
		}
		damageTimer -= Time.deltaTime;
		if (playerKarma > 0)
		{
			karmaTick += Time.deltaTime;
			if (karmaTick >= 1f)
			{
				karmaTick = 0f;
				playerKarma = Mathf.Max(0, playerKarma - 1);
				UpdateUI();
			}
		}
		CheckBlastHits();
		if (DaldiMobileInput.ConsumeDown("Cancel") || Input.GetKeyDown(KeyCode.X))
		{
			fuckTheMenus();
			YourTurn();
		}
	}

	private void CheckBlastHits()
	{
		if (damageTimer > 0f || heart == null) return;
		wasterBlaster[] blasters = FindObjectsOfType<wasterBlaster>();
		for (int i = 0; i < blasters.Length; i++)
		{
			wasterBlaster b = blasters[i];
			if (b == null || b.col == null || !b.col.enabled) continue;
			if (b.col.OverlapPoint(heart.transform.position))
			{
				HurtPlayer(1);
				break;
			}
		}
	}

	private void HurtPlayer(int dmg)
	{
		damageTimer = 0.9f;
		playerHealth = Mathf.Max(0, playerHealth - dmg);
		playerKarma = Mathf.Min(20, playerKarma + dmg);
		if (aud != null && HurtSound != null) aud.PlayOneShot(HurtSound);
		UpdateUI();
		if (playerHealth <= 0)
		{
			EndFight();
		}
	}

	private void FixedUpdate()
	{
		if (box != null)
		{
			box.sizeDelta = Vector2.Lerp(box.sizeDelta, nextBox, Time.fixedDeltaTime * 10f);
			Vector2 p = Vector2.Lerp(box.anchoredPosition, nextBoxPos, Time.fixedDeltaTime * 10f);
			box.localPosition = new Vector3(p.x, p.y, 0f);
		}
	}

	public void StartFight()
	{
		fightActive = true;
		playerHealth = 20;
		playerKarma = 0;
		karmaCount = 0;
		parrys = 0;
		attackDelay = 1f;
		isModdyTurn = false;
		damageTimer = 0f;
		if (music != null) music.Play();
		randomModdySprite();
		UpdateUI();
		YourTurn();
		if (speach != null) speach.DoText(StartText);
	}

	public void EndFight()
	{
		fightActive = false;
		isModdyTurn = false;
		attackDelay = float.PositiveInfinity;
		StopAllCoroutines();
		if (attacks != null) attacks.SetActive(false);
		if (sasns != null) sasns.SetActive(false);
		if (buttons != null) buttons.SetActive(false);
		if (actMenu != null) actMenu.SetActive(false);
		if (itemMenu != null) itemMenu.SetActive(false);
		if (box != null) sizeBoxInstant(new Vector2(440f, 100f), new Vector2(-50f, -50f));
		if (music != null) music.Stop();
		if (speach != null) speach.DoText(playerHealth <= 0 ? "* You were defeated." : "* You spared Moddy.");
	}

	public void Fight()
	{
		if (!fightActive) return;
		fuckTheMenus();
		if (dodge != null) dodge.Play();
		parrys++;
		attackDelay = 2.5f;
		isModdyTurn = false;
		if (buttons != null) buttons.SetActive(false);
		if (speach != null) speach.DoText("* You raise your weapon...");
	}

	public void Check()
	{
		fuckTheMenus();
		if (speach != null) speach.DoText(CheckText);
		if (flavor != null) flavor.DoText(FlavorText != null && FlavorText.Length > 0 ? FlavorText[UnityEngine.Random.Range(0, FlavorText.Length)] : "* ...");
		attackDelay = 3f;
		isModdyTurn = false;
		buttons.SetActive(true);
	}

	public void Spare()
	{
		fuckTheMenus();
		karmaCount++;
		if (speach != null) speach.DoText("* You spare Moddy.");
		if (karmaCount >= maxParrys)
		{
			EndFight();
		}
		else
		{
			attackDelay = 2.5f;
			isModdyTurn = false;
			if (buttons != null) buttons.SetActive(true);
		}
	}

	private void YourTurn()
	{
		isModdyTurn = false;
		attackDelay = float.PositiveInfinity;
		if (attacks != null) attacks.SetActive(false);
		if (sasns != null) sasns.SetActive(false);
		sizeBox(new Vector2(440f, 100f), new Vector2(-50f, -50f));
		moveHeart(Vector2.zero);
		if (buttons != null) buttons.SetActive(true);
		if (actMenu != null) actMenu.SetActive(false);
		if (itemMenu != null) itemMenu.SetActive(false);
		randomModdySprite();
		if (flavor != null && FlavorText != null && FlavorText.Length > 0)
		{
			flavor.DoText(FlavorText[UnityEngine.Random.Range(0, FlavorText.Length)]);
		}
		UpdateUI();
	}

	public void moddysTurn()
	{
		isModdyTurn = true;
		attackTime = 10f;
		attackDelay = float.PositiveInfinity;
		fuckTheMenus();
		sizeBox(new Vector2(100f, 100f), new Vector2(-50f, -50f));
		moveHeart(Vector2.zero);
		if (heart != null) heart.gameObject.SetActive(true);
		if (attacks != null)
		{
			attacks.SetActive(false);
			moddyAttackController atk = attacks.GetComponentInChildren<moddyAttackController>(true);
			if (atk != null)
			{
				atk.mod = this;
			}
			attacks.SetActive(true);
		}
		StartCoroutine(snasFlash(0.25f));
		if (speach != null) speach.DoText("* Moddy attacks!");
		randomModdySprite();
	}

	private void CONSUME(int ID)
	{
		if (items == null || ID < 0 || ID >= items.Length || items[ID] == null) return;
		itermWtfIsAClass item = items[ID];
		playerHealth = Mathf.Min(20, playerHealth + Mathf.Max(0, item.healsCool));
		if (aud != null && HeelSound != null) aud.PlayOneShot(HeelSound);
		if (speach != null) speach.DoText(item.AfterIEatThisImmaSayThis);
		playerKarma = Mathf.Max(0, playerKarma - 2);
		UpdateUI();
		fuckTheMenus();
		attackDelay = 2f;
		isModdyTurn = false;
	}

	public void moveHeart(Vector2 pos)
	{
		if (heart != null)
		{
			heart.transform.localPosition = new Vector3(pos.x, pos.y, 0f);
		}
	}

	public void sizeBox(Vector2 size, Vector2 pos)
	{
		nextBox = size;
		nextBoxPos = pos;
	}

	public void sizeBoxInstant(Vector2 size, Vector2 pos)
	{
		nextBox = size;
		nextBoxPos = pos;
		if (box != null)
		{
			box.sizeDelta = size;
			box.localPosition = new Vector3(pos.x, pos.y, 0f);
		}
	}

	public void randomModdySprite()
	{
		if (moddyHead != null && headSprites != null && headSprites.Length > 0)
		{
			moddyHead.sprite = headSprites[UnityEngine.Random.Range(0, headSprites.Length)];
		}
		if (moddyTorso != null && torsoSprites != null && torsoSprites.Length > 0)
		{
			moddyTorso.sprite = torsoSprites[UnityEngine.Random.Range(0, torsoSprites.Length)];
		}
	}

	public void resetModdySprite()
	{
		if (moddyHead != null && headSprites != null && headSprites.Length > 0) moddyHead.sprite = headSprites[0];
		if (moddyTorso != null && torsoSprites != null && torsoSprites.Length > 0) moddyTorso.sprite = torsoSprites[0];
	}

	private void handleTimers()
	{
		if (attackDelay > 0f && !float.IsInfinity(attackDelay))
		{
			attackDelay -= Time.deltaTime;
			if (attackDelay <= 0f)
			{
				if (isModdyTurn) YourTurn();
				else moddysTurn();
			}
		}
		if (isModdyTurn)
		{
			attackTime -= Time.deltaTime;
			if (attackTime <= 0f)
			{
				YourTurn();
			}
		}
	}

	private void fuckTheMenus()
	{
		if (actMenu != null) actMenu.SetActive(false);
		if (itemMenu != null) itemMenu.SetActive(false);
		if (buttons != null) buttons.SetActive(false);
	}

	public IEnumerator snasFlash(float time = 0.25f)
	{
		if (sasns != null) sasns.SetActive(true);
		yield return new WaitForSeconds(time);
		if (sasns != null) sasns.SetActive(false);
	}
}

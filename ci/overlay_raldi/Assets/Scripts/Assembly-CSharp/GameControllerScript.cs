using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

public class GameControllerScript : MonoBehaviour
{
	private bool isLoadingScene;

	private List<AudioSource> pausedAudios;

	public CursorControllerScript cursorController;

	public PlayerScript player;

	public Transform playerTransform;

	public Transform cameraTransform;

	public Camera camera;

	private int cullingMask;

	public EntranceScript entrance_0;

	public EntranceScript entrance_1;

	public EntranceScript entrance_2;

	public EntranceScript entrance_3;

	public GameObject baldiTutor;

	public GameObject baldi;

	public BaldiScript baldiScrpt;

	public GameObject principal;

	public GameObject crafters;

	public GameObject playtime;

	public PlaytimeScript playtimeScript;

	public GameObject gottaSweep;

	public GameObject bully;

	public GameObject firstPrize;

	public GameObject TestEnemy;

	public FirstPrizeScript firstPrizeScript;

	public DrReflexScript drReflex;

	public OppoScript oppo;

	public Transform christianFirstPrize;

	public FirstPrizeScript christianFirstPrizeScript;

	public GameObject clocky;

	public GameObject quarter;

	public AudioSource tutorBaldi;

	public string mode;

	public int notebooks;

	public int failedNotebooks;

	public bool spoopMode;

	public bool finaleMode;

	public bool debugMode;

	public bool mouseLocked;

	public int exitsReached;

	public int itemSelected;

	public int[] item;

	public RawImage[] itemSlot;

	public RawImage[] itemSlotPrevious;

	private string[] itemNames;

	public TMP_Text itemText;

	public Texture[] itemTextures;

	public Texture[] itemTexturesLarge;

	public float[] weights;

	public GameObject bsodaSpray;

	public GameObject dietBsodaSpray;

	public GameObject evilBsodaSpray;

	public GameObject orangeSodaSpray;

	public GameObject fourSpray;

	public GameObject gum;

	public GameObject alarmClock;

	public TMP_Text notebookCount;

	public GameObject pauseMenu;

	public GameObject highScoreText;

	public GameObject reticle;

	public Image[] itemSlotBgs;

	private bool gamePaused;

	public bool learningActive;

	private AudioSource audioDevice;

	public AudioClip aud_Soda;

	public AudioClip aud_Spray;

	public AudioClip[] aud_buzz;

	public AudioClip aud_Hang;

	public AudioClip aud_Escape;

	public AudioClip aud_EscapeSlow;

	public AudioClip aud_2ndExitIntro;

	public AudioClip aud_2ndExitLoop;

	public AudioClip aud_3rdExitIntro;

	public AudioClip aud_3rdExitLoop;

	public AudioClip aud_Switch;

	public AudioSource schoolMusic;

	public AudioSource learnMusic;

	public AudioSource bossFightMusic;

	public AudioSource otherMusic;

	public Color baldiColor;

	public Color principalColor;

	public Color playtimeColor;

	public Color bullyColor;

	public Color sweepColor;

	public Color craftersColor;

	public Color prizeColor;

	public Color daveColor;

	public Color[] markColors;

	public Color reflexColor;

	public Color pacmanColor;

	public Color horseyColor;

	public Color blockyColor;

	public Color phontyColor;

	public Color superintendentColor;

	public Color presentColor;

	public Color drummerColor;

	public Color trumpColor;

	public Color chipColor;

	public Color blokeColor;

	public Color mrBeastColor;

	public Color weepColor;

	public Color evilClockColor;

	public Color _0PrizeColor;

	public Color fespColor;

	public AudioClip aud_ChipCrunch;

	public AudioClip aud_CoinDrop;

	public bool buzzSoundPlayed;

	public AudioClip aud_DrReflexBuzz;

	public AudioClip lap3;

	public GameObject itemShit;

	public Material nightSkybox;

	private SubtitleManager sm;

	public GameObject disableOnReflexAndPacman;

	public GameObject chalkErasers;

	public GameObject chalkBomb;

	public AudioClip aud_NotebookCollect;

	private bool increase;

	private bool decrease;

	public GameObject baldMan;

	public GameObject baldManCount;

	public GameObject raldMan;

	public GameObject raldManCount;

	public AudioClip aud_LockDoor;

	public AudioClip aud_TapeInsert;

	public AudioClip aud_ChalkEraser;

	public bool captions;

	public GameObject captionsToggle;

	public int maxNotebooks;

	public PacmanScript pacman;

	public int dots;

	public int maxDots;

	public TMP_Text dotCount;

	public GameObject dotIcon;

	public AudioClip aud_Pacman;

	public AudioClip aud_SchoolOfTerror;

	public bool extreme;

	public GameObject blindfold;

	public AudioClip aud_EscapeAI;

	public float timerSca;

	public AudioClip aud_ItemPickup;

	public Sprite present;

	public Animator itemPickupAnimation;

	public AudioClip aud_PriWhistle;

	public AudioClip aud_PriComing;

	public GameObject warning;

	public GameObject vendingMachines;

	public GameObject slotMachines;

	public CurrencyScript cs;

	public MrBeastScript mrBeast;

	public HappyBaldiScript hb;

	public HappyRaldiScript hr;

	public HappyDaveScript hd;

	public HappyMarcelloScript hm;

	public AudioClip aud_BOOM;

	public SpriteRenderer numBallSprite;

	public Sprite[] numBalls;

	public Sprite[] algebralians;

	public int numOfBall;

	public bool isHoldingBall;

	public GameObject noteboos;

	public GameObject mathMachines;

	public AudioClip aud_Wilhelm;

	public GameObject necNpcs;

	public GameObject notebook;

	public PhontyScript phonty;

	public bool gameModeRandomized;

	public RandomEventsManager randomEvents;

	public ZoomToAudio beatlol;

	public AudioClip aud_Bang;

	public GameObject grassBlock;

	public AudioClip aud_GrassPlace;

	public BaldiTVScript btv;

	public BaldiTVScript rtv;

	public AudioClip aud_GiftUnwrap;

	public AudioClip aud_Wrong;

	public GameObject baldiBall;

	public Sprite error;

	public AudioClip aud_Fart;

	public BaldiScript raldi;

	public AudioClip aud_EscapeRaldiIntro;

	public AudioClip aud_EscapeRaldiLoop;

	public AudioAmbientLight aal;

	public float bootsTimer;

	public int spoopNotebooks;

	public AILocationSelectorScript wanderer;

	public Transform wanderTarget;

	public AudioClip aud_Teleport;

	public DaveScript dave;

	public AudioClip aud_MarkScare;

	public GameObject markJumpscare;

	public MarcelloScript mark;

	public bool teleporting;

	private float accelerationMod;

	private float daveAngerIncrement;

	public AudioClip[] aud_DaveJumpscare;

	public GameObject horsey;

	public float learningTimeTime;

	public float jeffy;

	public bool jeffyActive;

	public AudioClip aud_JeffyHouse;

	public AudioClip aud_JeffyEscape;

	public float answersWrong;

	public Animator sunGlasses;

	public GameObject mysteriousTeleporter;

	public PizzaTimer timer;

	public int lap;

	public bool sunGlassesActive;

	public TMP_Text scoreText;

	public LapPortalScript[] portals;

	public bool isTransitioning;

	private AudioQueueScript audioQueue;

	public GameObject nanaPeel;

	public GameObject leePanan;

	public GameObject itemRandomizer;

	public Animator[] itemSlide;

	public Animator[] itemSlideBack;

	public float nanaTimer;

	public float ananTimer;

	public Transform nanaPeelsFolder;

	public float teleportTimer;

	public GameObject window;

	public Sprite forgorSprite;

	public float gumTimer;

	public Transform gumsFolder;

	public AudioClip aud_Scissors;

	public HudGaugeManager sg;

	public Sprite arrows;

	public Sprite arrowsNPC;

	public AudioClip aud_WOW;

	public Dictionary<string, Sprite> characterSpriteMap;

	public Sprite miniPorter;

	public int teleportis;

	public AudioClip aud_BALDINO;

	public GameObject balloonSpawner;

	public int mathMachinesCompleted;

	public Animator notebookHud;

	public GameObject notebooksHud;

	public Animator exitHud;

	public GameObject exitsHud;

	public GameObject noSqueeAreaPrefab;

	public GameObject[] disableOnBsodaChallenge;

	public Color targetSchoolColor;

	public GameObject npcEnablerStart;

	public GameObject npcEnabler;

	public AudioClip aud_DoubleTrouble;

	public GameObject officePartyMusic;

	public AudioClip aud_Oppo;

	public AudioClip aud_OppoEscape;

	[HideInInspector]
	public MusicBeat musicBeat;

	public AudioClip aud_Crackhouse;

	public AudioClip aud_MrBeaaaaast;

	public RectTransform raldicator;

	public RectTransform beasticator;

	public float raldicatorOffset;

	private void Awake()
	{
		float jeffyRoll = Random.Range(0f, 100f);
		jeffy = Mathf.RoundToInt(jeffyRoll);
		jeffyActive = false;
		if (jeffy >= 100f)
		{
			if (schoolMusic != null) schoolMusic.clip = aud_JeffyHouse;
			jeffyActive = true;
		}
		else if (PlayerPrefs.GetInt("Raldi", 0) == 1)
		{
			if (PlayerPrefs.GetInt("Baldi", 0) == 1)
			{
				if (schoolMusic != null) schoolMusic.clip = aud_DoubleTrouble;
			}
			else
			{
				if (schoolMusic != null) schoolMusic.clip = aud_Crackhouse;
				if (raldicator != null)
				{
					Vector3 lp = raldicator.localPosition;
					lp.x += raldicatorOffset;
					raldicator.localPosition = lp;
				}
				if (beasticator != null)
				{
					Vector3 bp = beasticator.localPosition;
					bp.x += raldicatorOffset;
					beasticator.localPosition = bp;
				}
			}
		}
		if (schoolMusic != null) schoolMusic.Play();
		if (musicBeat == null) musicBeat = GetComponent<MusicBeat>();
		if (mode != "reflex" && mode != "pacman" && mode != "oppo" && PlayerPrefs.GetInt("Raldi", 0) != 1 && npcEnablerStart != null)
		{
			npcEnablerStart.SetActive(true);
		}
		mode = PlayerPrefs.GetString("CurrentMode", "story");
		extreme = PlayerPrefs.GetInt("Extreme", 0) == 1 && mode != "story";
		if (item == null || item.Length < 3)
		{
			item = new int[3];
		}
		if (itemNames == null || itemNames.Length < 35)
		{
			itemNames = new string[35]
			{
				"Nothing", "Energy Flavored Zesty Bar", "Swinging Door Lock", "Principal's Keys", "BSODA", "Quarter",
				"Baldi's Least Favorite Tape", "Alarm Clock", "WD-NoSquee", "Safety Scissors", "Techno-Boots",
				"Dirty Chalk Eraser", "Diet BSODA", "Principal Whistle", "An Apple for Baldi", "Place Holder",
				"Present", "Evil BSODA", "Grass Block", "Detention Donut", "Baldi-Ball", "A Crackpipe for Raldi",
				"Dangerous Teleporter", "Get Out of Jail Free Card", "Hammer", "Dave's Favorite Pizza",
				"USB With a VIRUS!", "Shiny-Blocking Sunglasses", "Mysterious Teleporter", "Orange Soda",
				"Four's Original Ultimate Refresh", "'Nana Peel", "Coin Slot", "leeP anaN'", "Gum"
			};
		}
		if (itemTextures == null || itemTextures.Length < 35)
		{
			Texture[] keep = itemTextures;
			itemTextures = new Texture[35];
			if (keep != null)
			{
				for (int i = 0; i < keep.Length && i < itemTextures.Length; i++) itemTextures[i] = keep[i];
			}
		}
		if (itemTexturesLarge == null || itemTexturesLarge.Length < 35)
		{
			Texture[] keepLarge = itemTexturesLarge;
			itemTexturesLarge = new Texture[35];
			if (keepLarge != null)
			{
				for (int i = 0; i < keepLarge.Length && i < itemTexturesLarge.Length; i++) itemTexturesLarge[i] = keepLarge[i];
			}
		}
		timerSca = 1f;
		targetSchoolColor = Color.white;
		buzzSoundPlayed = false;
		increase = true;
	}

	private void Start()
	{
		cullingMask = camera.cullingMask;
		audioDevice = GetComponent<AudioSource>();
		sm = Object.FindObjectOfType<SubtitleManager>();
		audioQueue = GetComponent<AudioQueueScript>();
		LockMouse();
		UpdateNotebookCount();
		itemSelected = 0;
		UpdateItemName();
		increase = true;
		HandleGamemode();
		HandleFunSettings();
		HandleCheats();
		if (RenderSettings.skybox != null) RenderSettings.skybox.SetColor("_Tint", Color.white);
		Time.timeScale = timerSca;
	}

	private void HandleGamemode()
	{
		if (mode == "deaf")
		{
			SetupDeafMode();
		}
		else if (mode == "pacman")
		{
			SetupPacmanMode();
		}
		else if (mode == "bsoda")
		{
			SetupBsodaMode();
		}
		else if (mode == "pizza")
		{
			SetupPizzaMadness();
		}
		else if (mode == "oppo")
		{
			SetupOppoMode();
		}
		else if (mode == "baldcloner")
		{
			if (baldMan != null) baldMan.SetActive(true);
			if (baldManCount != null) baldManCount.SetActive(true);
			if (PlayerPrefs.GetInt("Raldi", 0) == 1)
			{
				if (raldMan != null) raldMan.SetActive(true);
				if (raldManCount != null) raldManCount.SetActive(true);
			}
		}
		else if (mode == "reflex")
		{
			SetupReflexMode();
		}
		else if (mode == "noitems")
		{
			if (itemShit != null) itemShit.SetActive(false);
		}
		else if (mode == "endless")
		{
			if (baldiScrpt != null) baldiScrpt.ActivateEndlessBehavior();
		}
	}

	private void HandleFunSettings()
	{
		if (PlayerPrefs.GetInt("FastAsFuck", 0) == 1) timerSca = 2f;
		if (PlayerPrefs.GetInt("CurrencyChaos", 0) == 1 && cs != null) cs.gameObject.SetActive(true);
		if (PlayerPrefs.GetInt("LetsGoGambling", 0) == 1)
		{
			if (vendingMachines != null) vendingMachines.SetActive(false);
			if (slotMachines != null) slotMachines.SetActive(true);
		}
		if (PlayerPrefs.GetInt("MathMachines", 0) == 1)
		{
			if (noteboos != null) noteboos.SetActive(false);
			if (mathMachines != null) mathMachines.SetActive(true);
		}
		if (PlayerPrefs.GetInt("NoBaldicator", 0) == 1 && baldiScrpt != null && baldiScrpt.Baldicator != null)
			baldiScrpt.Baldicator.gameObject.SetActive(false);
		if (PlayerPrefs.GetInt("NoDesks", 0) == 1)
		{
			GameObject[] desks = GameObject.FindGameObjectsWithTag("WoodObjec");
			for (int i = 0; i < desks.Length; i++) Object.Destroy(desks[i]);
		}
		if (PlayerPrefs.GetInt("IForgor", 0) == 1)
		{
			for (int j = 0; j < itemTextures.Length; j++) itemTextures[j] = forgorSprite.texture;
			for (int k = 1; k < itemNames.Length; k++) itemNames[k] = "???";
		}
		if (PlayerPrefs.GetInt("LightsOut", 0) == 1)
		{
			NightTextAndShit();
			if (mode != "pizza") targetSchoolColor = Color.black;
			else RenderSettings.ambientLight = Color.black;
			if (Camera.main != null)
			{
				Light l = Camera.main.GetComponent<Light>();
				if (l != null) l.enabled = true;
			}
		}
		debugMode = PlayerPrefs.GetInt("DebugMode", 0) == 1;
	}

	private void HandleCheats()
	{
		if (PlayerPrefs.GetInt("LegDay", 0) == 1 && TimePlayer.Instance != null) TimePlayer.Instance.timeScale = 2f;
		if (PlayerPrefs.GetInt("PrincipalBreak", 0) == 1 && officePartyMusic != null) officePartyMusic.SetActive(true);
	}

	private void SetupReflexMode()
	{
		ReflexAndPacmanShit();
		RenderSettings.ambientLight = new Color(0.25f, 0.25f, 0.25f, 1f);
		if (drReflex != null) drReflex.gameObject.SetActive(true);
	}

	private void SetupPacmanMode()
	{
		ReflexAndPacmanShit();
		RenderSettings.ambientLight = Color.black;
		if (player != null)
		{
			Light l = player.gameObject.AddComponent<Light>();
			if (l != null)
			{
				l.range = 20f;
				l.renderMode = LightRenderMode.ForcePixel;
			}
		}
		if (pacman != null) pacman.gameObject.SetActive(true);
		if (dotIcon != null) dotIcon.SetActive(true);
		if (dotCount != null) dotCount.gameObject.SetActive(true);
		if (wanderer != null) wanderer.ActivatePacmanMode();
	}

	private void SetupOppoMode()
	{
		ReflexAndPacmanShit();
		RenderSettings.ambientLight = new Color(0.1f, 0.1f, 0.1f, 1f);
		if (cs != null) cs.gameObject.SetActive(true);
	}

	private void SetupPizzaMadness()
	{
		if (baldiScrpt != null) baldiScrpt.ActivateEndlessBehavior();
		if (musicBeat != null)
		{
			musicBeat.beatHit.AddListener(BeatHit);
			if (timer != null)
			{
				musicBeat.BPM = timer.curBpm;
				musicBeat.syncBPM();
			}
		}
		if (!extreme)
		{
			ActivateSpoopMode();
			if (quarter != null) quarter.SetActive(true);
		}
		else if (schoolMusic != null)
		{
			schoolMusic.Stop();
		}
		if (PlayerPrefs.GetInt("ModeCompleted" + mode, 0) == 1 && portals != null)
		{
			for (int i = 0; i < portals.Length; i++)
			{
				if (portals[i] != null) portals[i].gameObject.SetActive(true);
			}
		}
	}

	private void ReflexAndPacmanShit()
	{
		if (schoolMusic != null) schoolMusic.Stop();
		if (baldiTutor != null) baldiTutor.SetActive(false);
		if (quarter != null) quarter.SetActive(true);
		NightTextAndShit();
		if (disableOnReflexAndPacman != null) disableOnReflexAndPacman.SetActive(false);
		if (chalkErasers != null) chalkErasers.SetActive(true);
		if (extreme && mode != "oppo")
		{
			if (principal != null) principal.SetActive(true);
			if (crafters != null) crafters.SetActive(true);
			if (playtime != null) playtime.SetActive(true);
			if (gottaSweep != null) gottaSweep.SetActive(true);
			if (bully != null) bully.SetActive(true);
			if (firstPrize != null) firstPrize.SetActive(true);
		}
	}

	private void NightTextAndShit()
	{
		RenderSettings.skybox = nightSkybox;
		if (notebookCount != null) notebookCount.color = Color.white;
		if (itemText != null) itemText.color = Color.white;
		if (scoreText != null) scoreText.color = Color.white;
	}

	private void SetupBsodaMode()
	{
		int id = extreme ? 12 : 4;
		CollectItem(id, true);
		CollectItem(id, true);
		CollectItem(id, true);
		if (disableOnBsodaChallenge != null)
		{
			for (int i = 0; i < disableOnBsodaChallenge.Length; i++)
				if (disableOnBsodaChallenge[i] != null) disableOnBsodaChallenge[i].SetActive(false);
		}
		if (schoolMusic != null) schoolMusic.Stop();
	}

	private void SetupDeafMode()
	{
		AudioListener.volume = 0f;
		if (extreme)
		{
			GameObject[] npcs = GameObject.FindGameObjectsWithTag("NPC");
			for (int i = 0; i < npcs.Length; i++)
			{
				if (npcs[i] == null) continue;
				foreach (Transform child in npcs[i].transform)
				{
					if (child != null && child.GetComponent<AudioSource>() != null)
						child.gameObject.SetActive(false);
				}
			}
		}
	}
	private void Update()
	{
		if (Input.GetButtonDown("Pause") || Input.GetKeyDown(KeyCode.Escape) || RaldiMobileInput.ConsumeDown("Pause"))
		{
			if (gamePaused)
			{
				UnpauseGame();
			}
			else if (!learningActive)
			{
				PauseGame();
			}
		}
		if (!gamePaused)
		{
			float targetScale = Mathf.Clamp(timerSca, 0.05f, 4f);
			if (mode == "speedshift" && learningActive)
			{
				targetScale *= 2f + Mathf.Sin(Time.unscaledTime * 3f) * 1.5f;
			}
			if (learningActive)
			{
				targetScale = 0f;
			}
			if (Time.timeScale != targetScale)
			{
				Time.timeScale = targetScale;
			}
		}
		if (!learningActive)
		{
			if (Time.timeScale != 0f)
			{
				if (Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.Q) || RaldiMobileInput.ConsumeDown("UseItem"))
				{
					UseItem();
				}
				float scroll = Input.GetAxis("Mouse ScrollWheel");
				if (scroll > 0f)
				{
					DecreaseItemSelection();
				}
				else if (scroll < 0f)
				{
					IncreaseItemSelection();
				}
				if (RaldiMobileInput.ConsumeSlot(0) || Input.GetKeyDown(KeyCode.Alpha1))
				{
					itemSelected = 0;
					UpdateItemSelection();
				}
				else if (RaldiMobileInput.ConsumeSlot(1) || Input.GetKeyDown(KeyCode.Alpha2))
				{
					itemSelected = Mathf.Min(1, item.Length - 1);
					UpdateItemSelection();
				}
				else if (RaldiMobileInput.ConsumeSlot(2) || Input.GetKeyDown(KeyCode.Alpha3))
				{
					itemSelected = Mathf.Min(2, item.Length - 1);
					UpdateItemSelection();
				}
			}
			if (screenBlindfoldUpdate())
			{
			}
		}
		else
		{
			if (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Space) || RaldiMobileInput.PrimaryClickDown())
			{
				Time.timeScale = 1f;
			}
		}
		targetSchoolColor = RenderSettings.ambientLight;
		if (mode != "pizza" && mode != "reflex" && mode != "pacman" && mode != "oppo")
		{
			RenderSettings.ambientLight = Color.Lerp(RenderSettings.ambientLight, Color.white, 0f);
		}
		if (player != null && player.gameOver)
		{
			if (mode == "endless" && notebooks > PlayerPrefs.GetInt("HighBooks", 0) && highScoreText != null && !highScoreText.activeSelf)
			{
				highScoreText.SetActive(true);
			}
			DoGameOverShit();
			return;
		}
		// Random fun settings events
		if (PlayerPrefs.GetInt("NanaMadness", 0) == 1 && nanaPeel != null)
		{
			nanaTimer -= Time.deltaTime;
			if (nanaTimer <= 0f)
			{
				Vector3 pos = playerTransform.position + playerTransform.forward * Random.Range(3f, 8f) + playerTransform.right * Random.Range(-3f, 3f);
				Object.Instantiate(nanaPeel, pos, Quaternion.identity, nanaPeelsFolder);
				nanaTimer = Random.Range(3f, 7f);
			}
		}
		if (PlayerPrefs.GetInt("ssendaManaN", 0) == 1 && leePanan != null)
		{
			ananTimer -= Time.deltaTime;
			if (ananTimer <= 0f)
			{
				Vector3 pos2 = playerTransform.position + new Vector3(Random.Range(-6f, 6f), 0f, Random.Range(-6f, 6f));
				Object.Instantiate(leePanan, pos2, Quaternion.identity, nanaPeelsFolder);
				ananTimer = Random.Range(3f, 7f);
			}
		}
		if (PlayerPrefs.GetInt("TeleportationMayhem", 0) == 1)
		{
			teleportTimer -= Time.deltaTime;
			if (teleportTimer <= 0f)
			{
				StartCoroutine(Teleporter());
				teleportTimer = Random.Range(30f, 60f);
			}
		}
		if (PlayerPrefs.GetInt("GetGummed", 0) == 1 && gum != null)
		{
			gumTimer -= Time.deltaTime;
			if (gumTimer <= 0f && wanderTarget != null)
			{
				Object.Instantiate(gum, wanderTarget.position, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), gumsFolder);
				gumTimer = Random.Range(3f, 7f);
			}
		}
		if (PlayerPrefs.GetInt("ClassicStamina", 0) == 1 && warning != null && player != null)
		{
			warning.SetActive(player.stamina < player.maxStamina * 0.5f);
		}
	}

	private bool screenBlindfoldUpdate()
	{
		if (blindfold != null && player != null)
		{
			bool show = GameController_ShouldBlindfold();
			if (blindfold.activeSelf != show)
			{
				blindfold.SetActive(show);
			}
		}
		return false;
	}

	private bool GameController_ShouldBlindfold()
	{
		return false;
	}

	private void LateUpdate()
	{
		if (raldicator != null && playerTransform != null)
		{
			raldicator.localRotation = Quaternion.Euler(0f, 0f, -playerTransform.eulerAngles.y);
		}
		if (beasticator != null && mrBeast != null)
		{
			Vector3 dir = mrBeast.transform.position - playerTransform.position;
			beasticator.localRotation = Quaternion.Euler(0f, 0f, -Mathf.Atan2(dir.x, dir.z) * 57.29578f);
		}
		if (numBallSprite != null && PlayerPrefs.GetInt("Algebralians", 0) == 1)
		{
			Vector3 p = playerTransform.position + playerTransform.forward * 2f;
			numBallSprite.transform.position = p;
			numBallSprite.transform.rotation = playerTransform.rotation;
		}
	}

	public IEnumerator EndSequence()
	{
		yield return new WaitForSeconds(1.5f);
		DoGameOverShit();
	}

	public void DoGameOverShit()
	{
		if (isLoadingScene)
		{
			return;
		}
		isLoadingScene = true;
		if (mode == "endless")
		{
			if (notebooks > PlayerPrefs.GetInt("HighBooks", 0))
			{
				PlayerPrefs.SetInt("HighBooks", notebooks);
			}
			PlayerPrefs.SetInt("CurrentBooks", notebooks);
		}
		if (ScoreManager.Instance != null)
		{
			ScoreManager.Instance.SetFinalRank(true);
		}
		PlayerPrefs.SetInt("FinalNoteboos", notebooks);
		PlayerPrefs.SetInt("FinalDots", dots);
		PlayerPrefs.Save();
		Cursor.lockState = CursorLockMode.None;
		Cursor.visible = true;
		mouseLocked = false;
		if (reticle != null) reticle.SetActive(false);
		Time.timeScale = 1f;
		UnityEngine.SceneManagement.SceneManager.LoadSceneAsync("GameOver");
	}

	public void UpdateNotebookCount()
	{
		if (notebookCount != null)
			notebookCount.text = mode == "endless" ? notebooks.ToString() : notebooks.ToString() + "/" + maxNotebooks.ToString();
		if (notebooks == maxNotebooks)
		{
			if (mode == "pacman")
			{
				if (dots == maxDots) ActivateFinaleMode();
			}
			else
			{
				ActivateFinaleMode();
			}
			if (mode != "pizza" && (mrBeast == null || !mrBeast.angry))
			{
				if (baldiScrpt != null && baldiScrpt.isActiveAndEnabled && btv != null)
				{
					if (raldi != null && raldi.isActiveAndEnabled) btv.QueueRequest(true, 0, btv.aud_BaldiFunnyRaldi);
					else btv.QueueRequest(true, 0, btv.aud_BaldiFunny);
				}
				if (raldi != null && raldi.isActiveAndEnabled && rtv != null)
					rtv.QueueRequest(true, 0, rtv.aud_BaldiFunny);
			}
		}
		bool rbp = mode != "endless" && notebooks == maxNotebooks;
		if (rbp)
		{
			UpdateExitCount();
			if (mode != "pizza" && (mrBeast == null || !mrBeast.angry))
			{
				if (mode == "bsoda" || mode == "pacman")
				{
					if (mode == "pacman" && dots == maxDots && otherMusic != null)
					{
						otherMusic.clip = aud_Pacman;
						otherMusic.Play();
					}
				}
				else if (raldi != null && raldi.isActiveAndEnabled)
				{
					StartCoroutine(SpawnSickoRaldi());
				}
				else if (otherMusic != null)
				{
					if (!jeffyActive && mode != "oppo") otherMusic.clip = aud_Escape;
					else if (mode == "oppo") otherMusic.clip = aud_OppoEscape;
					else otherMusic.clip = aud_JeffyEscape;
					if (PlayerPrefs.GetInt("LightsOut", 0) != 1 && mode != "reflex") otherMusic.Play();
				}
				if (otherMusic != null) otherMusic.loop = true;
			}
		}
		else
		{
			if (notebooksHud != null) notebooksHud.SetActive(true);
			if (exitsHud != null) exitsHud.SetActive(false);
		}
	}

	private void UpdateDotCount()
	{
		if (dotCount != null)
		{
			dotCount.text = dots + "/" + maxDots;
		}
		if (dots >= maxDots)
		{
			ActivateFinaleMode();
		}
	}

	private void UpdateExitCount()
	{
		if (notebooksHud != null) notebooksHud.SetActive(false);
		if (exitsHud != null) exitsHud.SetActive(true);
		if (notebookCount != null)
		{
			notebookCount.text = exitsReached + "/4";
		}
	}

	public void CollectNotebook()
	{
		notebooks++;
		UpdateNotebookCount();
		AudioClip clip = PlayerPrefs.GetInt("FunnyNotebookSprites", 0) == 1 && AudioClipHolder.Instance != null
			? AudioClipHolder.Instance.RandomAudioClip(true) : aud_NotebookCollect;
		if (audioDevice != null) audioDevice.PlayOneShot(clip);
		if (notebookHud != null) notebookHud.SetTrigger("speen");
		if (PlayerPrefs.GetInt("BaldRandom", 0) == 1 && AudioClipHolder.Instance != null)
		{
			if (btv != null) btv.QueueRequest(false, 0, AudioClipHolder.Instance.RandomAudioClip(true));
			if (raldi != null && raldi.isActiveAndEnabled && rtv != null)
				rtv.QueueRequest(false, 0, AudioClipHolder.Instance.RandomAudioClip(true));
		}
		if (ScoreManager.Instance != null) ScoreManager.Instance.AddScore(500, "Collected Notebook");
		if (player != null && player.maxStamina > player.stamina)
			player.SetStamina(PlayerScript.StaminaChangeMode.Set, player.maxStamina);
		if (timer != null && timer.war)
			timer.AddTime(extreme && lap < 2 ? 30f : 10f);
		if (notebooks == 1 && mode == "pizza" && extreme)
		{
			if (entrance_0 != null) entrance_0.Lower();
			if (entrance_1 != null) entrance_1.Lower();
			if (entrance_2 != null) entrance_2.Lower();
			if (entrance_3 != null) entrance_3.Lower();
		}
		if (notebooks > 1 && mode == "pizza" && extreme && timer != null && !timer.war)
		{
			timer.StartWarTimer(true);
			ActivateSpoopMode();
		}
		if (quarter != null && quarter.activeSelf != (mode != "reflex" && mode != "pacman"))
			quarter.SetActive(false);
		if (!spoopMode && PlayerPrefs.GetInt("YCTP", 0) != 1) ActivateSpoopMode();
		if (mode == "pizza" && spoopMode) GetAngry(-1f);
		if (notebooks > 2 && PlayerPrefs.GetInt("YCTP", 0) != 1 && mode != "pizza")
		{
			if (mode == "bsoda") GetAngry(extreme ? 99f : 49f);
			else GetAngry(mode != "endless" ? 1f : -1f);
		}
		if (notebooks == 1)
		{
			bool shouldQuarter = mode != "bsoda" && mode != "reflex" && mode != "pacman" && mode != "oppo" && PlayerPrefs.GetInt("MathMachines", 0) != 1;
			if (spoopMode == shouldQuarter) QuarterShit();
		}
		if (mode == "oppo")
		{
			if (notebooks == 1) { if (oppo != null) oppo.gameObject.SetActive(true); }
			else SpawnOppo();
		}
		if (mode == "oppo" && extreme) SpawnOppo();
		if (notebooks == 7)
		{
			OppoScript[] opps = Object.FindObjectsOfType<OppoScript>();
			for (int i = 0; i < opps.Length; i++)
				if (opps[i] != null && opps[i].musicSource != null) opps[i].musicSource.gameObject.SetActive(false);
		}
		if (notebooks > 2 && PlayerPrefs.GetInt("ConstantHigh", 0) == 1 && raldi != null && raldi.isActiveAndEnabled)
			raldi.Crack(true);
	}

	public void SpawnOppo()
	{
		if (oppo == null) return;
		OppoScript spawned = Object.Instantiate(oppo, oppo.transform.position, oppo.transform.rotation);
		spawned.gameObject.SetActive(true);
	}
	private IEnumerator SpawnSickoRaldi()
	{
		yield return new WaitForSeconds(1f);
		if (raldi != null)
		{
			raldi.gameObject.SetActive(true);
			raldi.ActivateSickoMode(true);
		}
	}

	public void BeatHit()
	{
	}

	public void ActivateBsodaSpoopMode()
	{
		ActivateSpoopMode();
	}

	public void CollectDot()
	{
		dots++;
		UpdateDotCount();
		if (ScoreManager.Instance != null) ScoreManager.Instance.AddScore(100, "Collected Dot");
		if (player != null) player.SetStamina(PlayerScript.StaminaChangeMode.Set, player.maxStamina);
	}

	public void LockMouse()
	{
		if (!learningActive)
		{
			Cursor.lockState = CursorLockMode.Locked;
			Cursor.visible = false;
			mouseLocked = true;
			if (reticle != null) reticle.SetActive(true);
			if (camera != null && cullingMask != 0) camera.cullingMask = cullingMask;
		}
	}

	public void UnlockMouse()
	{
		Cursor.lockState = CursorLockMode.None;
		Cursor.visible = true;
		mouseLocked = false;
		if (reticle != null) reticle.SetActive(false);
	}

	public void PauseGame()
	{
		if (learningActive || gamePaused)
		{
			return;
		}
		UnlockMouse();
		Time.timeScale = 0f;
		gamePaused = true;
		if (pauseMenu != null) pauseMenu.SetActive(true);
		if (pausedAudios != null)
		{
			pausedAudios.Clear();
			AudioSource[] sources = Object.FindObjectsOfType<AudioSource>();
			for (int i = 0; i < sources.Length; i++)
			{
				if (sources[i] != null && sources[i].isPlaying)
				{
					sources[i].Pause();
					pausedAudios.Add(sources[i]);
				}
			}
		}
	}

	public void UnpauseGame()
	{
		Time.timeScale = Mathf.Clamp(timerSca, 0.05f, 4f);
		gamePaused = false;
		if (pauseMenu != null) pauseMenu.SetActive(false);
		LockMouse();
		if (pausedAudios != null)
		{
			for (int i = 0; i < pausedAudios.Count; i++)
			{
				if (pausedAudios[i] != null)
				{
					pausedAudios[i].UnPause();
				}
			}
			pausedAudios.Clear();
		}
	}

	public void ExitGame()
	{
		Time.timeScale = 1f;
		UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
	}

	public void ActivateSpoopMode()
	{
		spoopNotebooks = notebooks;
		spoopMode = true;
		if (entrance_0 != null) entrance_0.Lower();
		if (entrance_1 != null) entrance_1.Lower();
		if (entrance_2 != null) entrance_2.Lower();
		if (entrance_3 != null) entrance_3.Lower();
		if (mode != "reflex" && mode != "pacman" && mode != "oppo")
		{
			if (baldiTutor != null) baldiTutor.SetActive(false);
			if (npcEnablerStart != null) npcEnablerStart.SetActive(false);
			if (npcEnabler != null) npcEnabler.SetActive(true);
		}
		if (aud_Hang != null && audioDevice != null) audioDevice.PlayOneShot(aud_Hang);
		if (schoolMusic != null) schoolMusic.Stop();
		if (extreme && mode == "deaf")
		{
			GameObject[] npcs = GameObject.FindGameObjectsWithTag("NPC");
			for (int i = 0; i < npcs.Length; i++)
			{
				if (npcs[i] == null) continue;
				foreach (Transform child in npcs[i].transform)
				{
					if (child != null && child.GetComponent<AudioSource>() != null)
						child.gameObject.SetActive(false);
				}
			}
		}
		if (playerTransform != null) Hear(playerTransform.position, 0f);
		if (PlayerPrefs.GetInt("RandomEvents", 0) == 1 && randomEvents != null)
			randomEvents.gameObject.SetActive(true);
		if (PlayerPrefs.GetInt("TeleportationMayhem", 0) == 1 && sg != null && itemTextures != null && itemTextures.Length > 28)
			sg.ActivateNewGauge(ConvertTextureToSprite(itemTextures[28]), teleportTimer);
		if (mode == "bsoda")
		{
			if (beatlol != null) beatlol.enabled = true;
			if (aal != null)
			{
				aal.enabled = true;
				aal.minColor = Color.white;
				aal.maxColor = Color.red;
			}
			if (otherMusic != null)
			{
				otherMusic.clip = aud_SchoolOfTerror;
				otherMusic.loop = true;
				otherMusic.Play();
			}
		}
		GetAngry(extreme ? 99f : 49f);
	}

	private void ActivateFinaleMode()
	{
		if (finaleMode)
		{
			return;
		}
		finaleMode = true;
		if (entrance_0 != null) entrance_0.Raise();
		if (entrance_1 != null) entrance_1.Raise();
		if (entrance_2 != null) entrance_2.Raise();
		if (entrance_3 != null) entrance_3.Raise();
		UpdateNotebookCount();
		if (btv != null)
		{
			btv.QueueRequest(false, 0, null);
		}
	}

	public void RespawnAllNotebooks(bool includeLastCollected)
	{
		notebooks = 0;
		dots = 0;
		UpdateNotebookCount();
		if (btv != null) btv.QueueRequest(true, 0, null);
	}

	public void GetAngry(float value)
	{
		if (!spoopMode) ActivateSpoopMode();
		if (baldiScrpt != null && baldiScrpt.isActiveAndEnabled) baldiScrpt.GetAngry(value);
		if (raldi != null && raldi.isActiveAndEnabled) raldi.GetAngry(value);
		if (dave != null && dave.isActiveAndEnabled)
		{
			dave.normSpeed += daveAngerIncrement * value;
			dave.fastSpeed += daveAngerIncrement * value;
			NavMeshAgent daveAgent = dave.GetComponent<NavMeshAgent>();
			if (daveAgent != null) daveAgent.acceleration += accelerationMod * value;
			dave.turnSpeed += value * 10f;
		}
		if (mark != null && mark.isActiveAndEnabled) mark.GetAngry(value);
		if (extreme) value *= 2f;
		if (pacman != null && pacman.isActiveAndEnabled)
		{
			NMASpeed nma = pacman.GetComponent<NMASpeed>();
			if (nma != null) nma.baseSpeed += value;
		}
	}

	public void GetTempAngry(float value)
	{
		if (!spoopMode) ActivateSpoopMode();
		if (baldiScrpt != null && baldiScrpt.isActiveAndEnabled) baldiScrpt.GetTempAngry(value);
		if (raldi != null && raldi.isActiveAndEnabled) raldi.GetTempAngry(value);
		if (mark != null && mark.isActiveAndEnabled) mark.GetTempAngry(value);
		if (dave != null && dave.isActiveAndEnabled)
		{
			dave.normSpeedTemp += daveAngerIncrement * value;
			dave.fastSpeedTemp += daveAngerIncrement * value;
			dave.accelerationTemp += accelerationMod * value;
			dave.turnSpeedTemp += value * 10f;
		}
	}

	public void Hear(Vector3 soundLocation, float priority)
	{
		if (baldiScrpt != null && baldiScrpt.isActiveAndEnabled) baldiScrpt.Hear(soundLocation, priority);
		if (raldi != null && raldi.isActiveAndEnabled) raldi.Hear(soundLocation, priority);
		if (drReflex != null && drReflex.isActiveAndEnabled)
		{
			if (!drReflex.antiHearing && (drReflex.gc == null || drReflex.gc.notebooks > 1))
			{
				bool noSquee = false;
				Collider[] hits = Physics.OverlapSphere(soundLocation, 1f, ~0);
				for (int i = 0; i < hits.Length; i++)
				{
					if (hits[i] != null && hits[i].gameObject.CompareTag("NoSqueeArea")) { noSquee = true; break; }
				}
				if (!noSquee)
				{
					if (priority < drReflex.currentPriority)
					{
						if (drReflex.Baldicator != null) drReflex.Baldicator.Play("Baldicator_Think", 0, 0f);
					}
					else
					{
						drReflex.currentPriority = priority;
						if (drReflex.Baldicator != null)
						{
							if (drReflex.chasing) drReflex.Baldicator.Play("Baldicator_Think", 0, 0f);
							else
							{
								drReflex.Baldicator.Play("Baldicator_Look", 0, 0f);
								drReflex.goingToSound = false;
							}
						}
						drReflex.locationOfSound = soundLocation;
					}
				}
			}
		}
		if (phonty != null && phonty.isActiveAndEnabled) phonty.Hear(soundLocation, priority);
		if (pacman != null && pacman.isActiveAndEnabled) pacman.Hear(soundLocation, priority);
		OppoScript[] opps = Object.FindObjectsOfType<OppoScript>();
		for (int i = 0; i < opps.Length; i++)
		{
			if (opps[i] != null) opps[i].Hear(soundLocation, priority);
		}
		if (mrBeast != null && mrBeast.isActiveAndEnabled && mrBeast.angry) mrBeast.Hear(soundLocation);
	}

	public void ActivateAntiHearing(float t)
	{
		if (baldiScrpt != null && baldiScrpt.isActiveAndEnabled) baldiScrpt.ActivateAntiHearing(t);
		if (drReflex != null && drReflex.isActiveAndEnabled)
		{
			drReflex.locationOfSound = Vector3.zero;
			drReflex.Wander();
			drReflex.antiHearingTime = t;
			drReflex.antiHearing = true;
		}
		if (pacman != null && pacman.isActiveAndEnabled) pacman.ActivateAntiHearing(t);
		if (phonty != null && phonty.isActiveAndEnabled) phonty.ActivateAntiHearing(t);
		if (raldi != null && raldi.isActiveAndEnabled) raldi.ActivateAntiHearing(t);
		if (oppo != null && oppo.isActiveAndEnabled)
		{
			OppoScript[] opps = Object.FindObjectsOfType<OppoScript>();
			for (int i = 0; i < opps.Length; i++)
				if (opps[i] != null) opps[i].ActivateAntiHearing(t);
		}
	}

	public void ActivateLearningGame()
	{
		learningActive = true;
		UnlockMouse();
		if (tutorBaldi != null) tutorBaldi.Pause();
		if (!spoopMode)
		{
			if (schoolMusic != null) schoolMusic.Stop();
			if (learnMusic != null) learnMusic.Play();
		}
		Time.timeScale = 0f;
	}

	public void DeactivateLearningGame(GameObject subject)
	{
		learningActive = false;
		if (subject != null) Object.Destroy(subject);
		LockMouse();
		if (player != null && player.stamina < player.maxStamina)
		{
			player.stamina = player.maxStamina;
		}
		if (!spoopMode)
		{
			if (schoolMusic != null) schoolMusic.Play();
			if (learnMusic != null) learnMusic.Stop();
		}
		if (tutorBaldi != null) tutorBaldi.UnPause();
		Time.timeScale = Mathf.Clamp(timerSca, 0.05f, 4f);
		CollectNotebook();
	}

	private void IncreaseItemSelection()
	{
		itemSelected++;
		if (itemSlotBgs != null && itemSlotBgs.Length > 0 && itemSelected >= itemSlotBgs.Length)
		{
			itemSelected = 0;
		}
		UpdateItemSelection();
	}

	private void DecreaseItemSelection()
	{
		itemSelected--;
		if (itemSlotBgs != null && itemSlotBgs.Length > 0 && itemSelected < 0)
		{
			itemSelected = itemSlotBgs.Length - 1;
		}
		UpdateItemSelection();
	}

	private void UpdateItemSelection()
	{
		if (itemSlotBgs != null)
		{
			for (int i = 0; i < itemSlotBgs.Length; i++)
				if (itemSlotBgs[i] != null) itemSlotBgs[i].color = (i == itemSelected) ? Color.red : Color.white;
		}
		UpdateItemName();
		if (item != null && itemSelected >= 0 && itemSelected < item.Length && item[itemSelected] == 25 && dave != null && audioDevice != null)
			audioDevice.PlayOneShot(dave.aud_PIZZA);
	}

	private Texture GetItemTextureSafe(int id)
	{
		if (itemTextures == null || itemTextures.Length == 0)
		{
			return null;
		}
		if (id < 0) id = 0;
		if (id >= itemTextures.Length) id = 0;
		return itemTextures[id];
	}

	public void CollectItem(int item_ID, bool skipItemSound = false)
	{
		if (!skipItemSound && audioDevice != null && aud_ItemPickup != null)
			audioDevice.PlayOneShot(aud_ItemPickup);
		if (cs != null && cs.isActiveAndEnabled && item_ID == 5)
		{
			cs.quarters += 1.0;
			if (cs.textMesh != null) cs.textMesh.text = cs.quarters.ToString();
			return;
		}
		int empty = -1;
		for (int i = 0; i < item.Length; i++)
		{
			if (item[i] == 0) { empty = i; break; }
		}
		int current = item[itemSelected];
		int animIndex;
		if (current != 0)
		{
			if (empty != -1)
			{
				if (itemSlotPrevious != null && itemSlotPrevious[empty] != null) itemSlotPrevious[empty].texture = itemTextures[item[empty]];
				item[empty] = item_ID;
				if (itemSlot != null && itemSlot[empty] != null) itemSlot[empty].texture = itemTextures[item_ID];
				animIndex = empty;
			}
			else
			{
				if (itemSlotPrevious != null && itemSlotPrevious[itemSelected] != null) itemSlotPrevious[itemSelected].texture = itemTextures[current];
				item[itemSelected] = item_ID;
				if (itemSlot != null && itemSlot[itemSelected] != null) itemSlot[itemSelected].texture = itemTextures[item_ID];
				animIndex = itemSelected;
			}
		}
		else
		{
			if (itemSlotPrevious != null && itemSlotPrevious[itemSelected] != null) itemSlotPrevious[itemSelected].texture = itemTextures[0];
			item[itemSelected] = item_ID;
			if (itemSlot != null && itemSlot[itemSelected] != null) itemSlot[itemSelected].texture = itemTextures[item_ID];
			animIndex = itemSelected;
		}
		if (itemSlide != null && animIndex < itemSlide.Length && itemSlide[animIndex] != null)
			itemSlide[animIndex].SetTrigger("item" + animIndex);
		if (itemSlideBack != null && animIndex < itemSlideBack.Length && itemSlideBack[animIndex] != null)
			itemSlideBack[animIndex].SetTrigger("item" + animIndex + "reverse");
		UpdateItemName();
	}

	private void UseItem()
	{
		if (item == null || itemSelected < 0 || itemSelected >= item.Length)
		{
			return;
		}
		int id = item[itemSelected];
		if (id == 0)
		{
			return;
		}
		Ray ray = Camera.main.ScreenPointToRay(new Vector3(Screen.width / 2, Screen.height / 2, 0f));
		RaycastHit hit;
		switch (id)
		{
		case 1:
			if (player != null) player.stamina = player.maxStamina * 2f;
			ResetItem();
			break;
		case 2:
			if (Physics.Raycast(ray, out hit) && hit.collider.tag == "SwingingDoor" && Vector3.Distance(playerTransform.position, hit.transform.position) <= 10f)
			{
				SwingingDoorScript sds = hit.collider.GetComponent<SwingingDoorScript>();
				if (sds != null) sds.LockDoor(15f);
				ResetItem();
			}
			break;
		case 3:
			if (Physics.Raycast(ray, out hit) && hit.collider.tag == "Door" && Vector3.Distance(playerTransform.position, hit.transform.position) <= 10f)
			{
				DoorScript ds = hit.collider.GetComponent<DoorScript>();
				if (ds != null && ds.DoorLocked)
				{
					ds.UnlockDoor();
					ds.OpenDoor();
					ResetItem();
				}
			}
			break;
		case 4:
			if (bsodaSpray != null)
			{
				Object.Instantiate(bsodaSpray, playerTransform.position, cameraTransform.rotation);
			}
			ResetItem();
			if (player != null) player.ResetGuilt("drink", 1f, 1f);
			if (audioDevice != null && aud_Soda != null) audioDevice.PlayOneShot(aud_Soda);
			break;
		case 5:
			if (Physics.Raycast(ray, out hit) && Vector3.Distance(playerTransform.position, hit.transform.position) <= 10f)
			{
				if (hit.collider.name == "BSODAMachine")
				{
					ResetItem();
					CollectItem(4);
					if (audioDevice != null && aud_CoinDrop != null) audioDevice.PlayOneShot(aud_CoinDrop);
				}
				else if (hit.collider.name == "ZestyMachine")
				{
					ResetItem();
					CollectItem(1);
					if (audioDevice != null && aud_CoinDrop != null) audioDevice.PlayOneShot(aud_CoinDrop);
				}
				else if (hit.collider.name == "PayPhone")
				{
					TapePlayerScript tps = hit.collider.GetComponent<TapePlayerScript>();
					if (tps != null) tps.Play();
					ResetItem();
					if (audioDevice != null && aud_CoinDrop != null) audioDevice.PlayOneShot(aud_CoinDrop);
				}
			}
			break;
		case 6:
			if (Physics.Raycast(ray, out hit) && hit.collider.name == "TapePlayer" && Vector3.Distance(playerTransform.position, hit.transform.position) <= 10f)
			{
				TapePlayerScript tps2 = hit.collider.GetComponent<TapePlayerScript>();
				if (tps2 != null) tps2.Play();
				ResetItem();
			}
			break;
		case 7:
			if (alarmClock != null)
			{
				GameObject clockObj = Object.Instantiate(alarmClock, playerTransform.position, cameraTransform.rotation);
				clockObj.SendMessage("Use", player, SendMessageOptions.DontRequireReceiver);
				ResetItem();
			}
			break;
		case 8:
			if (Physics.Raycast(ray, out hit) && hit.collider.tag == "Door" && Vector3.Distance(playerTransform.position, hit.transform.position) <= 10f)
			{
				DoorScript ds2 = hit.collider.GetComponent<DoorScript>();
				if (ds2 != null) ds2.LockDoor(60f);
				ResetItem();
				if (audioDevice != null && aud_Spray != null) audioDevice.PlayOneShot(aud_Spray);
			}
			break;
		case 9:
			if (player != null && player.jumpRope)
			{
				player.DeactivateJumpRope();
				if (playtimeScript != null) playtimeScript.Disappoint();
				ResetItem();
			}
			else if (Physics.Raycast(ray, out hit) && hit.collider.name == "1st Prize")
			{
				if (firstPrizeScript != null) firstPrizeScript.GoCrazy();
				ResetItem();
			}
			break;
		case 10:
			if (player != null) player.ActivateBoots();
			ResetItem();
			break;
		case 11:
			if (chalkBomb != null)
			{
				Object.Instantiate(chalkBomb, playerTransform.position, cameraTransform.rotation);
			}
			ResetItem();
			break;
		case 12:
			if (dietBsodaSpray != null)
			{
				Object.Instantiate(dietBsodaSpray, playerTransform.position, cameraTransform.rotation);
			}
			ResetItem();
			break;
		case 13:
			if (audioDevice != null && aud_PriWhistle != null) audioDevice.PlayOneShot(aud_PriWhistle);
			if (principal != null)
			{
				PrincipalScript ps2 = principal.GetComponent<PrincipalScript>();
				if (ps2 != null) ps2.Come();
			}
			ResetItem();
			break;
		case 14:
			if (player != null) player.SetStamina(PlayerScript.StaminaChangeMode.Set, player.maxStamina);
			if (baldiScrpt != null && baldiScrpt.isActiveAndEnabled) baldiScrpt.GetTempAngry(-0.5f);
			ResetItem();
			break;
		case 15:
			break;
		case 16:
			if (audioDevice != null && aud_GiftUnwrap != null) audioDevice.PlayOneShot(aud_GiftUnwrap);
			int randomGift = GetRandomItemID();
			ResetItem();
			CollectItem(randomGift);
			break;
		case 17:
			if (evilBsodaSpray != null)
			{
				Object.Instantiate(evilBsodaSpray, playerTransform.position, cameraTransform.rotation);
			}
			ResetItem();
			break;
		case 18:
			if (grassBlock != null)
			{
				StartCoroutine(MoveGrassBlockAfterDelay(grassBlock, playerTransform.position + playerTransform.forward * 2f, 0f));
			}
			ResetItem();
			break;
		case 19:
			if (audioDevice != null && aud_ChipCrunch != null)
			{
				audioDevice.PlayOneShot(aud_ChipCrunch);
				if (sm != null) sm.Add2DSubtitle("*CRUNCH*", aud_ChipCrunch.length, Color.yellow);
			}
			if (player != null) player.stamina = player.maxStamina * 2f;
			if (principal != null)
			{
				PrincipalScript ps3 = principal.GetComponent<PrincipalScript>();
				if (ps3 != null)
				{
					ps3.GiveDetention(playerTransform);
					principal.SetActive(false);
				}
			}
			ResetItem();
			break;
		case 20:
			ResetItem();
			if (baldiBall != null)
			{
				Object.Instantiate(baldiBall, playerTransform.position, cameraTransform.rotation);
			}
			break;
		case 21:
			ResetItem();
			if (raldi != null && raldi.isActiveAndEnabled)
			{
				raldi.Crack(true);
			}
			break;
		case 22:
			StartCoroutine(Teleporter());
			ResetItem();
			break;
		case 23:
			ResetItem();
			if (player != null) player.guilt = 0f;
			if (principal != null) principal.SetActive(false);
			break;
		case 24:
			if (Physics.Raycast(ray, out hit) && hit.collider.tag == "Door" && Vector3.Distance(playerTransform.position, hit.transform.position) <= 10f)
			{
				DoorScript ds3 = hit.collider.GetComponent<DoorScript>();
				if (ds3 != null) ds3.UnlockDoor();
				ResetItem();
			}
			break;
		case 25:
			if (player != null)
			{
				player.stamina = player.maxStamina * 2f;
				player.ResetGuilt("food", 1f, 1f);
			}
			if (dave != null) dave.MakeAngrier(-0.5f, -0.5f, 0f, 0f);
			ResetItem();
			break;
		case 26:
			if (btv != null) btv.QueueRequest(false, 0, aud_Wilhelm);
			if (audioDevice != null && aud_Fart != null) audioDevice.PlayOneShot(aud_Fart);
			ResetItem();
			break;
		case 27:
			ResetItem();
			StartCoroutine(ActivateSunGlasses());
			break;
		case 28:
			StartCoroutine(Teleporter());
			ResetItem();
			break;
		case 29:
			if (orangeSodaSpray != null)
			{
				Object.Instantiate(orangeSodaSpray, playerTransform.position, cameraTransform.rotation);
			}
			ResetItem();
			if (audioDevice != null && aud_Soda != null) audioDevice.PlayOneShot(aud_Soda);
			break;
		case 30:
			if (fourSpray != null)
			{
				Object.Instantiate(fourSpray, playerTransform.position, cameraTransform.rotation);
			}
			ResetItem();
			if (audioDevice != null && aud_Soda != null) audioDevice.PlayOneShot(aud_Soda);
			break;
		case 31:
		case 33:
			if (player != null)
			{
				Object.Instantiate(gum, playerTransform.position, Quaternion.identity);
			}
			ResetItem();
			break;
		case 32:
			ResetItem();
			CollectItem(5);
			break;
		case 34:
			if (player != null)
			{
				player.gummed = true;
			}
			ResetItem();
			break;
		default:
			ResetItem();
			break;
		}
	}

	private IEnumerator ActivateSunGlasses()
	{
		sunGlassesActive = true;
		if (sunGlasses != null) sunGlasses.SetBool("On", true);
		float t = 15f;
		while (t > 0f)
		{
			t -= Time.deltaTime;
			yield return null;
		}
		sunGlassesActive = false;
		if (sunGlasses != null) sunGlasses.SetBool("On", false);
	}

	private IEnumerator MoveGrassBlockAfterDelay(GameObject grassBlock, Vector3 targetPosition, float delay)
	{
		yield return new WaitForSeconds(delay);
		if (grassBlock != null)
		{
			grassBlock.transform.position = targetPosition;
			if (audioDevice != null && aud_GrassPlace != null) audioDevice.PlayOneShot(aud_GrassPlace);
		}
	}

	public void ResetItem()
	{
		if (PlayerPrefs.GetInt("InfiniteItems", 0) != 1)
		{
			if (itemSlotPrevious != null && itemSlotPrevious[itemSelected] != null) itemSlotPrevious[itemSelected].texture = itemTextures[item[itemSelected]];
			item[itemSelected] = 0;
			if (itemSlot != null && itemSlot[itemSelected] != null) itemSlot[itemSelected].texture = itemTextures[0];
			if (itemSlide != null && itemSlide[itemSelected] != null) itemSlide[itemSelected].SetTrigger("item" + itemSelected);
			if (itemSlideBack != null && itemSlideBack[itemSelected] != null) itemSlideBack[itemSelected].SetTrigger("item" + itemSelected + "reverse");
			UpdateItemName();
		}
		if (ScoreManager.Instance != null) ScoreManager.Instance.AddScore(100, "Used Item");
	}

	public void SwapItem(int from, int to)
	{
		if (itemSlotPrevious != null && itemSlotPrevious[itemSelected] != null) itemSlotPrevious[itemSelected].texture = itemTextures[item[from]];
		item[itemSelected] = to;
		if (itemSlot != null && itemSlot[itemSelected] != null) itemSlot[itemSelected].texture = itemTextures[to];
		if (itemSlide != null && itemSlide[itemSelected] != null) itemSlide[itemSelected].SetTrigger("item" + itemSelected);
		if (itemSlideBack != null && itemSlideBack[itemSelected] != null) itemSlideBack[itemSelected].SetTrigger("item" + itemSelected + "reverse");
		UpdateItemName();
		if (ScoreManager.Instance != null) ScoreManager.Instance.AddScore(100, "Used Item");
	}

	public void LoseItem(int id, bool getItemManual = false)
	{
		if (PlayerPrefs.GetInt("InfiniteItems", 0) == 1) return;
		if (itemSlotPrevious != null && itemSlotPrevious[id] != null) itemSlotPrevious[id].texture = itemTextures[item[id]];
		item[id] = 0;
		if (itemSlot != null && itemSlot[id] != null) itemSlot[id].texture = itemTextures[0];
		if (itemSlideBack != null && itemSlideBack[id] != null) itemSlideBack[id].SetTrigger("item" + id + "reverse");
		UpdateItemName();
	}

	private void UpdateItemName()
	{
		string text = itemNames[item[itemSelected]];
		if (text == null) text = "If you see this, you've encountered an error.";
		itemText.text = text;
	}

	public void ExitReached()
	{
		exitsReached++;
		UpdateExitCount();
		if (ScoreManager.Instance != null) ScoreManager.Instance.AddScore(2000, "Reached Exit");
		if (exitsReached == 1)
		{
			if (otherMusic != null)
			{
				otherMusic.Stop();
				otherMusic.clip = aud_2ndExitIntro;
				otherMusic.loop = false;
				otherMusic.Play();
				StartCoroutine(PlayLoopAfterIntro(aud_2ndExitLoop));
			}
		}
		else if (exitsReached == 2)
		{
			if (otherMusic != null)
			{
				otherMusic.Stop();
				otherMusic.clip = aud_3rdExitIntro;
				otherMusic.loop = false;
				otherMusic.Play();
				StartCoroutine(PlayLoopAfterIntro(aud_3rdExitLoop));
			}
		}
		else if (exitsReached >= 3)
		{
			if (audioDevice != null)
			{
				audioDevice.Stop();
				audioDevice.clip = aud_EscapeAI;
				audioDevice.loop = true;
				audioDevice.Play();
			}
		}
	}

	private void RemoveAllLights()
	{
		Light[] lights = Object.FindObjectsOfType<Light>();
		for (int i = 0; i < lights.Length; i++)
		{
			if (lights[i] != null && lights[i].gameObject != player.gameObject)
			{
				lights[i].enabled = false;
			}
		}
	}

	private IEnumerator TransitionAmbientColor(Color targetColor, int steps)
	{
		Color start = RenderSettings.ambientLight;
		for (int i = 1; i <= steps; i++)
		{
			RenderSettings.ambientLight = Color.Lerp(start, targetColor, (float)i / steps);
			yield return null;
		}
	}

	private IEnumerator PlayLoopAfterIntro(AudioClip loopClip)
	{
		if (loopClip == null || otherMusic == null) yield break;
		float introLen = otherMusic.clip != null ? otherMusic.clip.length : 0f;
		while (otherMusic != null && otherMusic.isPlaying && otherMusic.clip != null && otherMusic.clip.length > loopClip.length)
		{
			yield return null;
		}
		if (otherMusic != null)
		{
			otherMusic.clip = loopClip;
			otherMusic.loop = true;
			otherMusic.Play();
		}
	}

	public void DespawnCrafters()
	{
		if (crafters != null) crafters.SetActive(false);
	}

	public void Fliparoo()
	{
		if (player != null)
		{
			player.height = 6f;
			player.fliparoo = 180f;
			player.flipaturn = -1f;
		}
		CameraScript cam = Camera.main != null ? Camera.main.GetComponent<CameraScript>() : null;
		if (cam != null) cam.offset = new Vector3(0f, -1f, 0f);
	}

	public int GetRandomItemID()
	{
		if (weights == null || weights.Length == 0)
		{
			return Random.Range(1, 15);
		}
		float total = 0f;
		for (int i = 0; i < weights.Length; i++)
		{
			if (!IsExcluded(i)) total += weights[i];
		}
		if (total <= 0f)
		{
			return 1;
		}
		float pick = Random.Range(0f, total);
		float acc = 0f;
		for (int j = 0; j < weights.Length; j++)
		{
			if (!IsExcluded(j))
			{
				acc += weights[j];
				if (pick <= acc)
				{
					return j;
				}
			}
		}
		return 1;
	}

	private bool IsExcluded(int i)
	{
		if (i == 21 && PlayerPrefs.GetInt("Raldi", 0) != 1) return true;
		if (i == 25 && PlayerPrefs.GetInt("Dave", 0) != 1) return true;
		return false;
	}

	private IEnumerator Teleporter()
	{
		if (teleporting) yield break;
		teleporting = true;
		int teleports = Random.Range(12, 16);
		float baseTime = 0.2f;
		float currentTime = baseTime;
		for (int i = 0; i < teleports; i++)
		{
			currentTime -= Time.deltaTime;
			if (currentTime <= 0f)
			{
				Teleport();
				baseTime *= 1.1f;
				currentTime = baseTime;
			}
			yield return null;
		}
		teleporting = false;
	}

	private void Teleport()
	{
		if (wanderer == null || player == null) return;
		wanderer.GetNewTargetAll();
		if (wanderTarget != null)
		{
			player.transform.position = wanderTarget.position + Vector3.up * player.height;
		}
		if (audioDevice != null && aud_Teleport != null)
		{
			audioDevice.PlayOneShot(aud_Teleport);
		}
		if (sm != null && aud_Teleport != null)
		{
			sm.Add2DSubtitle("*Teleport*", aud_Teleport.length, Color.magenta);
		}
	}

	public IEnumerator TeleporterNPC(NavMeshAgent npc)
	{
		yield return TeleporterCore(npc);
	}

	private IEnumerator TeleporterCore(NavMeshAgent npc)
	{
		if (npc == null) yield break;
		for (int i = 0; i < 3; i++)
		{
			if (wanderTarget != null && npc != null)
			{
				npc.Warp(wanderTarget.position);
				TeleportNPC(npc);
			}
			yield return new WaitForSeconds(0.5f);
		}
	}

	private void TeleportNPC(NavMeshAgent npc)
	{
		if (npc == null) return;
		AudioSource src = npc.GetComponent<AudioSource>();
		if (src != null && aud_Teleport != null)
		{
			src.PlayOneShot(aud_Teleport);
		}
	}

	public Sprite GetCharacterSprite(string npc)
	{
		if (characterSpriteMap != null && characterSpriteMap.ContainsKey(npc))
		{
			return characterSpriteMap[npc];
		}
		return null;
	}

	public static Sprite ConvertTextureToSprite(Texture texture)
	{
		if (texture == null) return null;
		return Sprite.Create((Texture2D)texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f));
	}

	public void QuarterShit()
	{
		if ((hb == null || !hb.isActiveAndEnabled) && (hr == null || !hr.isActiveAndEnabled)) return;
		if (quarter != null) quarter.SetActive(true);
		if (hb != null && hb.isActiveAndEnabled)
		{
			if (hb.audioDevice != null) hb.audioDevice.Stop();
			if (hb.queue != null) hb.queue.ClearAudioQueue();
			hb.DoQuarterLecture();
		}
		if (hr != null && hr.isActiveAndEnabled)
		{
			if (hr.audioDevice != null) hr.audioDevice.Stop();
			if (sm != null) sm.RemoveSubtitle("Ah-rah, dee Soo-guh-goo-gee-goo-gee Goo-guh fli-goo gee-goo Guh fli-goo, ga-goo-buh-dee Ooh, guh-goo-bee Ooh-guh-guh-bee-guh-guh-bee Fli-goo gee-goo A-fliguh woo-wa mama Lucifer!");
			if (hr.caption != null) hr.caption.SetActive(false);
			if (schoolMusic != null) schoolMusic.UnPause();
		}
		if (hd != null && hd.isActiveAndEnabled)
		{
			if (hd.audioDevice != null) hd.audioDevice.Stop();
			if (hd.queue != null) hd.queue.ClearAudioQueue();
			hd.DoQuarterLecture();
		}
		if (hm != null && hm.isActiveAndEnabled)
		{
			if (hm.audioDevice != null) hm.audioDevice.Stop();
			if (hm.queue != null) hm.queue.ClearAudioQueue();
			hm.IsGoingToDoSomethingImportant();
		}
	}
}

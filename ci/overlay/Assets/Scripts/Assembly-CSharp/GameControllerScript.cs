using System;
using System.Collections;
using System.Collections.Generic;
using DaldisHouseUD;
using DG.Tweening;
using ControlFreak2;
using FluidMidi;
using GameJolt.API;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameControllerScript : MonoBehaviour
{
	public float time;

	private InputManager _input;

	private float startTime;

	private AudioSource[] sources;

	private SongPlayer[] midiSources;

	private MeshRenderer[] meshes;

	private List<MeshRenderer> walls;

	private List<Material> ogwall;

	private List<MeshRenderer> floors;

	private DiscordController discord;

	[HideInInspector]
	public CameraScript cs;

	[Header("Item stuff")]
	public ItemType[] item;

	public RawImage[] itemSlot;

	public ItemType[] itemTypes;

	public GameObject[] items;

	public int itemSelected;

	[Header("UI")]
	public TMP_Text notebookCount;

	public TMP_Text itemText;

	public TMP_Text Timer;

	public Image Knockout;

	[Header("Characters")]
	public GameObject[] characters;

	public GameObject baldiTutor;

	[Header("Prefabs/GameObjects/Transforms")]
	public RectTransform itemSelect;

	public RectTransform[] itemBoxes;

	public GameObject pauseMenu;

	public GameObject objectasks;

	public GameObject retryMenu;

	public GameObject[] antiPrimeObjects;

	public GameObject highScoreText;

	public GameObject reticle;

	public GameObject randomEvents;

	public GameObject secretBlockers;

	public GameObject[] notebookPickups;

	public GameObject quarter;

	public GameObject startCam;

	public GameObject DaldiHead;

	public Transform playerTransform;

	public Transform cameraTransform;

	public GameObject bobm;

	public GameObject bsodaSpray;

	public GameObject alarmClock;

	public GameObject ShootEffect;

	public GameObject ExplosionPrefab;

	[Header("Timers")]
	public float gameOverDelay;

	private float AutoSaveDelay;

	[Header("Audio")]
	public AudioSource schoolMusic;

	public AudioSource learnMusic;

	public AudioSource endlessMusic;

	public AudioSource primeAmbience;

	public AudioSource tutorBaldi;

	public AudioSource audioDevice;

	public AudioClip aud_Soda;

	public AudioClip aud_Spray;

	public AudioClip aud_buzz;

	public AudioClip mus_burningTrumpets;

	public AudioClip aud_Switch;

	public AudioClip aud_shotgunShoot;

	public AudioClip aud_FlintlockCock;

	public AudioClip aud_FlintlockShoot;

	public AudioClip aud_kick;

	public AudioClip aud_scream;

	public AudioClip aud_deahtScream;

	public AudioClip aud_portalSound;

	public AudioClip aud_eat;

	public AudioClip aud_gulp;

	public AudioClip aud_warpWhistle;

	public AudioClip aud_snatch;

	public AudioClip aud_objectaskJingle;

	public AudioClip aud_juiceJingle;

	public AudioClip aud_AllNotebooks;

	[Header("Skyboxes")]
	public Material blackSky;

	public Material fireSky;

	public Material primeSky;

	public Material normalSky;

	public Material escapeSky;

	public Material SunRise;

	[Header("Game Settings")]
	public string mode;

	public int modeID;

	public Vector3 InstaStartPos;

	private Vector3 lap1Pos;

	public int lap;

	public float pickupDistance;

	public float itemSelectHeight;

	private int[] itemSelectOffset;

	public int notebooks;

	public int maxNotebooks;

	public int failedNotebooks;

	public int exitsReached;

	public bool UnlockYellowDoors;

	public bool infUse;

	public bool gamePaused;

	public bool learningActive;

	public bool spoopMode;

	public bool finaleMode;

	public bool debugMode;

	public bool mouseLocked;

	public bool adBlocked;

	public bool StopSoundsWhenPaused;

	public bool canPause;

	private bool isSchool;

	public bool bossStart;

	private int cullingMask;

	public bool god;

	[Header("Mode Elements")]
	public GameObject PartyAdders;

	public GameObject PartyRemovers;

	public GameObject[] DaldiTuter;

	public NotebookScript[] notebookScripts;

	[Header("NEEDED BC I COULDNT USE ITEM TEXTURES OK")]
	public Sprite bsodaSprite;

	public Sprite coinSprite;

	public Sprite PresantItemSprite;

	public Material randomItemMachine;

	[Header("Other Scripts")]
	public EndlessController endlessing;

	public StatusEffectDisplayScript statuses;

	public DaldiPrimeBossFightController bc;

	public EscapeManager em;

	public HudElementController hud;

	public transitionScript ts;

	public UpgradeMenuScript upg;

	public AILocationSelectorScript wanderer;

	public moneyManager mm;

	public PlaytimeScript playtimeScript;

	public FirstPrizeScript firstPrizeScript;

	public BaldiScript baldiScrpt;

	public CursorControllerScript cursorController;

	public PlayerScript player;

	public SkyEffects skyEffects;

	public Animator bookIconAnimator;

	public Camera camera;

	public EntranceScript entrance_0;

	public EntranceScript entrance_1;

	public EntranceScript entrance_2;

	public EntranceScript entrance_3;

	[Header("markiplier")]
	public bool killing;

	public float killingTime;

	[SerializeField]
	[Header("Instanced shit")]
	private GameObject instancedPickup;

	[SerializeField]
	private Transform itemPickupPos;

	[HideInInspector]
	public List<Coroutine> killedNpcs;

	private static ItemType CloneItem(ItemType src)
	{
		if (src == null)
		{
			return null;
		}
		return new ItemType
		{
			ID = src.ID,
			name = src.name,
			texture = src.texture,
			sprite = src.sprite,
			value = src.value,
			Uses = src.Uses,
			ShowUses = src.ShowUses
		};
	}

	private void Start()
	{
		if (startCam != null)
		{
			startCam.SetActive(true);
		}
		_input = FindObjectOfType<InputManager>();
		isSchool = SceneManager.GetActiveScene().name == "School";
		discord = DiscordController.current;
		items = GameObject.FindGameObjectsWithTag("Item");
		sources = FindObjectsOfType<AudioSource>();
		notebookScripts = FindObjectsOfType<NotebookScript>();
		midiSources = FindObjectsOfType<SongPlayer>();
		meshes = FindObjectsOfType<MeshRenderer>();
		if (walls == null)
		{
			walls = new List<MeshRenderer>();
		}
		if (ogwall == null)
		{
			ogwall = new List<Material>();
		}
		if (floors == null)
		{
			floors = new List<MeshRenderer>();
		}
		if (meshes != null)
		{
			foreach (MeshRenderer mesh in meshes)
			{
				if (mesh == null)
				{
					continue;
				}
				string meshName = mesh.gameObject.name;
				if (meshName.StartsWith("Floor") || meshName.StartsWith("Ceiling"))
				{
					floors.Add(mesh);
				}
				if (meshName.StartsWith("Wall"))
				{
					walls.Add(mesh);
					ogwall.Add(mesh.material);
				}
			}
		}
		SaveLoadSystem sls = FindObjectOfType<SaveLoadSystem>();
		if (sls != null && sls.Data != null)
		{
			startTime = sls.Data.time;
		}
		if (camera != null)
		{
			cullingMask = camera.cullingMask;
		}
		audioDevice = GetComponent<AudioSource>();
		mode = PlayerPrefs.GetString("CurrentMode");
		CheckMode();
		if (!learningActive)
		{
			if (cursorController != null)
			{
				cursorController.LockCursor();
			}
			mouseLocked = true;
			if (reticle != null)
			{
				reticle.SetActive(true);
			}
		}
		UpdateNotebookCount();
		itemSelected = 0;
		gameOverDelay = 0.5f;
		cs = FindObjectOfType<CameraScript>();
		if (cs != null)
		{
			cameraTransform = cs.transform;
		}
		UpdateItemSelection();
		UpdateDiscord();
		StartCoroutine(DoFunnyCamera());
		if (!spoopMode && mode != "Prime")
		{
			if (schoolMusic != null)
			{
				schoolMusic.Play();
			}
			if (learnMusic != null)
			{
				learnMusic.Stop();
			}
		}
	}

	[ContextMenu("Set")]
	public void set()
	{
		if (item == null || itemTypes == null || itemTypes.Length == 0)
		{
			return;
		}
		for (int i = 0; i < item.Length; i++)
		{
			item[i] = CloneItem(itemTypes[0]);
		}
	}

	public void SelectItemSlot(int index)
	{
		if (index < 0 || index > 4)
		{
			return;
		}
		if (item != null && index >= item.Length)
		{
			return;
		}
		itemSelected = index;
		UpdateItemSelection();
	}

	private IEnumerator DoFunnyCamera()
	{
		if (player != null && player.playerVCam != null)
		{
			player.playerVCam.enabled = false;
			if (startCam != null)
			{
				startCam.SetActive(true);
				startCam.transform.position = player.playerVCam.transform.position;
			}
			yield return null;
			if (startCam != null)
			{
				startCam.SetActive(false);
			}
			player.playerVCam.enabled = true;
		}
	}

	private void DisableEndlessMode()
	{
		if (endlessing == null)
		{
			return;
		}
		endlessing.endlessActive = false;
		if (endlessing.endlessHud != null) endlessing.endlessHud.SetActive(false);
		if (endlessing.HudCharacters != null) endlessing.HudCharacters.SetActive(false);
		if (endlessing.endlessMusic != null && endlessing.endlessMusic.isPlaying) endlessing.endlessMusic.Stop();
		endlessing.enabled = false;
	}

	private void CheckMode()
	{
		modeID = 0;
		if (!isSchool)
		{
			return;
		}
		if (string.IsNullOrEmpty(mode) || mode == "Story")
		{
			if (string.IsNullOrEmpty(mode))
			{
				mode = "Story";
				PlayerPrefs.SetString("CurrentMode", "Story");
			}
			if (baldiScrpt != null)
			{
				baldiScrpt.endless = false;
			}
			DisableEndlessMode();
			return;
		}
		if (mode == "endless")
		{
			DisableEndlessMode();
			if (baldiScrpt != null)
			{
				baldiScrpt.endless = true;
			}
			return;
		}
		if (mode == "Endless")
		{
			if (playtimeScript != null)
			{
				playtimeScript.CanThrow = true;
			}
			if (endlessing != null)
			{
				endlessing.enabled = true;
				endlessing.StartEndless();
			}
			if (secretBlockers != null)
			{
				secretBlockers.SetActive(true);
			}
			return;
		}
		DisableEndlessMode();
		if (mode != "Prime")
		{
			return;
		}
		modeID = 3;
		if (primeAmbience != null)
		{
			primeAmbience.Play();
		}
		if (DaldiTuter != null && DaldiTuter.Length > 0 && DaldiTuter[0] != null)
		{
			DaldiTuter[0].SetActive(false);
		}
		if (PlayerPrefs.GetInt("Restart") == 0 && DaldiTuter != null && DaldiTuter.Length > 1 && DaldiTuter[1] != null)
		{
			DaldiTuter[1].SetActive(true);
		}
		if (secretBlockers != null)
		{
			secretBlockers.SetActive(true);
		}
		if (antiPrimeObjects != null)
		{
			foreach (GameObject antiPrimeObject in antiPrimeObjects)
			{
				if (antiPrimeObject != null)
				{
					antiPrimeObject.SetActive(false);
				}
			}
		}
		if (baldiScrpt != null)
		{
			baldiScrpt.prime = true;
			Transform child = baldiScrpt.transform.GetChild(0);
			if (child != null)
			{
				Billboard billboard = child.GetComponent<Billboard>();
				if (billboard != null)
				{
					billboard.enabled = false;
				}
				child.gameObject.AddComponent<Billboard_real>();
				Light light = child.gameObject.AddComponent<Light>();
				light.range = 500f;
				light.color = Color.cyan;
				light.intensity = 80f;
			}
		}
		if (learnMusic != null)
		{
			learnMusic.Stop();
		}
		if (skyEffects != null)
		{
			skyEffects.SkyboxSpinSpeed = 0f;
		}
		RenderSettings.ambientLight = new Color(0.5f, 0.5f, 0.5f, 1f);
		RenderSettings.skybox = blackSky;
		if (items != null && itemTypes != null)
		{
			foreach (GameObject itemObject in items)
			{
				if (itemObject == null)
				{
					continue;
				}
				PickupScript pickup = itemObject.GetComponent<PickupScript>();
				SpriteRenderer spriteRenderer = itemObject.GetComponent<SpriteRenderer>();
				if (pickup == null || pickup.thisItem == null)
				{
					continue;
				}
				int itemId = pickup.thisItem.ID;
				if (itemId == 9 || itemId == 3 || itemId == 10 || itemId == 23)
				{
					if (itemTypes.Length > 5)
					{
						pickup.thisItem = itemTypes[5];
						if (spriteRenderer != null)
						{
							spriteRenderer.sprite = coinSprite;
							spriteRenderer.transform.localScale = Vector3.one;
						}
					}
				}
				else if (itemId == 14 || itemId == 16)
				{
					if (itemTypes.Length > 4)
					{
						pickup.thisItem = itemTypes[4];
						if (spriteRenderer != null)
						{
							spriteRenderer.sprite = bsodaSprite;
							spriteRenderer.transform.localScale = Vector3.one;
						}
					}
				}
			}
		}
	}

	private void Update()
	{
		if (Timer != null)
		{
			Timer.text = string.Format("{0:D2}:{1:D2}", TimeSpan.FromSeconds(time).Minutes, TimeSpan.FromSeconds(time).Seconds);
		}
		time += Time.deltaTime;
		if (AutoSaveDelay <= 0f)
		{
			AutoSaveDelay = 10f;
			SaveGeneralStuff();
			UpdateDiscord();
		}
		else
		{
			AutoSaveDelay -= Time.unscaledDeltaTime;
		}
		if (learningActive)
		{
			if (Time.timeScale != 0f)
			{
				Time.timeScale = 0f;
			}
		}
		else
		{
			if (canPause && _input != null && _input.GetActionDown("Pause"))
			{
				if (!isSchool || (objectasks != null && !objectasks.activeInHierarchy))
				{
					if (gamePaused)
					{
						UnpauseGame(pauseMenu);
					}
					else
					{
						PauseGame(pauseMenu);
					}
				}
			}
			if (!gamePaused && Time.timeScale != 1f)
			{
				Time.timeScale = 1f;
			}
			if (_input != null && _input.GetActionDown("UseItem") && Time.timeScale != 0f)
			{
				UseItem();
			}
			float scroll = CF2Input.GetAxis("Mouse ScrollWheel") * 10f;
			int scrollSteps = (int)(-Mathf.Round(scroll));
			if (scrollSteps != 0)
			{
				ChangeItemSelection(scrollSteps);
			}
			if (Time.timeScale != 0f && _input != null)
			{
				for (int i = 0; i <= 4; i++)
				{
					if (_input.GetSlotDown(i))
					{
						itemSelected = i;
						UpdateItemSelection();
					}
				}
			}
			if (_input != null && _input.GetActionDown("Drop"))
			{
				if (item != null && itemSelected >= 0 && itemSelected < item.Length && item[itemSelected] != null && item[itemSelected].ID != 0 && itemTypes != null && itemTypes.Length > itemSelected && itemTypes[itemSelected] != null)
				{
					if (instancedPickup != null && itemPickupPos != null && camera != null)
					{
						GameObject pickupObject = Instantiate(instancedPickup, itemPickupPos.position, camera.transform.rotation, transform);
						pickupObject.name = "Pickup_" + itemTypes[itemSelected].name;
						PickupScript pickupScript = pickupObject.GetComponent<PickupScript>();
						if (pickupScript != null)
						{
							pickupScript.thisItem = item[itemSelected];
						}
						SpriteRenderer renderer = pickupObject.GetComponent<SpriteRenderer>();
						if (renderer != null)
						{
							renderer.sprite = itemTypes[itemSelected].sprite;
						}
						Vector3 dropPos = pickupObject.transform.position;
						dropPos.y = 4f;
						pickupObject.transform.position = dropPos;
						pickupObject.SetActive(true);
					}
					if (item[itemSelected].ID == 18 && player != null && player.placeableBlockage != null)
					{
						player.placeableBlockage.enabled = false;
					}
					if (itemTypes.Length > 0)
					{
						item[itemSelected] = itemTypes[0];
						if (itemSlot != null && itemSelected < itemSlot.Length && itemSlot[itemSelected] != null && itemTypes[0] != null)
						{
							itemSlot[itemSelected].texture = itemTypes[0].texture;
						}
					}
					UpdateItemName();
				}
			}
		}
		if (player != null && player.gameOver)
		{
			if (gameOverDelay == 0.5f && audioDevice != null)
			{
				audioDevice.PlayOneShot(aud_deahtScream);
			}
			learningActive = true;
			gameOverDelay -= Time.unscaledDeltaTime * 0.25f;
			player.height -= Time.unscaledDeltaTime * 7f;
			player.height = Mathf.Clamp(player.height, -0.5f, 10f);
			if (bc != null && bc.bossMusic != null)
			{
				bc.bossMusic.Tempo = 0.001f;
			}
			if (gameOverDelay <= 0f && retryMenu != null && !retryMenu.activeInHierarchy)
			{
				retryMenu.SetActive(true);
				learningActive = true;
				PauseMusic();
				AudioSource retryAudio = retryMenu.GetComponent<AudioSource>();
				if (retryAudio != null)
				{
					retryAudio.UnPause();
				}
				if (cursorController != null)
				{
					cursorController.UnlockCursor();
				}
				mouseLocked = false;
				if (reticle != null)
				{
					reticle.SetActive(false);
				}
				if (mode == "Endless")
				{
					SaveLoadSystem sls = FindObjectOfType<SaveLoadSystem>();
					if (sls != null && sls.Data != null && notebooks > sls.Data.EndlessHighScore)
					{
						sls.Data.EndlessHighScore = notebooks;
						Scores.Add(notebooks, notebooks + " notebooks", 0xE7A18, "", null);
					}
				}
			}
		}
		if (killingTime > 0f)
		{
			if (killing)
			{
				killingTime -= Time.deltaTime;
			}
		}
		else if (killing)
		{
			if (player != null)
			{
				player.hurt(3);
			}
			killing = false;
		}
	}

	public void SaveGeneralStuff()
	{
		SaveLoadSystem sls = FindObjectOfType<SaveLoadSystem>();
		if (sls != null && sls.Data != null)
		{
			sls.Data.time = startTime + time;
			sls.Save("Save", true);
		}
	}

	public void toggleGameboy()
	{
		UnityEvent unityEvent = new UnityEvent();
		if (gamePaused)
		{
			if (!learningActive)
			{
				if (cursorController != null)
				{
					cursorController.LockCursor();
				}
				mouseLocked = true;
				if (reticle != null)
				{
					reticle.SetActive(true);
				}
			}
			canPause = true;
			unityEvent.AddListener(delegate
			{
				UnpauseGame(objectasks);
			});
			if (ts != null)
			{
				StartCoroutine(ts.screenWipe(unityEvent));
			}
		}
		else
		{
			Time.timeScale = 0f;
			gamePaused = true;
			unityEvent.AddListener(delegate
			{
				PauseGame(objectasks);
			});
			if (ts != null)
			{
				StartCoroutine(ts.screenWipe(unityEvent));
			}
			canPause = false;
		}
	}

	public void UpdateNotebookCount()
	{
		if (notebookCount == null)
		{
			return;
		}
		if (mode == "Endless" || mode == "endless")
		{
			notebookCount.text = notebooks.ToString();
		}
		else
		{
			notebookCount.text = notebooks.ToString() + "/" + maxNotebooks.ToString();
		}
	}

	public void CollectNotebook()
	{
		notebooks++;
		if ((mode == "endless" || mode == "Endless") && notebooks % 6 == 0 && mm != null)
		{
			mm.giveMon(1f);
		}
		if (baldiScrpt != null)
		{
			baldiScrpt.GetAngry(mode == "Prime" ? 2f : 1.2f);
		}
		if (player != null)
		{
			if (player.stamina < 100f)
			{
				player.stamina = 100f;
			}
			if (notebooks == 1 && !spoopMode)
			{
				if (mode != "Prime" && quarter != null)
				{
					quarter.SetActive(true);
				}
			}
			else if (notebooks == 2 && !spoopMode)
			{
				ActivateSpoopMode();
			}
		}
		if (notebooks == maxNotebooks)
		{
			if (mode != "Endless" && mode != "endless")
			{
				ActivateFinaleMode();
				if (mode != "Prime" && audioDevice != null)
				{
					audioDevice.PlayOneShot(aud_AllNotebooks, 0.8f);
				}
			}
			else if (mode == "Endless" && endlessing != null)
			{
				endlessing.TheCycleContinues();
			}
		}
		UpdateNotebookCount();
	}

	public void LockMouse()
	{
		if (learningActive)
		{
			return;
		}
		if (cursorController != null)
		{
			cursorController.LockCursor();
		}
		mouseLocked = true;
		if (reticle != null)
		{
			reticle.SetActive(true);
		}
	}

	public void UnlockMouse()
	{
		if (cursorController != null)
		{
			cursorController.UnlockCursor();
		}
		mouseLocked = false;
		if (reticle != null)
		{
			reticle.SetActive(false);
		}
	}

	public void ExitGame()
	{
		SaveGeneralStuff();
		learningActive = false;
		Time.timeScale = 1f;
		SceneManager.LoadScene("MainMenu");
	}

	public void PauseGame(GameObject menu)
	{
		if (learningActive)
		{
			return;
		}
		if (menu == null)
		{
			return;
		}
		menu.SetActive(true);
		if (cursorController != null)
		{
			cursorController.UnlockCursor();
		}
		if (reticle != null)
		{
			reticle.SetActive(false);
		}
		mouseLocked = false;
		Time.timeScale = 0f;
		gamePaused = true;
		PauseMusic();
		AudioSource[] menuSources = menu.GetComponentsInChildren<AudioSource>();
		if (menuSources != null)
		{
			foreach (AudioSource menuSource in menuSources)
			{
				if (menuSource != null)
				{
					menuSource.UnPause();
				}
			}
		}
	}

	public void UnpauseGame(GameObject menu)
	{
		Time.timeScale = 1f;
		gamePaused = false;
		if (menu != null)
		{
			menu.SetActive(false);
		}
		if (!learningActive)
		{
			if (cursorController != null)
			{
				cursorController.LockCursor();
			}
			mouseLocked = true;
			if (reticle != null)
			{
				reticle.SetActive(true);
			}
		}
		if (StopSoundsWhenPaused)
		{
			UnpauseMusic();
		}
	}

	public void PauseMusic()
	{
		if (!StopSoundsWhenPaused)
		{
			return;
		}
		if (sources != null)
		{
			foreach (AudioSource source in sources)
			{
				if (source != null)
				{
					source.Pause();
				}
			}
		}
		if (midiSources != null)
		{
			foreach (SongPlayer songPlayer in midiSources)
			{
				if (songPlayer != null)
				{
					songPlayer.Pause();
				}
			}
		}
	}

	public void UnpauseMusic()
	{
		if (!StopSoundsWhenPaused)
		{
			return;
		}
		if (sources != null)
		{
			foreach (AudioSource source in sources)
			{
				if (source != null)
				{
					source.UnPause();
				}
			}
		}
		if (midiSources != null)
		{
			foreach (SongPlayer songPlayer in midiSources)
			{
				if (songPlayer != null)
				{
					songPlayer.Resume();
				}
			}
		}
	}

	public void ActivateSpoopMode()
	{
		spoopMode = true;
		UnlockYellowDoors = true;
		LowerAllEntrances();
		if (learnMusic != null)
		{
			learnMusic.Stop();
		}
		if (schoolMusic != null)
		{
			schoolMusic.Stop();
		}
		if (baldiTutor != null)
		{
			baldiTutor.SetActive(false);
		}
		if (mode != "Endless" && mode != "Prime" && characters != null)
		{
			foreach (GameObject character in characters)
			{
				if (character != null)
				{
					character.SetActive(true);
				}
			}
		}
	}

	public void ActivateFinaleMode()
	{
		if (playerTransform != null)
		{
			lap1Pos = playerTransform.position;
		}
		finaleMode = true;
		EntranceScript[] entrances = new EntranceScript[] { entrance_0, entrance_1, entrance_2, entrance_3 };
		foreach (EntranceScript entrance in entrances)
		{
			if (entrance == null)
			{
				continue;
			}
			if (entrance.block != null)
			{
				entrance.block.SetActive(false);
			}
			if (entrance.ExitOnlyThings != null)
			{
				entrance.ExitOnlyThings.SetActive(true);
			}
		}
		exitsReached = 0;
		if (secretBlockers != null)
		{
			secretBlockers.SetActive(true);
		}
		if (player != null && player.stamina < 100f)
		{
			player.stamina = 100f;
		}
		if (mode != "Prime")
		{
			if (hud != null && hud.escapeHud != null)
			{
				hud.escapeHud.SetActive(true);
			}
			if (em != null)
			{
				em.ActivateEscape();
			}
			if (cs != null)
			{
				cs.ShakeAmount = 0.25f;
			}
		}
		if (bookIconAnimator != null)
		{
			bookIconAnimator.SetBool("doorg", true);
		}
		if (notebookCount != null)
		{
			notebookCount.text = exitsReached + "/4";
		}
	}

	public void nextLap()
	{
		lap++;
		if (playerTransform != null)
		{
			playerTransform.position = lap1Pos;
		}
		ExtraFuctions.screenFlash(2f, null);
		if (em == null)
		{
			return;
		}
		if (em.takeFlag == null)
		{
			return;
		}
		em.takeFlag.playableAsset = lap == 2 ? em.take3 : em.take2;
		em.takeFlag.Play();
		em.takeFlag.gameObject.SetActive(false);
		em.takeFlag.gameObject.SetActive(true);
		if (audioDevice != null)
		{
			audioDevice.PlayOneShot(aud_portalSound);
		}
		ActivateFinaleMode();
		if (lap == 3 && DaldiHead != null)
		{
			DaldiHead.SetActive(true);
		}
	}

	public void GetAngry(float value)
	{
		if (!spoopMode)
		{
			ActivateSpoopMode();
		}
		if (baldiScrpt != null)
		{
			baldiScrpt.GetAngry(value);
		}
	}

	private void ChangeItemSelection(int add)
	{
		float value = itemSelected + add;
		value = Mathf.Clamp(value - 5f * Mathf.Floor(value / 5f), 0f, 5f);
		itemSelected = (int)value;
		if (add != 0)
		{
			UpdateItemSelection();
		}
	}

	private void UpdateItemSelection()
	{
		if (itemBoxes == null || itemBoxes.Length == 0)
		{
			UpdateItemName();
			return;
		}
		if (itemSelected < 0 || itemSelected >= itemBoxes.Length)
		{
			return;
		}
		for (int i = 0; i < itemBoxes.Length; i++)
		{
			if (i >= itemBoxes.Length)
			{
				break;
			}
			RectTransform box = itemBoxes[i];
			if (box == null)
			{
				continue;
			}
			bool selected = box == itemBoxes[itemSelected];
			Vector2 size = selected ? new Vector2(43f, 43f) : new Vector2(32f, 32f);
			box.sizeDelta = size;
		}
		UpdateItemName();
	}

	public void CollectItem(int item_ID)
	{
		if (itemTypes == null || item_ID < 0 || item_ID >= itemTypes.Length)
		{
			return;
		}
		ItemType newItem = itemTypes[item_ID];
		if (newItem == null || item == null)
		{
			return;
		}
		int slot = -1;
		for (int i = 0; i < 5; i++)
		{
			if (i >= item.Length)
			{
				break;
			}
			if (item[i] != null && item[i].ID == 0)
			{
				slot = i;
				break;
			}
		}
		if (slot == -1)
		{
			slot = itemSelected;
		}
		if (slot < 0 || slot >= item.Length)
		{
			return;
		}
		item[slot] = newItem;
		if (itemSlot != null && slot < itemSlot.Length && itemSlot[slot] != null)
		{
			itemSlot[slot].texture = newItem.texture;
		}
		UpdateItemName();
	}

	public void CollectItem(ItemType iterm)
	{
		if (iterm == null || item == null)
		{
			return;
		}
		int slot = -1;
		for (int i = 0; i < 5; i++)
		{
			if (i >= item.Length)
			{
				break;
			}
			if (item[i] != null && item[i].ID == 0)
			{
				slot = i;
				break;
			}
		}
		if (slot == -1)
		{
			slot = itemSelected;
		}
		if (slot < 0 || slot >= item.Length)
		{
			return;
		}
		item[slot] = iterm;
		if (itemSlot != null && slot < itemSlot.Length && itemSlot[slot] != null)
		{
			itemSlot[slot].texture = iterm.texture;
		}
		UpdateItemName();
	}

	private void UseItem()
	{
		if (item == null || itemSelected < 0 || itemSelected >= item.Length)
		{
			return;
		}
		ItemType selectedItem = item[itemSelected];
		if (selectedItem == null || selectedItem.ID == 0)
		{
			return;
		}
		Camera mainCamera = Camera.main;
		Ray centerRay = default(Ray);
		if (mainCamera != null)
		{
			centerRay = mainCamera.ScreenPointToRay(new Vector3(Screen.width / 2f, Screen.height / 2f, 0f));
		}
		RaycastHit hit;
		switch (selectedItem.ID)
		{
		case 1:
			if (player != null)
			{
				player.stamina = player.maxStamina * 2f;
				if (audioDevice != null)
				{
					audioDevice.PlayOneShot(aud_eat);
				}
				ResetItem();
			}
			break;
		case 2:
			if (mainCamera != null && Physics.Raycast(centerRay, out hit) && hit.collider != null && hit.collider.tag == "SwingingDoor" && playerTransform != null && Vector3.Distance(playerTransform.position, hit.transform.position) <= 10f)
			{
				SwingingDoorScript swingingDoor = hit.collider.gameObject.GetComponent<SwingingDoorScript>();
				if (swingingDoor != null)
				{
					swingingDoor.LockDoor(15f);
					ResetItem();
				}
			}
			break;
		case 3:
			if (mainCamera != null && Physics.Raycast(centerRay, out hit) && hit.collider != null && hit.collider.tag == "Door" && playerTransform != null && Vector3.Distance(playerTransform.position, hit.transform.position) <= 10f)
			{
				DoorScript door = hit.collider.gameObject.GetComponent<DoorScript>();
				if (door != null && door.DoorLocked)
				{
					door.UnlockDoor();
					door.OpenDoor();
					ResetItem();
				}
			}
			break;
		case 4:
			if (bsodaSpray != null && playerTransform != null && cameraTransform != null)
			{
				Instantiate(bsodaSpray, playerTransform.position, cameraTransform.rotation);
				ResetItem();
				if (player != null)
				{
					player.ResetGuilt("drink", 1f);
				}
				if (audioDevice != null)
				{
					audioDevice.PlayOneShot(aud_Soda);
				}
				if (hud != null)
				{
					hud.Active(3, 0.3f);
				}
			}
			break;
		case 5:
			if (mm != null)
			{
				mm.giveMon(1f);
				ResetItem();
			}
			break;
		case 6:
			if (mainCamera != null && Physics.Raycast(centerRay, out hit) && hit.collider != null && hit.collider.name == "TapePlayer" && playerTransform != null && Vector3.Distance(playerTransform.position, hit.transform.position) <= 10f)
			{
				TapePlayerScript tapePlayer = hit.collider.gameObject.GetComponent<TapePlayerScript>();
				if (tapePlayer != null)
				{
					tapePlayer.Play();
					ResetItem();
				}
			}
			break;
		case 7:
			if (alarmClock != null && playerTransform != null && cameraTransform != null)
			{
				GameObject alarmObject = Instantiate(alarmClock, playerTransform.position, cameraTransform.rotation);
				AlarmClockScript alarm = alarmObject.GetComponent<AlarmClockScript>();
				if (alarm != null)
				{
					alarm.baldi = baldiScrpt;
				}
				ResetItem();
			}
			break;
		case 8:
			if (mainCamera != null && Physics.Raycast(centerRay, out hit) && hit.collider != null && hit.collider.tag == "Door" && playerTransform != null && Vector3.Distance(playerTransform.position, hit.transform.position) <= 10f)
			{
				DoorScript silenceDoor = hit.collider.gameObject.GetComponent<DoorScript>();
				if (silenceDoor != null)
				{
					silenceDoor.SilenceDoor();
					ResetItem();
					if (audioDevice != null)
					{
						audioDevice.PlayOneShot(aud_Spray);
					}
				}
			}
			break;
		case 9:
			if (player == null)
			{
				break;
			}
			if (player.jumpRope)
			{
				player.DeactivateJumpRope();
				if (playtimeScript != null)
				{
					playtimeScript.Disappoint();
				}
			}
			else
			{
				if (mainCamera == null || !Physics.Raycast(centerRay, out hit) || hit.collider == null || hit.collider.name != "Ralsei")
				{
					break;
				}
				if (firstPrizeScript != null)
				{
					firstPrizeScript.crazyTime = 15f;
					SaveLoadSystem sls = FindObjectOfType<SaveLoadSystem>();
					if (sls != null && sls.Data != null && sls.Data.GotGameboy && sls.Data.objectasks != null && sls.Data.objectasks.Length > 3 && !sls.Data.objectasks[3])
					{
						if (audioDevice != null)
						{
							audioDevice.PlayOneShot(aud_objectaskJingle);
						}
						sls.Data.objectasks[3] = true;
						sls.Save("Save", true);
					}
				}
			}
			if (audioDevice != null)
			{
				audioDevice.PlayOneShot(aud_shotgunShoot);
			}
			if (hud != null)
			{
				hud.Active(1, 0.3f);
			}
			ResetItem();
			break;
		case 10:
			if (player != null)
			{
				player.ActivateBoots();
			}
			if (statuses != null)
			{
				statuses.ApplyStatus("Unpushable", 15f);
			}
			ResetItem();
			break;
		case 11:
			if (bobm != null && playerTransform != null && cameraTransform != null)
			{
				Instantiate(bobm, playerTransform.position, cameraTransform.rotation);
			}
			if (audioDevice != null)
			{
				audioDevice.PlayOneShot(aud_kick);
			}
			if (hud != null)
			{
				hud.Active(0, 0.3f);
			}
			if (cs != null)
			{
				cs.TempShakeAmount = 0.5f;
			}
			ResetItem();
			break;
		case 12:
			if (audioDevice != null)
			{
				audioDevice.PlayOneShot(aud_scream);
			}
			if (player != null)
			{
				player.ChargeTime = 1.5f;
			}
			if (statuses != null)
			{
				statuses.ApplyStatus("Speed X", 1.5f);
			}
			ResetItem();
			break;
		case 13:
			if (player != null)
			{
				player.heal(1);
				player.invinceFrames = 1f;
				player.UsedTheThrophyItem = true;
			}
			if (statuses != null)
			{
				statuses.ApplyStatus("Invincibility", 1f);
			}
			if (audioDevice != null)
			{
				audioDevice.PlayOneShot(aud_gulp);
			}
			ResetItem();
			break;
		case 14:
			if (player != null)
			{
				player.hurt(3);
			}
			Trophies.TryUnlock(0x3CD8B);
			ResetItem();
			break;
		case 15:
			if (mainCamera != null && Physics.Raycast(centerRay, out hit) && hit.collider != null)
			{
				WinderScript winder = hit.collider.gameObject.GetComponent<WinderScript>();
				if (winder != null && !winder.boken && playerTransform != null && Vector3.Distance(playerTransform.position, hit.transform.position) <= 10f)
				{
					winder.boke(true);
					if (cs != null)
					{
						cs.TempShakeAmount = 0.5f;
					}
					if (hud != null)
					{
						hud.Active(4, 0.3f);
					}
					ResetItem();
				}
			}
			break;
		case 16:
		case 19:
		case 20:
			break;
		case 17:
			if (gamePaused)
			{
				break;
			}
			Time.timeScale = 0f;
			gamePaused = true;
			if (ts != null)
			{
				UnityEvent fadeEvent = new UnityEvent();
				fadeEvent.AddListener(WarpWhistleFunc);
				StartCoroutine(ts.screenFade(fadeEvent));
			}
			if (audioDevice != null)
			{
				audioDevice.PlayOneShot(aud_warpWhistle);
			}
			ResetItem();
			break;
		case 18:
			if (gamePaused)
			{
				break;
			}
			if (player != null && player.placeableBlockage != null)
			{
				player.placeableBlockage.PlaceWall();
			}
			ResetItem();
			break;
		case 21:
			if (statuses != null)
			{
				statuses.ApplyStatus("Invinciblity", 15f);
			}
			break;
		case 22:
			StartCoroutine(ChanceGunShoot());
			ResetItem();
			break;
		case 23:
			if (statuses != null)
			{
				statuses.ApplyStatus("Ad Blocked", 20f);
			}
			StartCoroutine(adBlockedOrWhatever());
			ResetItem();
			break;
		}
	}

	public IEnumerator adBlockedOrWhatever()
	{
		adBlocked = true;
		yield return new WaitForSeconds(20f);
		adBlocked = false;
	}

	public IEnumerator ChanceGunShoot()
	{
		if (player != null)
		{
			player.SpeedMultiplier = 0.2f;
		}
		if (audioDevice != null)
		{
			audioDevice.PlayOneShot(aud_FlintlockCock);
		}
		float cockTime = (aud_FlintlockCock != null ? aud_FlintlockCock.length : 0f) + 1f;
		yield return new WaitForSeconds(cockTime);
		int roll = UnityEngine.Random.Range(0, 4);
		int kills = 0;
		if (roll == 3)
		{
			if (ExplosionPrefab != null && playerTransform != null)
			{
				Instantiate(ExplosionPrefab, playerTransform.position, Quaternion.identity);
			}
		}
		else
		{
			if (audioDevice != null)
			{
				audioDevice.PlayOneShot(aud_FlintlockShoot);
			}
			if (cs != null)
			{
				cs.TempShakeAmount = 0.5f;
			}
			if (playerTransform != null)
			{
				RaycastHit[] hits = Physics.RaycastAll(playerTransform.position, playerTransform.forward, 500f);
				LineRenderer line = ShootEffect != null ? ShootEffect.GetComponent<LineRenderer>() : null;
				if (line != null)
				{
					line.SetPosition(0, playerTransform.position);
					if (hits.Length > 0)
					{
						line.SetPosition(1, hits[0].point);
					}
				}
				foreach (RaycastHit hit in hits)
				{
					if (hit.transform != null && hit.transform.CompareTag("NPC"))
					{
						if (ExplosionPrefab != null)
						{
							Instantiate(ExplosionPrefab, hit.transform.position, Quaternion.identity);
						}
						kills++;
					}
				}
				if (kills >= 3)
				{
					Trophies.TryUnlock(0x4224D);
				}
			}
		}
		if (player != null)
		{
			player.SpeedMultiplier = 1f;
		}
		if (kills > 0 && Knockout != null)
		{
			Knockout.gameObject.SetActive(true);
			Knockout.fillAmount = 0f;
			Knockout.fillAmount = 1f;
			yield return new WaitForSeconds(1.75f);
			Knockout.gameObject.SetActive(false);
		}
	}

	public void WarpWhistleFunc()
	{
		if (wanderer != null)
		{
			wanderer.GetNewTarget();
			if (playerTransform != null)
			{
				playerTransform.position = wanderer.transform.position;
			}
		}
		gamePaused = false;
		Time.timeScale = 1f;
	}

	private void ResetItem()
	{
		if (infUse)
		{
			return;
		}
		if (item == null || itemSelected < 0 || itemSelected >= item.Length)
		{
			return;
		}
		ItemType selectedItem = item[itemSelected];
		if (selectedItem == null)
		{
			return;
		}
		selectedItem.Uses -= 1f;
		if (selectedItem.Uses <= 0f)
		{
			if (selectedItem.ID == 18 && player != null && player.placeableBlockage != null)
			{
				player.placeableBlockage.enabled = false;
			}
			if (itemTypes != null && itemTypes.Length > 0 && itemTypes[0] != null)
			{
				item[itemSelected] = itemTypes[0];
				if (itemSlot != null && itemSelected < itemSlot.Length && itemSlot[itemSelected] != null)
				{
					itemSlot[itemSelected].texture = itemTypes[0].texture;
				}
			}
			UpdateItemName();
		}
	}

	public void LoseItem(int id)
	{
		if (item == null || id < 0 || id >= item.Length)
		{
			return;
		}
		ItemType lostItem = item[id];
		if (lostItem == null)
		{
			return;
		}
		if (lostItem.ID == 18 && player != null && player.placeableBlockage != null)
		{
			player.placeableBlockage.enabled = false;
		}
		if (itemTypes == null || itemTypes.Length == 0 || itemTypes[0] == null)
		{
			return;
		}
		item[id] = itemTypes[0];
		if (itemSlot != null && id < itemSlot.Length && itemSlot[id] != null)
		{
			itemSlot[id].texture = itemTypes[0].texture;
		}
		UpdateItemName();
	}

	private void UpdateItemName()
	{
		if (item != null && itemSelected >= 0 && itemSelected < item.Length)
		{
			ItemType selectedItem = item[itemSelected];
			if (selectedItem != null)
			{
				if (player != null && player.placeableBlockage != null)
				{
					player.placeableBlockage.enabled = selectedItem.ID == 18;
				}
				if (selectedItem.ID == 14 && audioDevice != null)
				{
					audioDevice.PlayOneShot(aud_juiceJingle);
				}
				if (itemText != null)
				{
					itemText.text = selectedItem.name;
					if (selectedItem.ShowUses)
					{
						itemText.text = itemText.text + "(" + selectedItem.Uses.ToString() + ")";
					}
				}
			}
		}
	}

	public void ExitReached()
	{
		exitsReached++;
		if (notebookCount != null)
		{
			notebookCount.text = exitsReached + "/4";
		}
		if (audioDevice != null)
		{
			audioDevice.PlayOneShot(aud_Switch, 0.8f);
		}
	}

	public void Fliparoo()
	{
		if (player != null)
		{
			player.height = 6f;
			player.fliparoo = 180f;
			player.flipaturn = -1f;
		}
		if (cs != null)
		{
			cs.offset = new Vector3(0f, -1f, 0f);
		}
	}

	public IEnumerator killNPC(GameObject npc, GameObject grave = null)
	{
		if (mode == "Prime")
		{
			yield break;
		}
		if (npc != null)
		{
			npc.SetActive(false);
		}
		yield return new WaitForSeconds(10f);
		if (grave != null)
		{
			UnityEngine.Object.Destroy(grave);
		}
		if (npc != null)
		{
			npc.SetActive(true);
		}
	}

	public void unlockTask(int value)
	{
		SaveLoadSystem sls = FindObjectOfType<SaveLoadSystem>();
		if (sls != null && sls.Data != null && sls.Data.GotGameboy && sls.Data.objectasks != null && value >= 0 && value < sls.Data.objectasks.Length && !sls.Data.objectasks[value])
		{
			if (audioDevice != null)
			{
				audioDevice.PlayOneShot(aud_objectaskJingle);
			}
			sls.Data.objectasks[value] = true;
			sls.Save("Save", true);
		}
	}

	public void UpdateDiscord()
	{
		if (!isSchool)
		{
			return;
		}
		string largeText = mode + " Mode";
		string details = !finaleMode ? (notebooks + "/12 Notebooks!") : (exitsReached + "/4 Exits!");
		if (lap > 1)
		{
			details = "TAKE " + lap + " " + details;
		}
		if (mode == "Story")
		{
			largeText = "Story Mode";
		}
		else if (mode == "Custom")
		{
			largeText = "Custom Night";
		}
		else if (mode == "Endless")
		{
			details = notebooks + " Notebooks!";
		}
		else if (mode == "Jazz")
		{
			SaveLoadSystem sls = FindObjectOfType<SaveLoadSystem>();
			if (sls != null && sls.Data != null)
			{
				details = notebooks + " Notebooks! " + sls.Data.coins + " Coins!";
			}
		}
		else if (mode == "Prime")
		{
			if (bc != null && bc.inFight)
			{
				details = bc.BossHealth + " Health Left!";
				if (bc.BossHealth > 20)
				{
					details = "Start the fucking fight already!";
				}
			}
		}
		else
		{
			largeText = "Nothing";
		}
		if (gamePaused)
		{
			details = "Paused";
		}
		if (discord != null)
		{
			discord.UpdateStatus(details, "", mode.ToLower() + "_discord", largeText);
		}
	}

	public void LowerAllEntrances()
	{
		EntranceScript[] entrances = new EntranceScript[] { entrance_0, entrance_1, entrance_2, entrance_3 };
		foreach (EntranceScript entrance in entrances)
		{
			if (entrance == null)
			{
				continue;
			}
			if (entrance.block != null)
			{
				entrance.block.SetActive(true);
			}
			if (entrance.ExitOnlyThings != null)
			{
				entrance.ExitOnlyThings.SetActive(false);
			}
			if (finaleMode && entrance.wall != null)
			{
				entrance.wall.material = entrance.map;
			}
		}
	}

	public void RaiseAllEntrances()
	{
		EntranceScript[] entrances = new EntranceScript[] { entrance_0, entrance_1, entrance_2, entrance_3 };
		foreach (EntranceScript entrance in entrances)
		{
			if (entrance == null)
			{
				continue;
			}
			if (entrance.block != null)
			{
				entrance.block.SetActive(false);
			}
			if (entrance.ExitOnlyThings != null)
			{
				entrance.ExitOnlyThings.SetActive(true);
			}
		}
	}

	public void PrimeSkip()
	{
		exitsReached = 4;
		LowerAllEntrances();
		if (baldiScrpt != null)
		{
			baldiScrpt.Start();
		}
		if (player != null)
		{
			player.ChangePosition(-35f, 4f, 327f);
		}
		if (bc != null)
		{
			if (bc.dal != null && bc.dal.sprite != null)
			{
				bc.dal.sprite.transform.localScale = Vector3.one;
			}
			bc.PreBossStart(0);
		}
	}
}

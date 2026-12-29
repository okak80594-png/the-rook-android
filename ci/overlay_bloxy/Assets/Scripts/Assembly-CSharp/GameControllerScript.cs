using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameControllerScript : MonoBehaviour
{
	private BloxyInputManager BIM;
	public float SkyboxSpinSpeed;
	public CursorControllerScript cursorController;
	public PlayerScript player;
	public Transform playerTransform;
	public Transform cameraTransform;
	public GameObject hand;
	public Camera camera;
	private int cullingMask;
	public EntranceScript[] Entrances;
	public NotebookScript[] NotebooksObj;
	public PickupScript[] ItemsObj;
	public GameObject baldiTutor;
	public GameObject[] LappingPeoples;
	public GameObject baldi;
	public GameObject bloxyb;
	public BaldiScript baldiScrpt;
	public NormalBaldiScript BaldiBScript;
	public GameObject principal;
	public GameObject crafters;
	public GameObject playtime;
	public PlaytimeScript playtimeScript;
	public GameObject gottaSweep;
	public GameObject bully;
	public GameObject firstPrize;
	public GameObject TestEnemy;
	public FirstPrizeScript firstPrizeScript;
	public AudioClip aud_Prize;
	public AudioClip aud_PrizeMobile;
	public AudioClip aud_AllNotebooks;
	public AudioClip aud_Soda;
	public AudioClip aud_lock;
	public AudioClip aud_insert;
	public AudioClip aud_eat;
	public AudioClip aud_Spray;
	public AudioClip aud_buzz;
	public AudioClip aud_Hang;
	public AudioClip aud_MachineQuiet;
	public AudioClip aud_MachineStart;
	public AudioClip aud_MachineRev;
	public AudioClip aud_MachineLoop;
	public AudioClip aud_Switch;
	public AudioClip aud_Laugh;
	public AudioClip aud_Lap1Loop;
	public AudioClip aud_Notebook_Hard_Start;
	public AudioClip aud_Notebook_Hard_Loop;
	public AudioClip aud_Lap3Lunatic;
	public AudioClip aud_Lap4Lunatic;
	public AudioClip aud_Lap6Loop;
	public AudioClip aud_Lap1Hurry;
	public AudioClip aud_yld_start;
	public AudioClip aud_yld_loop;
	public AudioClip lapinsideme;
	public AudioClip Blox_HellIntro;
	public AudioClip[] aud_LapMusics;
	public AudioClip[] aud_NotebookMusics;
	public AudioClip[] aud_BossMusics;
	public AudioSource tutorBaldi;
	private AudioSource audioDevice;
	public AudioSource schoolMusic;
	public AudioSource learnMusic;
	private AudioSource[] audioSources;
	public int ID;
	public string mode = "";
	public int notebooksBeforeStart = 2;
	public int notebooks;
	public int failedNotebooks;
	public int maxNotebooks = 7;
	public string notebookName = "Notebooks";
	public bool NoExits;
	public bool UnlockYellowDoors;
	public bool spoopMode;
	public bool finaleMode;
	public bool debugMode;
	public bool mouseLocked;
	public int exitsReached;
	private int OgMaxNotebooks;
	public int Lap = 0;
	public float MaxLap = 5f;
	public int StoredLap;
	public bool IncreaseWarTimerNotebook;
	public Vector3 Spawn;
	public int itemSelected;
	public int[] item = new int[3];
	public RawImage[] itemSlot;
	private string[] itemNames;
	public TMP_Text itemText;
	public Object[] items;
	public Texture[] itemTextures;
	public Sprite[] itemSprites;
	public GameObject bsodaSpray;
	public GameObject alarmClock;
	public GameObject quarter;
	public TMP_Text notebookCount;
	public TMP_Text lapCount;
	public TMP_Text titleText;
	public TMP_Text channelText;
	public YouTubeThumbnailLoader VideoGrabber;
	public Sprite[] Number;
	public Image LapNumber;
	public Image LapText;
	public GameObject LappingMenu;
	public GameObject MusicInfo;
	public GameObject LapFlag;
	public GameObject LapingTime;
	public GameObject LappingIntro;
	public GameObject pauseMenu;
	public GameObject highScoreText;
	public GameObject warning;
	public GameObject reticle;
	public GameObject DebugText;
	public RectTransform itemSelect;
	public RectTransform boots;
	private int[] itemSelectOffset;
	public bool gamePaused;
	public bool learningActive;
	private float gameOverDelay;
	public EscapeController EC;
	public GameObject Timer;
	public GameObject pickup;
	public Transform pickupParent;
	public int health;
	public GameObject Ceilings;
	public GameObject EntranceCutscene;
	public GameObject CosmicCloneMan;
	public GameObject SecondaryBoss;
	public AudioClip[] WarPhases;
	private Vector3 ogBloxyPos;
	private bool modifierSettedUp;
	public bool gameOver;
	private bool initialized;
	private bool lapCompleting;
	private bool exitsOpen;
	private GUIStyle overlayTitle;
	private GUIStyle overlayButton;
	private GUIStyle hintStyle;

	public static GameControllerScript Instance { get; private set; }

	private void Awake()
	{
		Instance = this;
	}

	private void Start()
	{
		Instance = this;
		Time.timeScale = 1f;
		AudioListener.pause = false;
		if (player == null) player = FindObjectOfType<PlayerScript>();
		if (playerTransform == null && player != null) playerTransform = player.transform;
		if (camera == null) camera = Camera.main;
		if (cameraTransform == null && camera != null) cameraTransform = camera.transform;
		if (cursorController == null) cursorController = FindObjectOfType<CursorControllerScript>();
		if (baldiScrpt == null && baldi != null) baldiScrpt = baldi.GetComponent<BaldiScript>();
		if (BaldiBScript == null && bloxyb != null) BaldiBScript = bloxyb.GetComponent<NormalBaldiScript>();
		if (BaldiBScript == null && baldi != null) BaldiBScript = baldi.GetComponent<NormalBaldiScript>();
		if (playtimeScript == null && playtime != null) playtimeScript = playtime.GetComponent<PlaytimeScript>();
		if (firstPrizeScript == null && firstPrize != null) firstPrizeScript = firstPrize.GetComponent<FirstPrizeScript>();
		if (item == null || item.Length < 3) item = new int[3];
		for (int i = 0; i < item.Length; i++) if (item[i] < 0) item[i] = 0;
		if (maxNotebooks <= 0) maxNotebooks = 7;
		OgMaxNotebooks = maxNotebooks;
		if (Lap < 0) Lap = 0;
		notebooks = 0;
		failedNotebooks = 0;
		exitsReached = 0;
		itemSelected = 0;
		gameOver = false;
		gamePaused = false;
		learningActive = false;
		RemoveLearningGame();
		if (Spawn == Vector3.zero && playerTransform != null) Spawn = playerTransform.position;
		itemNames = new string[] { "Nothing", "Zesty Bar", "Yellow Door Lock", "Key", "BSODA", "Quarter", "Tape", "Alarm Clock", "WD-NoSquee", "Safety Scissors", "Boots" };
		BIM = BloxyInputManager.Instance;
		if (player != null)
		{
			player.gc = this;
			if (player.GameOver != null) player.GameOver.SetActive(false);
			Transform handT = null;
			if (hand != null) handT = hand.transform;
			player.stamina = player.maxStamina;
			player.CanJump = true;
		}
		FixFadeOverlay();
		if (LappingMenu != null) LappingMenu.SetActive(false);
		if (pauseMenu != null) pauseMenu.SetActive(false);
		if (warning != null) warning.SetActive(false);
		if (reticle != null) reticle.SetActive(true);
		// Keep TutorBaldi active so its intro voice (Blox_LappingSchool.ogg)
		// plays; its renderer is disabled and it has no visible child sprites.
		EnsureTutor();
		EnsureNavMesh();
		ActivateChaser();
		foreach (EntranceScript e in Entrances ?? new EntranceScript[0])
		{
			if (e != null) { e.gc = this; e.Raise(); }
		}
		foreach (ExitTriggerScript et in FindObjectsOfType<ExitTriggerScript>(true))
		{
			if (et != null && et.gc == null) et.gc = this;
		}
		foreach (NearExitTriggerScript net in FindObjectsOfType<NearExitTriggerScript>(true))
		{
			if (net != null && net.gc == null) net.gc = this;
		}
		exitsOpen = false;
		PlayerPrefs.SetString("bloxy_scene", SceneManager.GetActiveScene().name);
		foreach (NotebookScript n in NotebooksObj ?? new NotebookScript[0])
		{
			if (n != null && n.gc == null) n.gc = this;
		}
		foreach (PauseMenuScript p in FindObjectsOfType<PauseMenuScript>(true))
		{
			if (p != null) { p.gc = this; }
		}
		if (schoolMusic != null)
		{
			if (audioDevice == null) audioDevice = schoolMusic;
			AudioListener.pause = false;
		}
		StartSchoolMusic();
		UpdateNotebookCount();
		UpdateLapCount();
		UpdateItemSelection();
		RepositionHud();
		LockMouse();
		initialized = true;
	}

	private void Update()
	{
		if (!initialized) return;
		if (BIM == null) BIM = BloxyInputManager.Instance;
		if (gameOver)
		{
			HandleOverlayTouch();
			return;
		}
		if (learningActive) return;
		if (BIM != null && BIM.GetActionDown("Pause"))
		{
			if (gamePaused) UnpauseGame(); else PauseGame();
			return;
		}
		if (gamePaused)
		{
			HandleOverlayTouch();
			return;
		}
		if (BIM != null)
		{
			for (int i = 0; i < 3; i++)
			{
				if (BIM.GetSlotDown(i)) { itemSelected = i; UpdateItemSelection(); }
			}
			if (BIM.GetActionDown("UseItem")) UseItem();
			if (BIM.GetActionDown("DropItem")) DropItem();
		}
	}

	private void EnsureNavMesh()
	{
		if (NavMesh.CalculateTriangulation().vertices.Length > 0) return;
		Collider[] playerColliders = player != null ? player.GetComponentsInChildren<Collider>(true) : new Collider[0];
		bool[] wasEnabled = new bool[playerColliders.Length];
		for (int i = 0; i < playerColliders.Length; i++)
		{
			if (playerColliders[i] == null) continue;
			wasEnabled[i] = playerColliders[i].enabled;
			playerColliders[i].enabled = false;
		}
		NavMeshSurface surface = GetComponent<NavMeshSurface>();
		if (surface == null) surface = gameObject.AddComponent<NavMeshSurface>();
		surface.collectObjects = CollectObjects.All;
		surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
		surface.layerMask = ~0;
		surface.BuildNavMesh();
		if (NavMesh.CalculateTriangulation().vertices.Length == 0)
		{
			surface.useGeometry = NavMeshCollectGeometry.RenderMeshes;
			surface.BuildNavMesh();
		}
		for (int i = 0; i < playerColliders.Length; i++)
		{
			if (playerColliders[i] != null) playerColliders[i].enabled = wasEnabled[i];
		}
	}

	private void EnsureTutor()
	{
		if (baldiTutor == null) return;
		ActivateHierarchy(baldiTutor);
	}

	private static void ActivateHierarchy(GameObject go)
	{
		if (go == null) return;
		Transform t = go.transform;
		while (t != null)
		{
			if (!t.gameObject.activeSelf) t.gameObject.SetActive(true);
			t = t.parent;
		}
		if (!go.activeSelf) go.SetActive(true);
	}

	private void ActivateChaser()
	{
		// Most maps use BaldiB (NormalBaldiScript). War points baldiScrpt at
		// GRAHHH instead, and Blox uses Baldi's BossScript object, so prefer
		// the actual chase script owner when the generic Baldi ref has no AI.
		GameObject chaser = null;
		if (baldi != null && baldi.GetComponent<NormalBaldiScript>() != null) chaser = baldi;
		if (chaser == null && baldiScrpt != null) chaser = baldiScrpt.gameObject;
		if (chaser == null && BaldiBScript != null) chaser = BaldiBScript.gameObject;
		if (chaser == null && baldi != null) chaser = baldi;
		if (chaser == null && bloxyb != null) chaser = bloxyb;
		if (chaser == null) chaser = GameObject.Find("BaldiB");
		if (chaser == null) chaser = GameObject.Find("Baldi");
		if (chaser == null) chaser = GameObject.Find("BloxyB");
		if (chaser == null) chaser = GameObject.Find("GRAHHH");
		if (chaser == null) return;
		ActivateHierarchy(chaser);
		NormalBaldiScript nbs = chaser.GetComponent<NormalBaldiScript>();
		if (nbs != null) nbs.enabled = true;
		BaldiScript bs = chaser.GetComponent<BaldiScript>();
		if (bs != null) bs.enabled = true;
		NavMeshAgent[] agents = chaser.GetComponentsInChildren<NavMeshAgent>(true);
		for (int i = 0; i < agents.Length; i++)
		{
			NavMeshAgent agent = agents[i];
			if (agent == null) continue;
			agent.enabled = true;
			if (!agent.isOnNavMesh)
			{
				NavMeshHit hit;
				if (NavMesh.SamplePosition(agent.transform.position, out hit, 12f, NavMesh.AllAreas))
				{
					agent.Warp(hit.position);
				}
			}
		}
	}

	private void RepositionHud()
	{
		GameObject face = GameObject.Find("Hud/BloxyCator");
		if (face == null) face = GameObject.Find("BloxyCator");
		if (face == null) return;
		RectTransform rt = face.GetComponent<RectTransform>();
		if (rt != null)
		{
			rt.anchorMin = new Vector2(0.5f, 0f);
			rt.anchorMax = new Vector2(0.5f, 0f);
			rt.pivot = new Vector2(0.5f, 0f);
			rt.anchoredPosition = Vector2.zero;
		}
		Image img = face.GetComponent<Image>();
		if (img != null) img.raycastTarget = false;
	}

	private void UpdateLapCount()
	{
		int shown = Mathf.Clamp(Lap + 1, 1, 99);
		if (lapCount != null) lapCount.text = "Lap " + shown + "/" + (Mathf.RoundToInt(MaxLap) + 1);
		if (LapNumber != null && Number != null && Number.Length > 0)
		{
			LapNumber.sprite = Number[Mathf.Clamp(shown, 0, Number.Length - 1)];
		}
	}

	public IEnumerator SkipLap()
	{
		if (Lap < MaxLap) IncreaseLap(false, false);
		yield break;
	}

	public void RestartCurrentLap()
	{
		notebooks = 0;
		failedNotebooks = 0;
		exitsReached = 0;
		foreach (NotebookScript n in NotebooksObj ?? new NotebookScript[0])
		{
			if (n != null) n.Respawn();
		}
		SetPortals(false);
		UpdateNotebookCount();
		if (playerTransform != null && Spawn != Vector3.zero) playerTransform.position = Spawn;
	}

	private void UpdateNotebookCount()
	{
		if (notebookCount != null)
		{
			notebookCount.text = Mathf.Min(notebooks, maxNotebooks) + "/" + maxNotebooks;
		}
	}

	public void IncreaseLap(bool flag, bool music)
	{
		if (lapCompleting && flag) return;
		if (Lap >= Mathf.RoundToInt(MaxLap))
		{
			// Already at final lap: portals lead to exits, not another lap.
			OpenExits();
			return;
		}
		Lap++;
		notebooks = 0;
		failedNotebooks = 0;
		exitsReached = 0;
		foreach (NotebookScript n in NotebooksObj ?? new NotebookScript[0])
		{
			if (n != null) n.Respawn();
		}
		SetPortals(false);
		UpdateNotebookCount();
		UpdateLapCount();
		UpdateLapMusic();
		PlayClip(aud_AllNotebooks, 0.7f);
		if (player != null)
		{
			player.stamina = player.maxStamina;
		}
		if (baldiScrpt != null) baldiScrpt.GetAngry(0.25f);
		if (BaldiBScript != null) BaldiBScript.GetAngry(0.25f);
		if (Lap >= Mathf.RoundToInt(MaxLap))
		{
			OpenExits();
		}
	}

	public IEnumerator WarPhase6Loop()
	{
		yield break;
	}

	public IEnumerator Lap6Loop()
	{
		yield break;
	}

	public void CollectNotebook()
	{
		if (gameOver) return;
		notebooks++;
		if (notebooks > maxNotebooks) notebooks = maxNotebooks;
		UpdateNotebookCount();
		PlayClip(aud_Prize != null ? aud_Prize : aud_AllNotebooks, 0.8f);
		if (baldiScrpt != null) baldiScrpt.GetAngry(0.4f);
		if (BaldiBScript != null) BaldiBScript.GetAngry(0.4f);
		if (notebooks >= maxNotebooks)
		{
			if (Lap >= Mathf.RoundToInt(MaxLap))
			{
				OpenExits();
			}
			else
			{
				SetPortals(true);
				if (LappingMenu != null) LappingMenu.SetActive(false);
				if (Lap <= 0 && LappingIntro != null) LappingIntro.SetActive(false);
			}
			PlayClip(aud_AllNotebooks, 0.9f);
		}
		else
		{
			// Ensure enough notebooks exist on maps with fewer notebook objects than required.
			int active = 0;
			foreach (NotebookScript n in NotebooksObj ?? new NotebookScript[0])
			{
				if (n != null && n.up) active++;
			}
			if (active == 0) StartCoroutine(RespawnNotebooksSoon());
		}
	}

	private IEnumerator RespawnNotebooksSoon()
	{
		yield return new WaitForSeconds(1.2f);
		foreach (NotebookScript n in NotebooksObj ?? new NotebookScript[0])
		{
			if (n != null && !n.up) n.Respawn();
		}
	}

	private bool portalsOpen;
	private void SetPortals(bool on)
	{
		portalsOpen = on;
		foreach (LapPortalScript p in FindObjectsOfType<LapPortalScript>(true))
		{
			if (p != null) p.SetOn(on);
		}
	}

	private void OpenExits()
	{
		if (exitsOpen) return;
		exitsOpen = true;
		NoExits = false;
		spoopMode = true;
		SetPortals(false);
		foreach (EntranceScript e in Entrances ?? new EntranceScript[0])
		{
			if (e != null) e.Lower();
		}
		PlayClip(aud_AllNotebooks, 0.9f);
	}

	public void LockMouse()
	{
		mouseLocked = true;
		if (cursorController != null) cursorController.LockCursor();
	}

	public void UnlockMouse()
	{
		mouseLocked = false;
		if (cursorController != null) cursorController.UnlockCursor();
	}

	public void PauseGame()
	{
		if (gamePaused || gameOver || learningActive) return;
		gamePaused = true;
		Time.timeScale = 0f;
		AudioListener.pause = true;
		UnlockMouse();
	}

	public void PauseAudios()
	{
		AudioListener.pause = true;
	}

	public void ExitGame()
	{
		Time.timeScale = 1f;
		AudioListener.pause = false;
		SceneManager.LoadScene("MainMenu");
	}

	public void UnpauseGame()
	{
		if (gameOver) return;
		gamePaused = false;
		Time.timeScale = 1f;
		AudioListener.pause = false;
		if (LappingMenu != null && notebooks < maxNotebooks) LappingMenu.SetActive(false);
		LockMouse();
	}

	public void UnpauseAudios()
	{
		AudioListener.pause = false;
	}

	public void heshere()
	{
		if (baldiScrpt != null) baldiScrpt.TargetPlayer();
		if (BaldiBScript != null) BaldiBScript.TargetPlayer();
	}

	public void ActivateSpoopMode()
	{
		spoopMode = true;
	}

	public IEnumerator NotebookMusic()
	{
		yield break;
	}

	public IEnumerator Lap1Loop()
	{
		yield break;
	}

	private void ActivateFinaleMode()
	{
		finaleMode = true;
		OpenExits();
	}

	public void GetAngry(float value)
	{
		if (baldiScrpt != null) baldiScrpt.GetAngry(value);
		if (BaldiBScript != null) BaldiBScript.GetAngry(value);
	}

	public void ActivateLearningGame()
	{
		learningActive = false;
	}

	public void DeactivateLearningGame(GameObject subject)
	{
		learningActive = false;
		if (subject != null) Destroy(subject);
	}

	private void RemoveLearningGame()
	{
		foreach (MathGameScript mgs in FindObjectsOfType<MathGameScript>(true))
		{
			if (mgs != null) Destroy(mgs.gameObject);
		}
		foreach (Transform t in FindObjectsOfType<Transform>(true))
		{
			if (t != null && (t.name == "MathGame" || t.name == "YCTP"))
			{
				Destroy(t.gameObject);
			}
		}
	}

	private void IncreaseItemSelection()
	{
		itemSelected = (itemSelected + 1) % 3;
		UpdateItemSelection();
	}

	private void DecreaseItemSelection()
	{
		itemSelected = (itemSelected + 2) % 3;
		UpdateItemSelection();
	}

	private void UpdateItemSelection()
	{
		if (item == null) item = new int[3];
		if (itemSlot != null)
		{
			for (int i = 0; i < itemSlot.Length && i < item.Length; i++)
			{
				if (itemSlot[i] == null) continue;
				int id = item[i];
				Texture tex = null;
				if (id <= 0 && itemTextures != null && itemTextures.Length > 0) tex = itemTextures[0];
				else if (itemTextures != null && id >= 0 && id < itemTextures.Length) tex = itemTextures[id];
				itemSlot[i].texture = tex;
				itemSlot[i].color = (i == itemSelected) ? Color.white : new Color(1f, 1f, 1f, 0.55f);
			}
		}
		UpdateItemName();
	}

	private void UpdateItemName()
	{
		if (itemText == null) return;
		int id = (item != null && itemSelected >= 0 && itemSelected < item.Length) ? item[itemSelected] : 0;
		string nm = "Nothing";
		if (itemNames != null && id >= 0 && id < itemNames.Length) nm = itemNames[id];
		itemText.text = nm;
	}

	public void CollectItem(int item_ID)
	{
		if (item_ID <= 0 || item_ID > 10) return;
		if (item == null || item.Length < 3) item = new int[3];
		for (int i = 0; i < item.Length; i++)
		{
			if (item[i] <= 0)
			{
				item[i] = item_ID;
				itemSelected = i;
				UpdateItemSelection();
				PlayClip(aud_insert, 0.8f);
				return;
			}
		}
		PlayClip(aud_buzz, 0.5f);
	}

	private void UseItem()
	{
		if (item == null || itemSelected < 0 || itemSelected >= item.Length) return;
		int id = item[itemSelected];
		if (id <= 0) return;
		if (id == 1)
		{
			if (player != null) player.stamina = player.maxStamina;
			PlayClip(aud_eat, 0.9f);
			ConsumeSelected();
		}
		else if (id == 2)
		{
			DoorScript d = NearestDoor();
			if (d != null) d.LockDoor(40f);
			PlayClip(aud_lock, 0.9f);
			ConsumeSelected();
		}
		else if (id == 3)
		{
			DoorScript d = NearestDoor();
			if (d != null) d.UnlockDoor();
			SwingingDoorScript sd = NearestSwingingDoor();
			if (sd != null) sd.UnlockDoor();
			PlayClip(aud_insert, 0.9f);
			ConsumeSelected();
		}
		else if (id == 4 || id == 8)
		{
			SpawnSpray(id == 4 ? bsodaSpray : bsodaSpray);
			PlayClip(aud_Spray != null ? aud_Spray : aud_Soda, 0.9f);
			ConsumeSelected();
		}
		else if (id == 5)
		{
			SpawnPrefab(quarter);
			ConsumeSelected();
		}
		else if (id == 6)
		{
			PlayClip(aud_Laugh, 0.6f);
			ConsumeSelected();
		}
		else if (id == 7)
		{
			GameObject go = SpawnPrefab(alarmClock);
			if (go != null) StartCoroutine(RingAlarm(go));
			ConsumeSelected();
		}
		else if (id == 9)
		{
			if (player != null) player.DeactivateJumpRope();
			ConsumeSelected();
		}
		else if (id == 10)
		{
			if (player != null) player.ActivateBoots();
			ConsumeSelected();
		}
	}

	private void ConsumeSelected()
	{
		if (item == null || itemSelected < 0 || itemSelected >= item.Length) return;
		item[itemSelected] = 0;
		UpdateItemSelection();
	}

	private DoorScript NearestDoor()
	{
		if (playerTransform == null) return null;
		DoorScript best = null;
		float bestD = 15f;
		foreach (DoorScript d in FindObjectsOfType<DoorScript>())
		{
			float dist = Vector3.Distance(playerTransform.position, d.transform.position);
			if (dist < bestD) { bestD = dist; best = d; }
		}
		return best;
	}

	private SwingingDoorScript NearestSwingingDoor()
	{
		if (playerTransform == null) return null;
		SwingingDoorScript best = null;
		float bestD = 15f;
		foreach (SwingingDoorScript d in FindObjectsOfType<SwingingDoorScript>())
		{
			float dist = Vector3.Distance(playerTransform.position, d.transform.position);
			if (dist < bestD) { bestD = dist; best = d; }
		}
		return best;
	}

	private GameObject SpawnPrefab(GameObject prefab)
	{
		if (prefab == null || playerTransform == null) return null;
		Vector3 pos = playerTransform.position + playerTransform.forward * 1.6f + Vector3.up * 0.5f;
		GameObject go = Instantiate(prefab, pos, playerTransform.rotation);
		if (pickupParent != null) go.transform.SetParent(pickupParent, true);
		return go;
	}

	private void SpawnSpray(GameObject prefab)
	{
		GameObject go = SpawnPrefab(prefab);
		if (go == null) return;
		BsodaSparyScript spray = go.GetComponent<BsodaSparyScript>();
		if (spray == null) spray = go.AddComponent<BsodaSparyScript>();
		if (spray.speed <= 0f) spray.speed = 22f;
		Rigidbody rb = go.GetComponent<Rigidbody>();
		if (rb != null)
		{
			rb.isKinematic = false;
			rb.velocity = playerTransform.forward * spray.speed;
		}
		Destroy(go, 4f);
	}

	private IEnumerator RingAlarm(GameObject go)
	{
		AudioSource src = go.GetComponent<AudioSource>();
		if (src != null)
		{
			src.loop = true;
			src.Play();
		}
		float t = 0f;
		while (t < 9f && go != null)
		{
			if (baldiScrpt != null) baldiScrpt.Hear(go.transform.position, 2f);
			if (BaldiBScript != null) BaldiBScript.Hear(go.transform.position, 2f);
			t += 0.6f;
			yield return new WaitForSeconds(0.6f);
		}
		if (go != null) Destroy(go);
	}

	public void DropItem()
	{
		if (item == null || itemSelected < 0 || itemSelected >= item.Length) return;
		int id = item[itemSelected];
		if (id <= 0) return;
		item[itemSelected] = 0;
		UpdateItemSelection();
		if (pickup != null && playerTransform != null)
		{
			Vector3 pos = playerTransform.position + playerTransform.forward * 1.5f;
			pos.y = playerTransform.position.y + 0.5f;
			GameObject go = Instantiate(pickup, pos, Quaternion.identity);
			PickupScript ps = go.GetComponent<PickupScript>();
			if (ps != null)
			{
				ps.itemID = id;
				ps.gc = this;
				ps.player = playerTransform;
				ps.up = true;
			}
		}
	}

	private IEnumerator BootAnimation()
	{
		yield break;
	}

	private void ResetItem()
	{
		if (item == null) item = new int[3];
		for (int i = 0; i < item.Length; i++) item[i] = 0;
		itemSelected = 0;
		UpdateItemSelection();
	}

	public void LoseItem(int id)
	{
		if (item == null) return;
		if (id >= 0 && id < item.Length)
		{
			item[id] = 0;
		}
		else
		{
			for (int i = 0; i < item.Length; i++)
			{
				if (item[i] == id) { item[i] = 0; break; }
			}
		}
		UpdateItemSelection();
	}

	public void ExitReached()
	{
		if (gameOver) return;
		if (!exitsOpen) return;
		exitsReached++;
		WinGame();
	}

	public void DespawnCrafters()
	{
		if (crafters != null) crafters.SetActive(false);
	}

	public void Fliparoo()
	{
		if (player != null)
		{
			player.fliparoo = 1f;
			StartCoroutine(FlipRoutine());
		}
	}

	private IEnumerator FlipRoutine()
	{
		yield return new WaitForSeconds(0.25f);
		if (player != null) player.fliparoo = 0f;
	}

	private void WinGame()
	{
		if (gameOver) return;
		gameOver = true;
		Time.timeScale = 1f;
		AudioListener.pause = false;
		SceneManager.LoadScene("Results");
	}

	public void OnPlayerDied(string killer)
	{
		if (gameOver) return;
		gameOver = true;
		Time.timeScale = 0f;
		UnlockMouse();
		if (player != null && player.GameOver != null) player.GameOver.SetActive(false);
		if (audioDevice != null && aud_Hang != null)
		{
			audioDevice.PlayOneShot(aud_Hang);
		}
	}

	private Rect OverlayRect(int index, int count)
	{
		float w = Mathf.Min(Screen.width * 0.44f, 520f);
		float h = Mathf.Max(54f, Screen.height * 0.10f);
		float x = (Screen.width - w) * 0.5f;
		float total = count * h + (count - 1) * 14f;
		float y = (Screen.height + Screen.height * 0.12f - total) * 0.5f + index * (h + 14f);
		return new Rect(x, y, w, h);
	}

	private void HandleOverlayTouch()
	{
		int count = gameOver ? 2 : 3;
		bool tapped = false;
		Vector2 p = Vector2.zero;
		for (int i = 0; i < Input.touchCount; i++)
		{
			Touch t = Input.GetTouch(i);
			if (t.phase == TouchPhase.Began)
			{
				tapped = true;
				p = new Vector2(t.position.x, Screen.height - t.position.y);
				break;
			}
		}
		if (!tapped && Input.GetMouseButtonDown(0))
		{
			tapped = true;
			p = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y);
		}
		if (!tapped) return;
		for (int i = 0; i < count; i++)
		{
			if (OverlayRect(i, count).Contains(p))
			{
				if (gameOver)
				{
					if (i == 0) RestartMap(); else ExitGame();
				}
				else
				{
					if (i == 0) UnpauseGame();
					else if (i == 1) RestartMap();
					else ExitGame();
				}
				return;
			}
		}
	}

	public void RestartMap()
	{
		Time.timeScale = 1f;
		AudioListener.pause = false;
		string sc = PlayerPrefs.GetString("bloxy_scene", SceneManager.GetActiveScene().name);
		if (string.IsNullOrEmpty(sc)) sc = SceneManager.GetActiveScene().name;
		SceneManager.LoadScene(sc);
	}

	private void OnGUI()
	{
		if (!initialized) return;
		if (gameOver || gamePaused)
		{
			if (overlayTitle == null)
			{
				overlayTitle = new GUIStyle(GUI.skin.label);
				overlayTitle.alignment = TextAnchor.MiddleCenter;
				overlayTitle.fontStyle = FontStyle.Bold;
				overlayTitle.normal.textColor = Color.white;
				overlayButton = new GUIStyle(GUI.skin.box);
				overlayButton.alignment = TextAnchor.MiddleCenter;
				overlayButton.fontStyle = FontStyle.Bold;
				overlayButton.normal.textColor = Color.white;
			}
			overlayTitle.fontSize = Mathf.Max(22, Mathf.RoundToInt(Screen.height * 0.075f));
			overlayButton.fontSize = Mathf.Max(16, Mathf.RoundToInt(Screen.height * 0.04f));
			Color prev = GUI.color;
			GUI.color = gameOver ? new Color(0.12f, 0f, 0f, 0.80f) : new Color(0f, 0f, 0f, 0.72f);
			GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
			GUI.color = prev;
			GUI.Label(new Rect(0f, Screen.height * 0.12f, Screen.width, Screen.height * 0.16f), gameOver ? "GAME OVER" : "PAUSED", overlayTitle);
			string[] labels = gameOver ? new string[] { "RETRY", "MAIN MENU" } : new string[] { "RESUME", "RESTART MAP", "MAIN MENU" };
			for (int i = 0; i < labels.Length; i++)
			{
				GUI.Box(OverlayRect(i, labels.Length), labels[i], overlayButton);
			}
			return;
		}
		if (portalsOpen && !learningActive)
		{
			if (hintStyle == null)
			{
				hintStyle = new GUIStyle(GUI.skin.label);
				hintStyle.alignment = TextAnchor.MiddleCenter;
				hintStyle.fontStyle = FontStyle.Bold;
				hintStyle.normal.textColor = Color.yellow;
			}
			hintStyle.fontSize = Mathf.Max(14, Mathf.RoundToInt(Screen.height * 0.032f));
			GUI.Label(new Rect(0f, Screen.height * 0.02f, Screen.width, Screen.height * 0.08f), "PORTAL OPEN - ENTER IT FOR THE NEXT LAP", hintStyle);
		}
		else if (exitsOpen && !learningActive)
		{
			if (hintStyle == null)
			{
				hintStyle = new GUIStyle(GUI.skin.label);
				hintStyle.alignment = TextAnchor.MiddleCenter;
				hintStyle.fontStyle = FontStyle.Bold;
				hintStyle.normal.textColor = Color.green;
			}
			hintStyle.fontSize = Mathf.Max(14, Mathf.RoundToInt(Screen.height * 0.032f));
			GUI.Label(new Rect(0f, Screen.height * 0.02f, Screen.width, Screen.height * 0.08f), "EXITS OPEN - ESCAPE THE SCHOOL!", hintStyle);
		}
	}

	private void FixFadeOverlay()
	{
		RawImage fade = null;
		if (player != null && player.FadeHandler != null)
		{
			player.FadeHandler.enabled = false;
			fade = player.FadeHandler.GetComponent<RawImage>();
		}
		if (fade == null)
		{
			GameObject fgo = GameObject.Find("FadeHandler");
			if (fgo != null)
			{
				Animator anim = fgo.GetComponent<Animator>();
				if (anim != null) anim.enabled = false;
				fade = fgo.GetComponent<RawImage>();
			}
		}
		if (fade != null)
		{
			Color c = fade.color;
			c.a = 0f;
			fade.color = c;
			fade.raycastTarget = false;
			fade.enabled = false;
		}
	}

	private AudioClip LapMusicClip()
	{
		if (aud_LapMusics == null || aud_LapMusics.Length == 0) return null;
		int idx = Mathf.Clamp(Lap, 0, aud_LapMusics.Length - 1);
		return aud_LapMusics[idx];
	}

	private void StartSchoolMusic()
	{
		if (schoolMusic == null) return;
		AudioClip clip = LapMusicClip();
		if (clip != null) schoolMusic.clip = clip;
		if (schoolMusic.clip == null) return;
		if (!schoolMusic.gameObject.activeSelf) schoolMusic.gameObject.SetActive(true);
		schoolMusic.loop = true;
		schoolMusic.mute = false;
		if (schoolMusic.volume <= 0.001f) schoolMusic.volume = 0.7f;
		schoolMusic.Play();
	}

	private void UpdateLapMusic()
	{
		if (schoolMusic == null) return;
		AudioClip clip = LapMusicClip();
		if (clip != null && schoolMusic.clip != clip)
		{
			schoolMusic.clip = clip;
			schoolMusic.loop = true;
			schoolMusic.Play();
		}
		else if (!schoolMusic.isPlaying)
		{
			schoolMusic.Play();
		}
	}

	private void PlayClip(AudioClip clip, float volume)
	{
		if (clip == null) return;
		if (audioDevice == null) audioDevice = schoolMusic;
		if (audioDevice != null) audioDevice.PlayOneShot(clip, volume);
	}

	public void RespawnPlayerAtSpawn()
	{
		if (playerTransform != null && Spawn != Vector3.zero)
		{
			playerTransform.position = Spawn;
		}
	}
}

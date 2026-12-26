using CoulsonEngine.Game.Dialogue;
using UnityEngine;

// Cached wrapper around the FindObjectOfType<T>() calls that the original
// scripts execute every frame. Unity objects compare equal to null once their
// scene is unloaded, so a cached reference is re-resolved automatically after
// a scene change. Misses are throttled to avoid rescanning every frame when a
// scene genuinely has no such object.
public static class CrackHouseFastFind
{
	private static PlayerStats playerStats;
	private static float nextPlayerStats;

	private static ObjectasksScreen objectasks;
	private static float nextObjectasks;

	private static DialogueManager dialogue;
	private static float nextDialogue;

	private static NeilScript neil;
	private static float nextNeil;

	private static PlayerScript player;
	private static float nextPlayer;

	private static PlayerMovementScript playerMovement;
	private static float nextPlayerMovement;

	private static GameControllerScript gameController;
	private static float nextGameController;

	private static InventoryScript inventory;
	private static float nextInventory;

	private static BattleControllerScript battleController;
	private static float nextBattleController;

	private static CameraScript cameraScript;
	private static float nextCameraScript;

	private static UnlockedPlayerScript unlockedPlayer;
	private static float nextUnlockedPlayer;

	private static Camera cachedMainCamera;
	private static int cachedMainCameraFrame = -1;

	private static int centerFrame = -1;
	private static bool centerRayValid;
	private static bool centerNoCamera;
	private static Vector3 centerCamPos;
	private static Vector3 centerCamFwd;
	private static int centerPixelW;
	private static int centerPixelH;
	private static int centerScreenW = -1;
	private static int centerScreenH = -1;
	private static Ray centerRay;
	private static bool centerHitValid;
	private static bool centerHasHit;
	private static RaycastHit centerHit;
	private static Collider centerHitCollider;

	// While a staged scene load is running, scene Awake/Start calls must see the
	// real objects immediately. A throttled miss cached during loading used to
	// return null to PickupScript.Awake and abort its sprite setup.
	private static bool CanSearch(float nextTime)
	{
		return CrackHouseSceneLoader.IsBusy || Time.unscaledTime >= nextTime;
	}

	public static PlayerStats PlayerStats()
	{
		if (playerStats == null && CanSearch(nextPlayerStats))
		{
			playerStats = Object.FindObjectOfType<PlayerStats>();
			if (playerStats == null) nextPlayerStats = Time.unscaledTime + 0.5f;
		}
		return playerStats;
	}

	public static ObjectasksScreen Objectasks()
	{
		if (objectasks == null && CanSearch(nextObjectasks))
		{
			objectasks = Object.FindObjectOfType<ObjectasksScreen>();
			if (objectasks == null) nextObjectasks = Time.unscaledTime + 0.5f;
		}
		return objectasks;
	}

	public static DialogueManager Dialogue()
	{
		if (dialogue == null && CanSearch(nextDialogue))
		{
			dialogue = Object.FindObjectOfType<DialogueManager>();
			if (dialogue == null) nextDialogue = Time.unscaledTime + 0.5f;
		}
		return dialogue;
	}

	public static NeilScript Neil()
	{
		if (neil == null && CanSearch(nextNeil))
		{
			neil = Object.FindObjectOfType<NeilScript>();
			if (neil == null) nextNeil = Time.unscaledTime + 0.5f;
		}
		return neil;
	}

	public static bool InDialogue()
	{
		DialogueManager d = Dialogue();
		return d != null && d.InDialogue;
	}

	public static bool InObjectasksMenu()
	{
		ObjectasksScreen o = Objectasks();
		return o != null && o.inmenu;
	}

	public static PlayerScript Player()
	{
		if (player == null && CanSearch(nextPlayer))
		{
			player = Object.FindObjectOfType<PlayerScript>();
			if (player == null) nextPlayer = Time.unscaledTime + 0.5f;
		}
		return player;
	}

	public static PlayerMovementScript PlayerMovement()
	{
		if (playerMovement == null && CanSearch(nextPlayerMovement))
		{
			playerMovement = Object.FindObjectOfType<PlayerMovementScript>();
			if (playerMovement == null) nextPlayerMovement = Time.unscaledTime + 0.5f;
		}
		return playerMovement;
	}

	public static GameControllerScript CachedGameController()
	{
		if (gameController == null && CanSearch(nextGameController))
		{
			gameController = Object.FindObjectOfType<GameControllerScript>();
			if (gameController == null) nextGameController = Time.unscaledTime + 0.5f;
		}
		return gameController;
	}

	public static InventoryScript Inventory()
	{
		if (inventory == null && CanSearch(nextInventory))
		{
			inventory = Object.FindObjectOfType<InventoryScript>();
			if (inventory == null) nextInventory = Time.unscaledTime + 0.5f;
		}
		return inventory;
	}

	public static BattleControllerScript BattleController()
	{
		if (battleController == null)
		{
			BattleControllerScript cur = BattleControllerScript.current;
			if (cur != null)
			{
				battleController = cur;
			}
			else if (CanSearch(nextBattleController))
			{
				battleController = Object.FindObjectOfType<BattleControllerScript>();
				if (battleController == null) nextBattleController = Time.unscaledTime + 0.5f;
			}
		}
		return battleController;
	}

	public static CameraScript CameraScript()
	{
		if (cameraScript == null && CanSearch(nextCameraScript))
		{
			cameraScript = Object.FindObjectOfType<CameraScript>();
			if (cameraScript == null) nextCameraScript = Time.unscaledTime + 0.5f;
		}
		return cameraScript;
	}

	public static UnlockedPlayerScript UnlockedPlayer()
	{
		if (unlockedPlayer == null && CanSearch(nextUnlockedPlayer))
		{
			unlockedPlayer = Object.FindObjectOfType<UnlockedPlayerScript>();
			if (unlockedPlayer == null) nextUnlockedPlayer = Time.unscaledTime + 0.5f;
		}
		return unlockedPlayer;
	}

	public static Camera MainCamera()
	{
		int frame = Time.frameCount;
		if (cachedMainCamera == null && cachedMainCameraFrame == frame)
		{
			return null;
		}
		if (cachedMainCameraFrame != frame || cachedMainCamera == null)
		{
			cachedMainCameraFrame = frame;
			cachedMainCamera = Camera.main;
		}
		return cachedMainCamera;
	}

	private static bool UpdateCenterRay(Camera cam)
	{
		int frame = Time.frameCount;
		if (cam == null)
		{
			if (!(centerNoCamera && centerFrame == frame))
			{
				centerFrame = frame;
				centerNoCamera = true;
				centerRayValid = false;
				centerHitValid = false;
				centerHasHit = false;
				centerHit = default(RaycastHit);
				centerHitCollider = null;
				centerRay = default(Ray);
			}
			return false;
		}
		Transform ct = cam.transform;
		Vector3 pos = ct.position;
		Vector3 fwd = ct.forward;
		int pw = cam.pixelWidth;
		int ph = cam.pixelHeight;
		int sw = Screen.width;
		int sh = Screen.height;
		if (centerRayValid && !centerNoCamera && centerFrame == frame && centerCamPos == pos && centerCamFwd == fwd && centerPixelW == pw && centerPixelH == ph && centerScreenW == sw && centerScreenH == sh)
		{
			return true;
		}
		centerFrame = frame;
		centerNoCamera = false;
		centerRayValid = true;
		centerCamPos = pos;
		centerCamFwd = fwd;
		centerPixelW = pw;
		centerPixelH = ph;
		centerScreenW = sw;
		centerScreenH = sh;
		centerRay = cam.ScreenPointToRay(new Vector3(sw / 2, sh / 2, 0f));
		centerHitValid = false;
		centerHasHit = false;
		centerHit = default(RaycastHit);
		centerHitCollider = null;
		return true;
	}

	public static Ray CenterRay()
	{
		Camera cam = MainCamera();
		UpdateCenterRay(cam);
		return centerRay;
	}

	public static bool CenterRaycast(out RaycastHit hit)
	{
		Camera cam = MainCamera();
		if (!UpdateCenterRay(cam))
		{
			hit = default(RaycastHit);
			return false;
		}
		if (centerHitValid && (!centerHasHit || (centerHitCollider != null && centerHitCollider.enabled && centerHitCollider.gameObject.activeInHierarchy)))
		{
			hit = centerHit;
			return centerHasHit;
		}
		centerHitValid = true;
		centerHasHit = Physics.Raycast(centerRay, out centerHit);
		centerHitCollider = centerHasHit ? centerHit.collider : null;
		hit = centerHit;
		return centerHasHit;
	}

	public static void Reset()
	{
		playerStats = null;
		nextPlayerStats = 0f;
		objectasks = null;
		nextObjectasks = 0f;
		dialogue = null;
		nextDialogue = 0f;
		neil = null;
		nextNeil = 0f;
		player = null;
		nextPlayer = 0f;
		playerMovement = null;
		nextPlayerMovement = 0f;
		gameController = null;
		nextGameController = 0f;
		inventory = null;
		nextInventory = 0f;
		battleController = null;
		nextBattleController = 0f;
		cameraScript = null;
		nextCameraScript = 0f;
		unlockedPlayer = null;
		nextUnlockedPlayer = 0f;
		cachedMainCamera = null;
		cachedMainCameraFrame = -1;
		centerFrame = -1;
		centerScreenW = -1;
		centerScreenH = -1;
		centerRayValid = false;
		centerNoCamera = false;
		centerHitValid = false;
		centerHasHit = false;
		centerHit = default(RaycastHit);
		centerHitCollider = null;
		centerRay = default(Ray);
	}
}

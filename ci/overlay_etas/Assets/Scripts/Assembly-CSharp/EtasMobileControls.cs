using BaldiMobileControls;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

// Mobile bootstrap for the ETAS Android port using the original Baldi controls
// layout (Baldi Mobile Controls prefab, normal size). Touch input is bridged
// into ETAS via EtasMobileInput; no Control Freak 2 / Rewired dependency.
[DefaultExecutionOrder(-10000)]
public sealed class EtasMobileControls : MonoBehaviour
{
	private const float LookGain = 1.8f;

	public static bool GameplayControlsActive { get; private set; }

	private GameObject rigGo;
	private BaldiTouchControls controls;
	private bool rigReady;
	private bool runToggle;
	private int lastSceneHandle = -999999;
	private float nextVisibilityPoll;
	private float nextEventSystemCheck;
	private float lookScale = -1f;
	private GameControllerScript gc;

	private void Awake()
	{
		BuildRig();
		if (rigGo != null)
		{
			rigGo.SetActive(false);
		}
	}

	private void OnDisable()
	{
		GameplayControlsActive = false;
		runToggle = false;
		EtasMobileInput.ClearAll();
	}

	private void OnApplicationPause(bool paused)
	{
		if (paused) SuspendInput();
	}

	private void OnApplicationFocus(bool hasFocus)
	{
		if (!hasFocus) SuspendInput();
	}

	private void SuspendInput()
	{
		runToggle = false;
		EtasMobileInput.ClearAll();
	}

	private void BuildRig()
	{
		if (rigReady) return;
		rigReady = true;

		GameObject prefab = Resources.Load<GameObject>("BaldiMobileControls");
		if (prefab == null)
		{
			Debug.LogError("[ETAS-Mobile] Resources/BaldiMobileControls.prefab missing");
			return;
		}

		rigGo = Instantiate(prefab, transform);
		rigGo.name = "BaldiMobileControls";
		rigGo.transform.localPosition = Vector3.zero;
		rigGo.transform.localRotation = Quaternion.identity;
		rigGo.transform.localScale = Vector3.one;

		controls = rigGo.GetComponent<BaldiTouchControls>();
		if (controls == null)
		{
			controls = rigGo.GetComponentInChildren<BaldiTouchControls>(true);
		}
		if (controls == null)
		{
			Debug.LogError("[ETAS-Mobile] BaldiTouchControls component missing");
			return;
		}
		controls.RunPressed += OnRunPressed;
		controls.ItemSlotPressed += OnItemSlotPressed;
	}

	private void OnRunPressed()
	{
		if (GameplayControlsActive)
		{
			runToggle = !runToggle;
		}
	}

	private void OnItemSlotPressed(int slot)
	{
		if (gc == null)
		{
			gc = Object.FindObjectOfType<GameControllerScript>();
		}
		if (gc != null)
		{
			gc.SelectItemSlot(slot - 1);
		}
	}

	// Same pixel-delta scaling CF2 used for its virtual "Mouse X" axis
	// (90 degree turn = 500 mouse units / 4 cm swipe).
	private float LookPixelScale()
	{
		if (lookScale < 0f)
		{
			float dpi = Screen.dpi;
			if (dpi < 40f) dpi = 320f;
			float dpcm = dpi / 2.54f;
			lookScale = 500f / (4f * dpcm);
			if (lookScale <= 0f) lookScale = 0.5f;
		}
		return lookScale;
	}

	private void Update()
	{
		if (Application.targetFrameRate != 90)
		{
			Application.targetFrameRate = 90;
		}
		if (QualitySettings.vSyncCount != 0)
		{
			QualitySettings.vSyncCount = 0;
		}
		int tc = Input.touchCount;
		for (int i = 0; i < tc; i++)
		{
			if (Input.GetTouch(i).phase == TouchPhase.Began)
			{
				EtasMobileInput.PressAnyKey();
				break;
			}
		}

		EnsureEventSystem();

		if (!rigReady)
		{
			BuildRig();
		}
		if (rigGo == null)
		{
			GameplayControlsActive = false;
			return;
		}

		int handle = SceneManager.GetActiveScene().handle;
		if (handle != lastSceneHandle)
		{
			lastSceneHandle = handle;
			EtasMobileInput.ClearAll();
			gc = null;
			nextVisibilityPoll = 0f;
			runToggle = false;
		}

		if (Time.unscaledTime >= nextVisibilityPoll)
		{
			nextVisibilityPoll = Time.unscaledTime + 0.2f;
			if (gc == null)
			{
				gc = Object.FindObjectOfType<GameControllerScript>();
			}
		}

		bool allowed = gc != null && gc.EtasControlsAllowed();
		bool wantRig = allowed && Time.timeScale > 0f;
		if (rigGo.activeSelf != wantRig)
		{
			if (!wantRig)
			{
				EtasMobileInput.ClearAll();
				EtasMobileInput.SetMove(Vector2.zero);
				runToggle = false;
			}
			rigGo.SetActive(wantRig);
		}
		GameplayControlsActive = wantRig && rigGo.activeSelf;
	}

	private void EnsureEventSystem()
	{
		if (EventSystem.current != null)
		{
			return;
		}
		if (Time.unscaledTime < nextEventSystemCheck)
		{
			return;
		}
		nextEventSystemCheck = Time.unscaledTime + 0.5f;
		if (Object.FindObjectOfType<EventSystem>() != null)
		{
			return;
		}
		GameObject esgo = new GameObject("EtasEventSystem");
		esgo.AddComponent<EventSystem>();
		esgo.AddComponent<StandaloneInputModule>();
	}

	private void LateUpdate()
	{
		EtasMobileInput.BeginFrame();

		bool active = rigGo != null && rigGo.activeSelf && controls != null;
		if (active)
		{
			EtasMobileInput.SetMove(controls.Move);
			EtasMobileInput.LookDeltaX = controls.LookDelta.x * LookPixelScale() * LookGain;
			EtasMobileInput.SetAction("Run", runToggle);
			EtasMobileInput.SetAction("Interact", controls.InteractHeld);
			EtasMobileInput.SetAction("Use", controls.ItemHeld);
			EtasMobileInput.SetAction("Space", controls.LookHeld);
			EtasMobileInput.SetAction("Pause", controls.PauseHeld);
		}
		else
		{
			EtasMobileInput.SetMove(Vector2.zero);
			EtasMobileInput.LookDeltaX = 0f;
			EtasMobileInput.SetAction("Run", false);
			EtasMobileInput.SetAction("Interact", false);
			EtasMobileInput.SetAction("Use", false);
			EtasMobileInput.SetAction("Space", false);
			EtasMobileInput.SetAction("Pause", false);
			runToggle = false;
		}
	}
}

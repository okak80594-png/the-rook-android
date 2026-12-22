using System.Collections.Generic;
using ControlFreak2;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Control Freak 2 runtime bootstrap for Daldi's House.
// Uses the CF2-Rig prefab AS-IS: no control is moved, resized, cloned,
// hidden or otherwise edited at runtime. Only input is bridged to the
// restored Daldi scripts, and the original HUD item slots 1..5 get
// invisible touch zones aligned to their on-screen rectangles.
[DefaultExecutionOrder(-10000)]
public sealed class DaldiMobileControls : MonoBehaviour
{
	private const float LookGain = 0.35f; // ~35 deg per 4 cm swipe
	private const float JoystickTurnRate = 170f; // deg/sec at full stick deflection

	private GameObject rigGo;
	private InputRig rig;
	private TouchControlPanel panel;
	private Canvas canvas;

	private TouchJoystick joystick;
	private TouchTrackPad trackPad;
	private TouchButton interactTb;
	private TouchButton runTb;
	private TouchButton lookBehindTb;
	private TouchButton pauseTb;
	private TouchButton useTb;

	private bool rigReady;
	private bool prevInteractPressed;
	private int lastSceneHandle = -999999;
	private float nextVisibilityPoll;
	private GameControllerScript gc;
	private readonly HashSet<int> activeTouches = new HashSet<int>();
	private readonly List<int> staleTouches = new List<int>();
	private readonly HashSet<int> slotTouches = new HashSet<int>();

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
		ReleaseTouches();
		DaldiMobileInput.ClearAll();
	}

	private void ReleaseTouches()
	{
		if (panel != null && activeTouches.Count > 0)
		{
			foreach (int id in activeTouches)
			{
				TouchControlPanel.SystemTouchEventData d = new TouchControlPanel.SystemTouchEventData();
				d.id = id;
				d.pos = Vector2.zero;
				d.cam = null;
				d.isMouseEvent = false;
				panel.OnSystemTouchEnd(d);
			}
		}
		activeTouches.Clear();
		slotTouches.Clear();
	}

	private void BuildRig()
	{
		if (rigReady)
		{
			return;
		}
		rigReady = true;

		GameObject prefab = Resources.Load<GameObject>("CF2-Rig");
		if (prefab == null)
		{
			Debug.LogError("[Daldi-Mobile] Resources/CF2-Rig.prefab missing");
			return;
		}

		rigGo = Instantiate(prefab, transform);
		rigGo.name = "CF2-Rig";
		rigGo.transform.localPosition = Vector3.zero;
		rigGo.transform.localRotation = Quaternion.identity;
		rigGo.transform.localScale = Vector3.one;

		Transform canvasT = rigGo.transform.Find("CF2-Canvas");
		if (canvasT != null)
		{
			canvas = canvasT.GetComponent<Canvas>();
		}

		Transform panelT = rigGo.transform.Find("CF2-Canvas/CF2-Panel");
		if (panelT == null)
		{
			Debug.LogError("[Daldi-Mobile] CF2-Panel missing");
			return;
		}
		panel = panelT.GetComponent<TouchControlPanel>();
		if (panel != null)
		{
			panel.InvalidateHierarchy();
		}
		rig = rigGo.GetComponent<InputRig>();
		if (rig == null)
		{
			rig = rigGo.GetComponentInParent<InputRig>();
		}
		// Disable Unity-UI touch forwarding; Android touches are fed directly
		// so Android's synthesized Mouse0 cannot double-trigger buttons.
		TouchControlPanelUnityUiAddOn addon = panelT.GetComponent<TouchControlPanelUnityUiAddOn>();
		if (addon != null)
		{
			addon.enabled = false;
		}

		joystick = FindControl<TouchJoystick>(panelT, "Joystick-Region/Joystick");
		if (joystick == null)
		{
			joystick = panelT.GetComponentInChildren<TouchJoystick>(true);
		}
		trackPad = FindControl<TouchTrackPad>(panelT, "Mouse");
		if (trackPad == null)
		{
			trackPad = panelT.GetComponentInChildren<TouchTrackPad>(true);
		}
		// The Mouse pad already has "Mouse Y" in its target list; turn on the
		// vertical swipe binding at runtime so the camera can pitch (the prefab
		// asset itself is left untouched).
		if (trackPad != null && trackPad.vertSwipeBinding != null && !trackPad.vertSwipeBinding.enabled)
		{
			trackPad.vertSwipeBinding.enabled = true;
		}

		interactTb = GetButton(panelT, "Interact");
		useTb = GetButton(panelT, "Use");
		runTb = GetButton(panelT, "Run");
		lookBehindTb = GetButton(panelT, "Look Behind");
		pauseTb = GetButton(panelT, "Pause");
	}

	private static T FindControl<T>(Transform root, string path) where T : Component
	{
		if (root == null)
		{
			return null;
		}
		Transform t = root.Find(path);
		return t != null ? t.GetComponent<T>() : null;
	}

	private static TouchButton GetButton(Transform root, string name)
	{
		if (root == null)
		{
			return null;
		}
		Transform t = root.Find(name);
		return t != null ? t.GetComponent<TouchButton>() : null;
	}

	private void Update()
	{
		if (!rigReady)
		{
			BuildRig();
		}
		if (rigGo == null)
		{
			return;
		}

		int handle = SceneManager.GetActiveScene().handle;
		if (handle != lastSceneHandle)
		{
			lastSceneHandle = handle;
			ReleaseTouches();
			DaldiMobileInput.ClearAll();
			nextVisibilityPoll = 0f;
		}

		if (Time.unscaledTime >= nextVisibilityPoll)
		{
			nextVisibilityPoll = Time.unscaledTime + 0.25f;
			gc = FindObjectOfType<GameControllerScript>();
			bool show = gc != null;
			if (rigGo.activeSelf != show)
			{
				if (!show)
				{
					ReleaseTouches();
					DaldiMobileInput.ClearAll();
				}
				rigGo.SetActive(show);
			}
		}

		if (!rigGo.activeSelf || panel == null || gc == null)
		{
			return;
		}
		FeedTouches();
	}

	private void FeedTouches()
	{
		int tc = Input.touchCount;
		for (int i = 0; i < tc; i++)
		{
			Touch t = Input.GetTouch(i);
			int id = t.fingerId;

			if (t.phase == TouchPhase.Began)
			{
				int slot = FindSlotAt(t.position);
				if (slot >= 0)
				{
					slotTouches.Add(id);
					DaldiMobileInput.PressSlot(slot);
					continue;
				}
			}
			else if (slotTouches.Contains(id))
			{
				if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
				{
					slotTouches.Remove(id);
				}
				continue;
			}

			TouchControlPanel.SystemTouchEventData d = new TouchControlPanel.SystemTouchEventData();
			d.id = id;
			d.pos = t.position;
			d.cam = null;
			d.isMouseEvent = false;

			if (t.phase == TouchPhase.Began)
			{
				activeTouches.Add(id);
				panel.OnSystemTouchStart(d);
			}
			else if (t.phase == TouchPhase.Moved || t.phase == TouchPhase.Stationary)
			{
				if (!activeTouches.Contains(id))
				{
					activeTouches.Add(id);
					panel.OnSystemTouchStart(d);
				}
				panel.OnSystemTouchMove(d);
			}
			else
			{
				if (!activeTouches.Contains(id))
				{
					activeTouches.Add(id);
					panel.OnSystemTouchStart(d);
				}
				activeTouches.Remove(id);
				panel.OnSystemTouchEnd(d);
			}
		}

		// Release fingers that vanished without an Ended/Canceled event.
		if (activeTouches.Count > 0)
		{
			staleTouches.Clear();
			foreach (int id in activeTouches)
			{
				bool found = false;
				for (int i = 0; i < tc; i++)
				{
					if (Input.GetTouch(i).fingerId == id)
					{
						found = true;
						break;
					}
				}
				if (!found)
				{
					staleTouches.Add(id);
				}
			}
			for (int i = 0; i < staleTouches.Count; i++)
			{
				int id = staleTouches[i];
				activeTouches.Remove(id);
				TouchControlPanel.SystemTouchEventData d = new TouchControlPanel.SystemTouchEventData();
				d.id = id;
				d.pos = Vector2.zero;
				d.cam = null;
				d.isMouseEvent = false;
				panel.OnSystemTouchEnd(d);
			}
		}
		if (slotTouches.Count > 0)
		{
			staleTouches.Clear();
			foreach (int id in slotTouches)
			{
				bool found = false;
				for (int i = 0; i < tc; i++)
				{
					Touch t = Input.GetTouch(i);
					if (t.fingerId == id && t.phase != TouchPhase.Ended && t.phase != TouchPhase.Canceled)
					{
						found = true;
						break;
					}
				}
				if (!found)
				{
					staleTouches.Add(id);
				}
			}
			for (int i = 0; i < staleTouches.Count; i++)
			{
				slotTouches.Remove(staleTouches[i]);
			}
		}
	}

	private int FindSlotAt(Vector2 screenPos)
	{
		if (gc == null || gc.itemSlot == null)
		{
			return -1;
		}
		int n = Mathf.Min(gc.itemSlot.Length, 5);
		for (int i = 0; i < n; i++)
		{
			RawImage slot = gc.itemSlot[i];
			if (slot == null)
			{
				continue;
			}
			RectTransform rt = slot.transform as RectTransform;
			if (rt == null)
			{
				continue;
			}
			Canvas c = slot.GetComponentInParent<Canvas>();
			Camera cam = (c != null && c.renderMode != RenderMode.ScreenSpaceOverlay) ? c.worldCamera : null;
			if (RectTransformUtility.RectangleContainsScreenPoint(rt, screenPos, cam))
			{
				return i;
			}
		}
		return -1;
	}

	private void LateUpdate()
	{
		if (rigGo == null || !rigGo.activeSelf || panel == null || gc == null)
		{
			return;
		}

		Vector2 move = new Vector2(CF2Input.GetAxis("Strafe"), CF2Input.GetAxis("Forward"));
		if (move.sqrMagnitude > 1f)
		{
			move.Normalize();
		}
		// 360 control on the stick: left/right turns the character, up/down
		// walks forward/back. The right look pad still adds free look on top.
		float forward = Mathf.Abs(move.y) > 0.15f ? move.y : 0f;
		float turn = Mathf.Abs(move.x) > 0.15f ? move.x : 0f;
		float turnLook = 0f;
		if (turn != 0f && gc != null && gc.player != null)
		{
			float sens = gc.player.mouseSensitivity > 0.001f ? gc.player.mouseSensitivity : 2f;
			float flip = Mathf.Abs(gc.player.flipaturn) > 0.001f ? gc.player.flipaturn : 1f;
			turnLook = turn * JoystickTurnRate * Time.unscaledDeltaTime / (sens * flip);
		}
		DaldiMobileInput.Move = new Vector2(0f, forward);
		DaldiMobileInput.LookDeltaX = CF2Input.GetAxis("Mouse X") * LookGain + turnLook;
		DaldiMobileInput.LookDeltaY = CF2Input.GetAxis("Mouse Y") * LookGain;

		bool run = runTb != null && runTb.Toggled();
		DaldiMobileInput.RunToggle = run;

		bool interact = interactTb != null && interactTb.Pressed();
		DaldiMobileInput.SetAction("Interact", interact);
		if (interact && !prevInteractPressed)
		{
			DaldiMobileInput.TriggerPrimaryClick();
		}
		prevInteractPressed = interact;

		DaldiMobileInput.SetAction("LookBehind", lookBehindTb != null && lookBehindTb.Pressed());
		DaldiMobileInput.SetAction("Pause", pauseTb != null && pauseTb.Pressed());
		DaldiMobileInput.SetAction("UseItem", useTb != null && useTb.Pressed());
	}
}

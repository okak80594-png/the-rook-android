using System.Collections.Generic;
using UnityEngine;

public class BloxyInputManager : Singleton<BloxyInputManager>
{
	public Vector2 MoveInput { get; private set; }

	public bool ControlsVisible = true;
	public bool UsingTouch { get; private set; }

	private static readonly string[] ActionNames =
	{
		"Jump", "UseItem", "Interact", "Run", "DropItem", "Pause", "Enter", "Next"
	};

	private readonly Dictionary<string, bool> held = new Dictionary<string, bool>();
	private readonly Dictionary<string, bool> prev = new Dictionary<string, bool>();

	private readonly HashSet<int> buttonTouches = new HashSet<int>();
	private readonly Dictionary<int, string> touchAction = new Dictionary<int, string>();
	private readonly Dictionary<int, Vector2> touchStart = new Dictionary<int, Vector2>();
	private bool hasJoystick;
	private int joystickTouch = -1;
	private Vector2 joystickOrigin;
	private Vector2 joystickKnob;
	private int lookTouch = -1;
	private Vector2 lookLast;
	private float lookAccumX;
	private float lookAccumY;
	private bool runToggle;
	private int primaryClickFrame = -1;

	private Texture2D white;
	private GUIStyle labelStyle;
	private GUIStyle smallStyle;

	protected override void Awake()
	{
		base.Awake();
		foreach (string a in ActionNames)
		{
			held[a] = false;
			prev[a] = false;
		}
		white = new Texture2D(1, 1, TextureFormat.RGBA32, false);
		white.SetPixel(0, 0, Color.white);
		white.Apply();
	}

	protected override void OnDestroy()
	{
		base.OnDestroy();
		if (white != null) Destroy(white);
	}

	private static string Canon(string actionName)
	{
		if (string.IsNullOrEmpty(actionName)) return "";
		switch (actionName.Trim().ToLowerInvariant().Replace(" ", ""))
		{
			case "jump": return "Jump";
			case "useitem": return "UseItem";
			case "use": return "UseItem";
			case "interact": return "Interact";
			case "grab": return "Interact";
			case "run": return "Run";
			case "sprint": return "Run";
			case "dropitem": return "DropItem";
			case "drop": return "DropItem";
			case "pause": return "Pause";
			case "enter": return "Enter";
			case "next": return "Next";
			case "nextitem": return "Next";
		}
		return actionName.Trim();
	}

	public bool GetActionDown(string actionName)
	{
		string k = Canon(actionName);
		return held.TryGetValue(k, out bool h) && h && !prev[k];
	}

	public bool GetAction(string actionName)
	{
		string k = Canon(actionName);
		return held.TryGetValue(k, out bool h) && h;
	}

	public bool GetActionUp(string actionName)
	{
		string k = Canon(actionName);
		return (!held.TryGetValue(k, out bool h) || !h) && prev.TryGetValue(k, out bool p) && p;
	}

	public bool GetSlotDown(int slotID)
	{
		if (slotID < 0 || slotID > 2) return false;
		if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1 + slotID))) return true;
		return GetActionDown("Next") && slotID == 0 && false;
	}

	public bool PrimaryClickDown()
	{
		return primaryClickFrame == Time.frameCount;
	}

	public Vector2 ConsumeLookDelta()
	{
		Vector2 v = new Vector2(lookAccumX, lookAccumY);
		lookAccumX = 0f;
		lookAccumY = 0f;
		return v;
	}

	public bool RunActive => held["Run"] || runToggle;
	public int CurrentSlot { get; private set; }

	private static bool InRect(Vector2 p, float x0, float y0, float x1, float y1)
	{
		float nx = p.x / Mathf.Max(1f, Screen.width);
		float ny = p.y / Mathf.Max(1f, Screen.height);
		return nx >= x0 && nx <= x1 && ny >= y0 && ny <= y1;
	}

	private static readonly string[] TouchButtons =
	{
		"Jump", "UseItem", "Interact", "Run", "DropItem", "Pause", "Next"
	};

	// Rects in bottom-left normalized coordinates (matching Input.touches).
	private static bool GetButtonRect(string action, out float x0, out float y0, out float x1, out float y1)
	{
		switch (action)
		{
			case "Jump": x0 = 0.80f; y0 = 0.16f; x1 = 0.99f; y1 = 0.36f; return true;
			case "UseItem": x0 = 0.60f; y0 = 0.08f; x1 = 0.78f; y1 = 0.28f; return true;
			case "Interact": x0 = 0.80f; y0 = 0.38f; x1 = 0.99f; y1 = 0.58f; return true;
			case "Run": x0 = 0.60f; y0 = 0.30f; x1 = 0.78f; y1 = 0.50f; return true;
			case "DropItem": x0 = 0.60f; y0 = 0.52f; x1 = 0.78f; y1 = 0.72f; return true;
			case "Next": x0 = 0.80f; y0 = 0.60f; x1 = 0.99f; y1 = 0.78f; return true;
			case "Pause": x0 = 0.015f; y0 = 0.88f; x1 = 0.13f; y1 = 0.985f; return true;
		}
		x0 = y0 = x1 = y1 = 0f;
		return false;
	}

	private string ButtonAt(Vector2 screenPos)
	{
		foreach (string b in TouchButtons)
		{
			if (GetButtonRect(b, out float x0, out float y0, out float x1, out float y1) && InRect(screenPos, x0, y0, x1, y1))
			{
				return b;
			}
		}
		return null;
	}

	private bool touchLook;
	private void Update()
	{
		foreach (string a in ActionNames)
		{
			prev[a] = held[a];
			held[a] = false;
		}
		MoveInput = Vector2.zero;
		Vector2 move = Vector2.zero;
		Vector2 look = Vector2.zero;
		bool jumpKey = Input.GetKey(KeyCode.Space);
		bool useKey = Input.GetKey(KeyCode.F) || Input.GetMouseButton(0) && !Application.isMobilePlatform;
		bool interactKey = Input.GetKey(KeyCode.E);
		bool runKey = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
		bool dropKey = Input.GetKey(KeyCode.Q);
		bool pauseKey = Input.GetKey(KeyCode.Escape);
		bool enterKey = Input.GetKey(KeyCode.Return) || Input.GetKey(KeyCode.KeypadEnter);
		bool nextKey = Input.GetKey(KeyCode.Tab) || Input.GetKey(KeyCode.R);

		if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) move.y += 1f;
		if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) move.y -= 1f;
		if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) move.x += 1f;
		if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) move.x -= 1f;

		if (Input.touchCount > 0) UsingTouch = true;
		if (Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(0)) { /* keep touch mode on mobile */ }

		// Touch handling.
		Dictionary<int, Touch> activeTouches = new Dictionary<int, Touch>();
		bool sawJoystick = false;
		for (int i = 0; i < Input.touchCount; i++)
		{
			Touch t = Input.GetTouch(i);
			activeTouches[t.fingerId] = t;
			Vector2 p = t.position;
			if (touchAction.TryGetValue(t.fingerId, out string act))
			{
				if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
				{
					touchAction.Remove(t.fingerId);
					buttonTouches.Remove(t.fingerId);
				}
				else if (act != null)
				{
					buttonTouches.Add(t.fingerId);
				}
				continue;
			}
			if (t.phase == TouchPhase.Began)
			{
				if (ControlsVisible)
				{
					string b = ButtonAt(p);
					if (b != null)
					{
						touchAction[t.fingerId] = b;
						buttonTouches.Add(t.fingerId);
						RefreshAction(b);
						if (b == "Run") runToggle = !runToggle;
						continue;
					}
					if (p.x < Screen.width * 0.45f && p.y < Screen.height * 0.70f && !hasJoystick)
					{
						hasJoystick = true;
						joystickTouch = t.fingerId;
						joystickOrigin = p;
						joystickKnob = p;
						sawJoystick = true;
						continue;
					}
					if (p.x > Screen.width * 0.40f && lookTouch < 0)
					{
						lookTouch = t.fingerId;
						lookLast = p;
					}
				}
			}
			if (t.fingerId == joystickTouch)
			{
				if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
				{
					hasJoystick = false;
					joystickTouch = -1;
				}
				else
				{
					sawJoystick = true;
					float radius = Mathf.Min(Screen.width, Screen.height) * 0.12f;
					Vector2 d = p - joystickOrigin;
					if (d.magnitude > radius) d = d.normalized * radius;
					joystickKnob = joystickOrigin + d;
					move += d / radius;
				}
			}
			else if (t.fingerId == lookTouch)
			{
				if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
				{
					lookTouch = -1;
				}
				else if (t.phase == TouchPhase.Moved)
				{
					Vector2 d = p - lookLast;
					lookLast = p;
					look += d * 0.12f;
				}
			}
		}
		if (!sawJoystick && hasJoystick)
		{
			hasJoystick = false;
			joystickTouch = -1;
		}
		if (controlsDisabled)
		{
			foreach (string a in ActionNames) held[a] = false;
			MoveInput = Vector2.zero;
			touchAction.Clear();
			buttonTouches.Clear();
			hasJoystick = false;
			joystickTouch = -1;
			lookTouch = -1;
			runToggle = false;
			return;
		}

		// Determine held action states from touches + keyboard.
		foreach (string a in ActionNames)
		{
			bool on = false;
			if (a == "Jump") on = jumpKey;
			else if (a == "UseItem") on = useKey;
			else if (a == "Interact") on = interactKey;
			else if (a == "Run") on = runKey || runToggle;
			else if (a == "DropItem") on = dropKey;
			else if (a == "Pause") on = pauseKey;
			else if (a == "Enter") on = enterKey;
			else if (a == "Next") on = nextKey;
			foreach (int id in buttonTouches)
			{
				if (touchAction.TryGetValue(id, out string act) && act == a)
				{
					on = true;
					if (a == "Run") on = true;
				}
			}
			if (a == "Run" && runToggle) on = true;
			held[a] = on;
		}
		if (GetActionDown("Run") && !runToggle && !runKey)
		{
			// Button toggles in the touch handler; keyboard hold does not toggle.
		}
		if (GetActionUp("Run")) { /* keep toggle */ }

		if (GetActionDown("UseItem") || GetActionDown("Interact"))
		{
			primaryClickFrame = Time.frameCount;
		}
		if (GetActionDown("Next"))
		{
			CurrentSlot = (CurrentSlot + 1) % 3;
		}

		// Desktop mouse look when no touch look is active.
		if (lookTouch < 0 && !UsingTouch)
		{
			look.x += Input.GetAxisRaw("Mouse X") * 10f;
			look.y += Input.GetAxisRaw("Mouse Y") * 10f;
		}

		if (move.sqrMagnitude > 1f) move = move.normalized;
		MoveInput = move;
		lookAccumX += look.x;
		lookAccumY += look.y;
		_ = activeTouches;
	}

	private bool controlsDisabled => !ControlsVisible || (GameControllerScript.Instance != null && (GameControllerScript.Instance.learningActive || GameControllerScript.Instance.gamePaused));

	private void RefreshAction(string b)
	{
		if (!prev.ContainsKey(b))
		{
			prev[b] = false;
			held[b] = false;
		}
	}

	private void OnGUI()
	{
		if (!ControlsVisible) return;
		if (GameControllerScript.Instance != null && (GameControllerScript.Instance.learningActive || GameControllerScript.Instance.gamePaused)) return;
		if (white == null) return;
		float unit = Mathf.Min(Screen.width, Screen.height);
		if (labelStyle == null)
		{
			labelStyle = new GUIStyle(GUI.skin.label);
			labelStyle.alignment = TextAnchor.MiddleCenter;
			labelStyle.normal.textColor = Color.white;
			labelStyle.fontStyle = FontStyle.Bold;
		}
		labelStyle.fontSize = Mathf.Max(12, Mathf.RoundToInt(unit * 0.028f));
		smallStyle = new GUIStyle(labelStyle);
		smallStyle.fontSize = Mathf.Max(10, Mathf.RoundToInt(unit * 0.020f));

		Color old = GUI.color;
		// Joystick visual.
		if (hasJoystick)
		{
			float radius = unit * 0.12f;
			DrawCircleGui(joystickOrigin, radius, new Color(1f, 1f, 1f, 0.18f));
			DrawCircleGui(joystickKnob, radius * 0.42f, new Color(1f, 1f, 1f, 0.42f));
		}
		else
		{
			Vector2 p = new Vector2(Screen.width * 0.18f, Screen.height * 0.25f);
			DrawCircleGui(p, unit * 0.10f, new Color(1f, 1f, 1f, 0.10f));
		}

		foreach (string b in TouchButtons)
		{
			if (!GetButtonRect(b, out float x0, out float y0, out float x1, out float y1)) continue;
			Rect r = new Rect(x0 * Screen.width, (1f - y1) * Screen.height, (x1 - x0) * Screen.width, (y1 - y0) * Screen.height);
			bool pressed = false;
			foreach (int id in buttonTouches)
			{
				if (touchAction.TryGetValue(id, out string act) && act == b) { pressed = true; break; }
			}
			if (b == "Pause") r = new Rect(x0 * Screen.width, (1f - y1) * Screen.height, Mathf.Max(90f, (x1 - x0) * Screen.width), Mathf.Max(42f, (y1 - y0) * Screen.height));
			GUI.color = pressed ? new Color(0.4f, 0.8f, 1f, 0.55f) : new Color(0.1f, 0.1f, 0.1f, 0.35f);
			GUI.DrawTexture(r, white);
			GUI.color = old;
			string label = b == "UseItem" ? "USE" : b == "Interact" ? "GRAB" : b == "DropItem" ? "DROP" : b == "Next" ? "ITEM" : b.ToUpperInvariant();
			GUI.Label(r, label, b == "Pause" ? smallStyle : labelStyle);
		}
		if (runToggle)
		{
			Rect r = new Rect(Screen.width * 0.62f, Screen.height * 0.50f, Screen.width * 0.16f, Screen.height * 0.04f);
			GUI.Label(r, "RUN ON", smallStyle);
		}
		GUI.color = old;
	}

	private void DrawCircleGui(Vector2 screenPos, float radius, Color color)
	{
		Vector2 gui = new Vector2(screenPos.x, Screen.height - screenPos.y);
		Color old = GUI.color;
		GUI.color = color;
		// Simple filled square approximations with rounded corners via stacked rects.
		GUI.DrawTexture(new Rect(gui.x - radius, gui.y - radius * 0.7f, radius * 2f, radius * 1.4f), white);
		GUI.DrawTexture(new Rect(gui.x - radius * 0.7f, gui.y - radius, radius * 1.4f, radius * 2f), white);
		GUI.color = old;
	}
}

using System.Collections.Generic;
using UnityEngine;

// Virtual input bridge for the COLON FIVE Android port. Every legacy Input.*
// call inside Assembly-CSharp is rewritten to this class by the prepare step.
// The values are fed by Colon5MobileControls (touch joystick, look drag,
// action buttons, slot row and the math keypad).
public static class Colon5MobileInput
{
	public static Vector2 Move;
	public static float LookDeltaX;
	public static float LookDeltaY;

	// Touch pointer used by the native in-game cursor controller (menus).
	public static bool MenuPointerActive;
	public static Vector2 MenuPointerScreen;

	public static void SetMenuPointer(bool active, Vector2 screenPos)
	{
		MenuPointerActive = active;
		MenuPointerScreen = screenPos;
	}

	// Multiplier applied to raw pixel deltas. With the default sensitivity of 2
	// this gives about 0.22 degrees of yaw per dragged pixel.
	public const float LookPixelGain = 0.11f;

	private static readonly Dictionary<string, bool> held = new Dictionary<string, bool>();
	private static readonly Dictionary<string, bool> down = new Dictionary<string, bool>();
	private static readonly Dictionary<string, bool> up = new Dictionary<string, bool>();
	private static readonly Dictionary<string, int> pulses = new Dictionary<string, int>();
	private static readonly List<string> pulseKeys = new List<string>();
	private static readonly bool[] dirs = new bool[4];
	private static readonly bool[] prevDirs = new bool[4];
	private static readonly bool[] dirDown = new bool[4];
	private static readonly bool[] dirUp = new bool[4];
	private static bool anyKey;

	public static bool anyKeyDown
	{
		get { return anyKey; }
	}

	public static Vector3 mousePosition
	{
		get { return new Vector3(Screen.width * 0.5f, Screen.height * 0.5f, 0f); }
	}

	public static void PressAnyKey()
	{
		anyKey = true;
	}

	// Called once per frame by Colon5MobileControls.Update (execution order
	// -10000) before any gameplay script runs.
	public static void BeginFrame()
	{
		down.Clear();
		up.Clear();
		for (int i = 0; i < 4; i++)
		{
			dirDown[i] = false;
			dirUp[i] = false;
		}
		anyKey = false;
		LookDeltaX = 0f;
		LookDeltaY = 0f;
		if (pulses.Count > 0)
		{
			pulseKeys.Clear();
			foreach (KeyValuePair<string, int> kv in pulses)
			{
				pulseKeys.Add(kv.Key);
			}
			for (int i = 0; i < pulseKeys.Count; i++)
			{
				string key = pulseKeys[i];
				int left = pulses[key] - 1;
				if (left <= 0)
				{
					pulses.Remove(key);
					SetAction(key, false);
				}
				else
				{
					pulses[key] = left;
				}
			}
		}
	}

	public static void AddLook(float dx, float dy)
	{
		LookDeltaX += dx;
		LookDeltaY += dy;
	}

	public static void SetAction(string action, bool isDown)
	{
		if (string.IsNullOrEmpty(action))
		{
			return;
		}
		bool wasHeld;
		held.TryGetValue(action, out wasHeld);
		if (isDown)
		{
			if (!wasHeld)
			{
				down[action] = true;
			}
			held[action] = true;
			up[action] = false;
		}
		else
		{
			if (wasHeld)
			{
				up[action] = true;
			}
			held[action] = false;
			down[action] = false;
		}
	}

	// Holds an action for a few frames so one-shot polls (InputManager
	// GetActionKey, MathGame return key, ...) reliably see it.
	public static void Pulse(string action, int frames = 2)
	{
		if (string.IsNullOrEmpty(action))
		{
			return;
		}
		SetAction(action, true);
		pulses[action] = Mathf.Max(1, frames);
	}

	public static bool ActionHeld(string action)
	{
		bool v;
		return action != null && held.TryGetValue(action, out v) && v;
	}

	public static bool ActionDown(string action)
	{
		bool v;
		return action != null && down.TryGetValue(action, out v) && v;
	}

	public static bool ActionUp(string action)
	{
		bool v;
		return action != null && up.TryGetValue(action, out v) && v;
	}

	public static void SetMove(Vector2 move)
	{
		if (move.sqrMagnitude > 1f)
		{
			move = move * (1f / Mathf.Sqrt(move.sqrMagnitude));
		}
		Move = move;
		// 0=forward, 1=backward, 2=left, 3=right (for legacy GetKey(W/A/S/D) polls)
		bool[] cur = new bool[4];
		cur[0] = move.y > 0.2f;
		cur[1] = move.y < -0.2f;
		cur[2] = move.x < -0.2f;
		cur[3] = move.x > 0.2f;
		for (int i = 0; i < 4; i++)
		{
			if (cur[i] && !prevDirs[i]) dirDown[i] = true;
			if (!cur[i] && prevDirs[i]) dirUp[i] = true;
			dirs[i] = cur[i];
			prevDirs[i] = cur[i];
		}
	}

	// ------------------------------------------------------------------ legacy Input
	public static bool GetMouseButtonDown(int button)
	{
		if (button == 0) return ActionDown("Interact");
		if (button == 1) return ActionDown("Use");
		return false;
	}

	public static bool GetMouseButton(int button)
	{
		if (button == 0) return ActionHeld("Interact");
		if (button == 1) return ActionHeld("Use");
		return false;
	}

	public static bool GetMouseButtonUp(int button)
	{
		if (button == 0) return ActionUp("Interact");
		if (button == 1) return ActionUp("Use");
		return false;
	}

	public static bool GetButtonDown(string name)
	{
		return ActionDown(MapButtonName(name));
	}

	public static bool GetButton(string name)
	{
		return ActionHeld(MapButtonName(name));
	}

	public static bool GetButtonUp(string name)
	{
		return ActionUp(MapButtonName(name));
	}

	private static string MapButtonName(string name)
	{
		if (name == "Cancel") return "Pause";
		if (name == "Fire1" || name == "MouseSubmit") return "Interact";
		if (name == "Fire2") return "Use";
		if (name == "Jump" || name == "Look Behind") return "Space";
		return name;
	}

	public static float GetAxis(string name)
	{
		if (name == "Mouse X" || name == "LookHorizontal")
		{
			return LookDeltaX * LookPixelGain;
		}
		if (name == "Mouse Y" || name == "LookVertical")
		{
			return LookDeltaY * LookPixelGain;
		}
		if (name == "Mouse ScrollWheel")
		{
			return 0f;
		}
		if (name == "Strafe" || name == "Horizontal" || name == "MoveHorizontal")
		{
			return Move.x;
		}
		if (name == "Forward" || name == "Vertical" || name == "MoveVertical")
		{
			return Move.y;
		}
		return 0f;
	}

	public static float GetAxisRaw(string name)
	{
		return GetAxis(name);
	}

	private static int DirIndex(KeyCode key)
	{
		switch ((int)key)
		{
		case 119: // W
		case 273: // UpArrow
			return 0;
		case 115: // S
		case 274: // DownArrow
			return 1;
		case 97: // A
		case 276: // LeftArrow
			return 2;
		case 100: // D
		case 275: // RightArrow
			return 3;
		default:
			return -1;
		}
	}

	private static string KeyAction(KeyCode key)
	{
		return "K" + ((int)key);
	}

	private static string KeyActionFor(KeyCode key, bool downEvent)
	{
		switch ((int)key)
		{
		case 323: // Mouse0
		case 101: // E
			return "Interact";
		case 324: // Mouse1
		case 113: // Q
			return "Use";
		case 32: // Space
			return "Space";
		case 304: // LeftShift
		case 303: // RightShift
			return "Run";
		case 27: // Escape
			return "Pause";
		case 49: // Alpha1
		case 50: // Alpha2
		case 51: // Alpha3
		case 52: // Alpha4
		case 53: // Alpha5
			return KeyAction(key);
		default:
			return KeyAction(key);
		}
	}

	public static bool GetKey(KeyCode key)
	{
		int di = DirIndex(key);
		if (di >= 0) return dirs[di];
		return ActionHeld(KeyActionFor(key, false));
	}

	public static bool GetKeyDown(KeyCode key)
	{
		int di = DirIndex(key);
		if (di >= 0) return dirDown[di];
		return ActionDown(KeyActionFor(key, true));
	}

	public static bool GetKeyUp(KeyCode key)
	{
		int di = DirIndex(key);
		if (di >= 0) return dirUp[di];
		return ActionUp(KeyActionFor(key, true));
	}

	public static bool GetKey(KeyCode key, bool _unused)
	{
		return GetKey(key);
	}

	public static bool GetKeyDown(string name)
	{
		string n = name == null ? string.Empty : name.ToLowerInvariant();
		if (n == "return" || n == "enter" || n == "keypad enter")
		{
			return ActionDown("Submit");
		}
		return false;
	}

	public static bool GetKey(string name)
	{
		string n = name == null ? string.Empty : name.ToLowerInvariant();
		if (n == "return" || n == "enter" || n == "keypad enter")
		{
			return ActionHeld("Submit");
		}
		return false;
	}

	public static bool GetKeyUp(string name)
	{
		string n = name == null ? string.Empty : name.ToLowerInvariant();
		if (n == "return" || n == "enter" || n == "keypad enter")
		{
			return ActionUp("Submit");
		}
		return false;
	}

	public static void ClearAll()
	{
		Move = Vector2.zero;
		LookDeltaX = 0f;
		LookDeltaY = 0f;
		MenuPointerActive = false;
		MenuPointerScreen = Vector2.zero;
		anyKey = false;
		held.Clear();
		down.Clear();
		up.Clear();
		pulses.Clear();
		for (int i = 0; i < 4; i++)
		{
			dirs[i] = false;
			prevDirs[i] = false;
			dirDown[i] = false;
			dirUp[i] = false;
		}
	}

	public static void SetSubmit(bool isDown)
	{
		SetAction("Submit", isDown);
	}
}

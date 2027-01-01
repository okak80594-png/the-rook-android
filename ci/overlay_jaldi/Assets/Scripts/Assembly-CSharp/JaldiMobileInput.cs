using System.Collections.Generic;
using UnityEngine;

// Virtual input bridge for the Jaldi Android port. Legacy UnityEngine.Input
// calls in the original Jaldi scripts are redirected here by ci/jaldi_prepare.py.
public static class JaldiMobileInput
{
	public static Vector2 Move;
	public static float LookDeltaX;
	public static float LookDeltaY;

	private static readonly Dictionary<string, bool> held = new Dictionary<string, bool>();
	private static readonly Dictionary<string, bool> down = new Dictionary<string, bool>();
	private static readonly Dictionary<string, bool> up = new Dictionary<string, bool>();
	private static readonly bool[] dirs = new bool[4];
	private static readonly bool[] prevDirs = new bool[4];
	private static readonly bool[] dirDown = new bool[4];
	private static readonly bool[] dirUp = new bool[4];
	private static bool anyKeyPulse;

	public static bool anyKeyDown
	{
		get { return anyKeyPulse; }
	}

	public static bool anyKey
	{
		get
		{
			if (anyKeyPulse) return true;
			if (Move.sqrMagnitude > 0.01f) return true;
			foreach (KeyValuePair<string, bool> kv in held)
			{
				if (kv.Value) return true;
			}
			return false;
		}
	}

	public static Vector3 mousePosition
	{
		get { return new Vector3(Screen.width * 0.5f, Screen.height * 0.5f, 0f); }
	}

	public static void PressAnyKey()
	{
		anyKeyPulse = true;
	}

	// Called once per frame at the start of the controller's LateUpdate before
	// feeding the next frame's state.
	public static void BeginFrame()
	{
		down.Clear();
		up.Clear();
		for (int i = 0; i < 4; i++)
		{
			dirDown[i] = false;
			dirUp[i] = false;
		}
		anyKeyPulse = false;
		LookDeltaX = 0f;
		LookDeltaY = 0f;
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
				anyKeyPulse = true;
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
		// Keep analog magnitude for Jaldi's AnalogMove mode, but clamp to 1 and
		// apply a small dead zone.
		float mag = move.magnitude;
		if (mag < 0.08f)
		{
			move = Vector2.zero;
		}
		else if (mag > 1f)
		{
			move = move / mag;
		}
		Move = move;

		// 0=forward, 1=backward, 2=left, 3=right (used by HandController W/A/S/D)
		bool[] cur = new bool[4];
		cur[0] = move.y > 0.30f;
		cur[1] = move.y < -0.30f;
		cur[2] = move.x < -0.30f;
		cur[3] = move.x > 0.30f;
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
		if (name == "Fire1") return "Interact";
		if (name == "Fire2") return "Use";
		if (name == "Run") return "Run";
		if (name == "Look Behind" || name == "LookBehind") return "Look";
		if (name == "Jump") return "Jump";
		return name;
	}

	public static float GetAxis(string name)
	{
		if (name == "Mouse X" || name == "LookHorizontal") return LookDeltaX;
		if (name == "Mouse Y" || name == "LookVertical") return LookDeltaY;
		if (name == "Mouse ScrollWheel") return 0f;
		if (name == "Strafe" || name == "Horizontal" || name == "MoveHorizontal") return Move.x;
		if (name == "Forward" || name == "Vertical" || name == "MoveVertical") return Move.y;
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
		case 97:  // A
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
		switch ((int)key)
		{
		case 323: // Mouse0
			return "Interact";
		case 324: // Mouse1
			return "Use";
		case 32: // Space
			return "Jump";
		case 304: // LeftShift
		case 303: // RightShift
			return "Run";
		case 27: // Escape
			return "Pause";
		case 101: // E
			return "Interact";
		case 113: // Q
			return "Use";
		case 49: // Alpha1
			return "Slot0";
		case 50: // Alpha2
			return "Slot1";
		case 51: // Alpha3
			return "Slot2";
		case 52: // Alpha4
			return "Slot3";
		case 53: // Alpha5
			return "Slot4";
		case 13:  // Return
		case 271: // KeypadEnter
			return "Submit";
		default:
			return null;
		}
	}

	public static bool GetKey(KeyCode key)
	{
		int di = DirIndex(key);
		if (di >= 0) return dirs[di];
		string a = KeyAction(key);
		if (a != null) return ActionHeld(a);
		return false;
	}

	public static bool GetKeyDown(KeyCode key)
	{
		// Pause is driven by the Pause action; do not let Escape immediately
		// unpause in the same update cycle.
		if ((int)key == 27) return false;
		int di = DirIndex(key);
		if (di >= 0) return dirDown[di];
		string a = KeyAction(key);
		if (a != null) return ActionDown(a);
		return false;
	}

	public static bool GetKeyUp(KeyCode key)
	{
		int di = DirIndex(key);
		if (di >= 0) return dirUp[di];
		string a = KeyAction(key);
		if (a != null) return ActionUp(a);
		return false;
	}

	public static bool GetKey(KeyCode key, bool _unused)
	{
		return GetKey(key);
	}

	private static string NameAction(string name)
	{
		string n = name == null ? string.Empty : name.ToLowerInvariant();
		if (n == "return" || n == "enter" || n == "keypad enter") return "Submit";
		if (n == "escape") return "Pause";
		return null;
	}

	public static bool GetKeyDown(string name)
	{
		string a = NameAction(name);
		return a != null && ActionDown(a);
	}

	public static bool GetKey(string name)
	{
		string a = NameAction(name);
		return a != null && ActionHeld(a);
	}

	public static bool GetKeyUp(string name)
	{
		string a = NameAction(name);
		return a != null && ActionUp(a);
	}

	public static void ClearAll()
	{
		Move = Vector2.zero;
		LookDeltaX = 0f;
		LookDeltaY = 0f;
		anyKeyPulse = false;
		held.Clear();
		down.Clear();
		up.Clear();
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

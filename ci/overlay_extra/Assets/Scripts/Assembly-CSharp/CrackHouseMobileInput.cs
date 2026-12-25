using System.Collections.Generic;
using UnityEngine;

// Virtual input bridge: CF2 touch controls + Rewired shim + legacy Input.*
// (all legacy Input calls in Assembly-CSharp are rewritten to this class).
public static class CrackHouseMobileInput
{
	public static Vector2 Move;
	public static float LookDeltaX;
	public static float LookDeltaY;
	public static Vector3 mousePosition;

	private static readonly Dictionary<string, bool> held = new Dictionary<string, bool>();
	private static readonly Dictionary<string, bool> down = new Dictionary<string, bool>();
	private static readonly Dictionary<string, bool> up = new Dictionary<string, bool>();
	private static readonly bool[] dirs = new bool[4];
	private static readonly bool[] prevDirs = new bool[4];
	private static readonly bool[] dirDown = new bool[4];
	private static readonly bool[] dirUp = new bool[4];
	private static bool anyKey;

	public static bool anyKeyDown
	{
		get { return anyKey; }
	}

	public static void PressAnyKey()
	{
		anyKey = true;
	}

	// Called once per frame before sampling the current control state.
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
		// 0=up, 1=down, 2=left, 3=right
		bool[] cur = new bool[4];
		cur[0] = move.y > 0.35f;
		cur[1] = move.y < -0.35f;
		cur[2] = move.x < -0.35f;
		cur[3] = move.x > 0.35f;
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
		if (name == "Jump" || name == "Look Behind") return "LookBehind";
		return name;
	}

	public static float GetAxis(string name)
	{
		if (name == "Mouse X" || name == "LookHorizontal")
		{
			return LookDeltaX;
		}
		if (name == "Mouse Y" || name == "LookVertical")
		{
			return LookDeltaY;
		}
		if (name == "Mouse ScrollWheel")
		{
			return 0f;
		}
		if (name == "MoveHorizontal" || name == "Strafe" || name == "Debug Horizontal")
		{
			return Move.x;
		}
		if (name == "MoveVertical" || name == "Forward")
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
		switch (key)
		{
		case KeyCode.W:
		case KeyCode.UpArrow:
			return 0;
		case KeyCode.S:
		case KeyCode.DownArrow:
			return 1;
		case KeyCode.A:
		case KeyCode.LeftArrow:
			return 2;
		case KeyCode.D:
		case KeyCode.RightArrow:
			return 3;
		default:
			return -1;
		}
	}

	public static bool GetKey(KeyCode key)
	{
		int di = DirIndex(key);
		if (di >= 0) return dirs[di];
		switch (key)
		{
		case KeyCode.Mouse0:
		case KeyCode.E:
		case KeyCode.Return:
		case KeyCode.KeypadEnter:
		case KeyCode.Z:
		case KeyCode.Space:
			return ActionHeld("Interact");
		case KeyCode.Mouse1:
			return ActionHeld("Use");
		case KeyCode.Q:
			return ActionHeld("Drop");
		case KeyCode.Tab:
			return ActionHeld("Tab");
		case KeyCode.M:
			return ActionHeld("Map");
		case KeyCode.Escape:
		case KeyCode.X:
			return ActionHeld("Pause");
		case KeyCode.LeftShift:
		case KeyCode.RightShift:
			return ActionHeld("Run");
		default:
			return false;
		}
	}

	public static bool GetKeyDown(KeyCode key)
	{
		int di = DirIndex(key);
		if (di >= 0) return dirDown[di];
		switch (key)
		{
		case KeyCode.Mouse0:
		case KeyCode.E:
		case KeyCode.Return:
		case KeyCode.KeypadEnter:
		case KeyCode.Z:
		case KeyCode.Space:
			return ActionDown("Interact");
		case KeyCode.Mouse1:
			return ActionDown("Use");
		case KeyCode.Q:
			return ActionDown("Drop");
		case KeyCode.Tab:
			return ActionDown("Tab");
		case KeyCode.M:
			return ActionDown("Map");
		case KeyCode.Escape:
		case KeyCode.X:
			return ActionDown("Pause");
		case KeyCode.LeftShift:
		case KeyCode.RightShift:
			return ActionDown("Run");
		default:
			return false;
		}
	}

	public static bool GetKeyUp(KeyCode key)
	{
		int di = DirIndex(key);
		if (di >= 0) return dirUp[di];
		switch (key)
		{
		case KeyCode.Mouse0:
		case KeyCode.E:
		case KeyCode.Return:
		case KeyCode.KeypadEnter:
		case KeyCode.Z:
		case KeyCode.Space:
			return ActionUp("Interact");
		case KeyCode.Mouse1:
			return ActionUp("Use");
		case KeyCode.Q:
			return ActionUp("Drop");
		case KeyCode.Tab:
			return ActionUp("Tab");
		case KeyCode.M:
			return ActionUp("Map");
		case KeyCode.Escape:
		case KeyCode.X:
			return ActionUp("Pause");
		case KeyCode.LeftShift:
		case KeyCode.RightShift:
			return ActionUp("Run");
		default:
			return false;
		}
	}

	// ------------------------------------------------------------------ Rewired shim API
	public static float RewiredAxis(string action)
	{
		if (action == "LookHorizontal") return LookDeltaX;
		if (action == "LookVertical") return LookDeltaY;
		if (action == "Mouse X") return LookDeltaX;
		if (action == "Mouse Y") return LookDeltaY;
		if (action == "MoveHorizontal" || action == "Strafe" || action == "Debug Horizontal") return Move.x;
		if (action == "MoveVertical" || action == "Forward") return Move.y;
		return 0f;
	}

	public static bool RewiredButton(string action)
	{
		if (action == "Jump") return ActionHeld("Jump");
		if (action == "Look Behind") return ActionHeld("LookBehind");
		if (action == "Skip" || action == "Enter" || action == "Confirm Potion" || action == "Pet" || action == "Shoot") return ActionHeld("Interact");
		if (action == "Back") return ActionHeld("Pause");
		if (action == "MenuUp") return dirs[0];
		if (action == "MenuDown") return dirs[1];
		if (action == "MenuLeft") return dirs[2];
		if (action == "MenuRight") return dirs[3];
		return ActionHeld(action);
	}

	public static bool RewiredButtonDown(string action)
	{
		if (action == "Jump") return ActionDown("Jump");
		if (action == "Look Behind") return ActionDown("LookBehind");
		if (action == "Skip" || action == "Enter" || action == "Confirm Potion" || action == "Pet" || action == "Shoot") return ActionDown("Interact");
		if (action == "Back") return ActionDown("Pause");
		if (action == "MenuUp") return dirDown[0];
		if (action == "MenuDown") return dirDown[1];
		if (action == "MenuLeft") return dirDown[2];
		if (action == "MenuRight") return dirDown[3];
		return ActionDown(action);
	}

	public static bool RewiredButtonUp(string action)
	{
		if (action == "Jump") return ActionUp("Jump");
		if (action == "Look Behind") return ActionUp("LookBehind");
		if (action == "Skip" || action == "Enter" || action == "Confirm Potion" || action == "Pet" || action == "Shoot") return ActionUp("Interact");
		if (action == "Back") return ActionUp("Pause");
		if (action == "MenuUp") return dirUp[0];
		if (action == "MenuDown") return dirUp[1];
		if (action == "MenuLeft") return dirUp[2];
		if (action == "MenuRight") return dirUp[3];
		return ActionUp(action);
	}

	public static void ClearAll()
	{
		Move = Vector2.zero;
		LookDeltaX = 0f;
		LookDeltaY = 0f;
		anyKey = false;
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
}

using System.Collections.Generic;
using UnityEngine;

// Virtual input state fed by the runtime touch controls and read by the
// restored Raldi scripts (InputManager / PlayerScript / click interactions).
public static class RaldiMobileInput
{
	public static Vector2 Move;
	public static float LookDeltaX;
	public static bool RunToggle;

	private static readonly Dictionary<string, bool> down = new Dictionary<string, bool>();
	private static readonly Dictionary<string, bool> held = new Dictionary<string, bool>();
	private static readonly Dictionary<string, bool> up = new Dictionary<string, bool>();
	private static readonly bool[] slotDown = new bool[5];
	private static int primaryClickTick = -1;
	private static int tick = 0;

	public static void SetAction(string action, bool isDown)
	{
		if (string.IsNullOrEmpty(action))
		{
			return;
		}
		if (isDown)
		{
			bool wasHeld;
			held.TryGetValue(action, out wasHeld);
			if (!wasHeld)
			{
				down[action] = true;
			}
			held[action] = true;
			up[action] = false;
		}
		else
		{
			bool wasHeld;
			if (held.TryGetValue(action, out wasHeld) && wasHeld)
			{
				up[action] = true;
			}
			held[action] = false;
		}
	}

	public static bool ConsumeDown(string action)
	{
		bool value;
		if (action != null && down.TryGetValue(action, out value) && value)
		{
			down[action] = false;
			return true;
		}
		return false;
	}

	public static bool IsHeld(string action)
	{
		bool value;
		return action != null && held.TryGetValue(action, out value) && value;
	}

	public static bool ConsumeUp(string action)
	{
		bool value;
		if (action != null && up.TryGetValue(action, out value) && value)
		{
			up[action] = false;
			return true;
		}
		return false;
	}

	public static void PressSlot(int index)
	{
		if (index >= 0 && index < slotDown.Length)
		{
			slotDown[index] = true;
		}
	}

	public static bool ConsumeSlot(int index)
	{
		if (index >= 0 && index < slotDown.Length && slotDown[index])
		{
			slotDown[index] = false;
			return true;
		}
		return false;
	}

	public static void Tick()
	{
		tick++;
	}

	public static void TriggerPrimaryClick()
	{
		// Triggered from the CF2 LateUpdate snapshot, consumed by Update next frame.
		primaryClickTick = tick + 1;
	}

	public static bool PrimaryClickFrame()
	{
		return primaryClickTick == tick;
	}

	// Unified "left click / Interact" for world scripts. On mobile Android
	// synthesizes legacy Mouse0 events for EVERY touch (including ITEM, HUD
	// slots, joystick), which caused double triggers and instant item use.
	// On mobile only the CF2 Interaction button may produce primary clicks.
	public static bool PrimaryClickDown()
	{
		if (PrimaryClickFrame())
		{
			return true;
		}
		if (Input.touchSupported)
		{
			return false;
		}
		return Input.GetMouseButtonDown(0);
	}

	public static bool ConfirmDown()
	{
		if (UnityEngine.Input.GetKeyDown(KeyCode.Return) || UnityEngine.Input.GetKeyDown(KeyCode.KeypadEnter) || UnityEngine.Input.GetKeyDown(KeyCode.Space))
		{
			return true;
		}
		if (PrimaryClickDown())
		{
			return true;
		}
		int tc = UnityEngine.Input.touchCount;
		for (int i = 0; i < tc; i++)
		{
			if (UnityEngine.Input.GetTouch(i).phase == TouchPhase.Began)
			{
				return true;
			}
		}
		return false;
	}

	public static float ConsumeLookX()
	{
		float value = LookDeltaX;
		LookDeltaX = 0f;
		return value;
	}

	public static void ClearAll()
	{
		Move = Vector2.zero;
		LookDeltaX = 0f;
		RunToggle = false;
		down.Clear();
		held.Clear();
		up.Clear();
		for (int i = 0; i < slotDown.Length; i++)
		{
			slotDown[i] = false;
		}
		primaryClickTick = -1;
	}
}

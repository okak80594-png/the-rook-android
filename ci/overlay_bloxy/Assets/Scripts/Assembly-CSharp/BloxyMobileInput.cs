using System.Collections.Generic;
using UnityEngine;

// Virtual input state fed by the Control Freak 2 rig and read by
// BloxyInputManager. Keeps touch input independent of OnGUI controls.
public static class BloxyMobileInput
{
	public static bool Active;
	public static Vector2 Move;

	private static float lookX;
	private static float lookY;
	private static readonly Dictionary<string, bool> held = new Dictionary<string, bool>();
	private static readonly bool[] slotDown = new bool[3];

	public static void SetAction(string action, bool isDown)
	{
		if (string.IsNullOrEmpty(action))
		{
			return;
		}
		held[action] = isDown;
	}

	public static bool IsHeld(string action)
	{
		if (string.IsNullOrEmpty(action))
		{
			return false;
		}
		return held.TryGetValue(action, out bool value) && value;
	}

	public static void SetLook(float x, float y)
	{
		lookX = x;
		lookY = y;
	}

	public static float ConsumeLookX()
	{
		float v = lookX;
		lookX = 0f;
		return v;
	}

	public static float ConsumeLookY()
	{
		float v = lookY;
		lookY = 0f;
		return v;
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

	public static void ClearAll()
	{
		Active = false;
		Move = Vector2.zero;
		lookX = 0f;
		lookY = 0f;
		held.Clear();
		for (int i = 0; i < slotDown.Length; i++)
		{
			slotDown[i] = false;
		}
	}
}

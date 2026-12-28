using UnityEngine;
using UnityEngine.UI;

// Small helpers used by the patched game scripts so a missing virtual-cursor
// object (the Android port disables the software cursor) can never throw.
public static class Colon5MobileUtil
{
	public static void SetCursorImage(bool value)
	{
		GameObject go = GameObject.FindGameObjectWithTag("Cursor");
		if (go == null)
		{
			return;
		}
		Image img = go.GetComponent<Image>();
		if (img != null)
		{
			img.enabled = value;
		}
	}

	public static void DisableFollowCursor()
	{
		CursorFollowScript c = Object.FindObjectOfType<CursorFollowScript>();
		if (c == null)
		{
			return;
		}
		Image img = c.GetComponent<Image>();
		if (img != null)
		{
			img.enabled = false;
		}
	}
}

using UnityEngine;

public static class CursorTracker
{
	public static Texture2D currentCursor;

	public static Vector2 hotspot;

	public static CursorMode mode;

	public static void SetCursor(Texture2D texture, Vector2 hotspot, CursorMode cursorMode)
	{
		currentCursor = texture;
		CursorTracker.hotspot = hotspot;
		mode = cursorMode;
		Cursor.SetCursor(texture, hotspot, cursorMode);
	}

	public static void RestoreCursor()
	{
		Cursor.SetCursor(currentCursor, hotspot, mode);
	}
}

using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

// Tiny runtime diagnostics overlay: hidden normally, auto-appears when an
// exception/save error is reported, and shows one status line on the Warning /
// SaveFileSelection scenes while testing UI touches.
public sealed class CrackHouseDiagnostics : MonoBehaviour
{
	private static readonly List<string> errors = new List<string>();
	private static bool hooked;
	private static string lastTap = "-";
	private static string lastHit = "-";
	private GUIStyle style;

	public static bool ForceVisible;

	private void Awake()
	{
		if (!hooked)
		{
			hooked = true;
			Application.logMessageReceived += OnLog;
		}
	}

	private void OnDestroy()
	{
		Application.logMessageReceived -= OnLog;
		hooked = false;
	}

	private static void OnLog(string condition, string stackTrace, LogType type)
	{
		if (type == LogType.Exception)
		{
			ReportError(condition);
		}
	}

	public static void ReportError(string msg)
	{
		try
		{
			if (string.IsNullOrEmpty(msg))
			{
				return;
			}
			msg = msg.Replace('\n', ' ').Replace('\r', ' ');
			if (msg.Length > 140)
			{
				msg = msg.Substring(0, 140);
			}
			if (errors.Contains(msg))
			{
				return;
			}
			errors.Add(msg);
			if (errors.Count > 5)
			{
				errors.RemoveAt(0);
			}
			Debug.LogWarning("[CH diag] " + msg);
		}
		catch (Exception)
		{
		}
	}

	private void Update()
	{
		try
		{
			int tc = UnityEngine.Input.touchCount;
			if (tc > 0)
			{
				for (int i = 0; i < tc; i++)
				{
					Touch t = UnityEngine.Input.GetTouch(i);
					if (t.phase == TouchPhase.Began)
					{
						lastTap = string.Format("({0:0},{1:0})", t.position.x, Screen.height - t.position.y);
						lastHit = RaycastName(t.position);
						break;
					}
				}
			}
		}
		catch (Exception)
		{
		}
	}

	private static string RaycastName(Vector2 screenPos)
	{
		if (EventSystem.current == null)
		{
			return "noES";
		}
		PointerEventData ped = new PointerEventData(EventSystem.current);
		ped.position = screenPos;
		List<RaycastResult> results = new List<RaycastResult>();
		EventSystem.current.RaycastAll(ped, results);
		if (results.Count == 0)
		{
			return "none";
		}
		RaycastResult r = results[0];
		if (r.gameObject == null)
		{
			return "null";
		}
		string nm = r.gameObject.name;
		if (r.gameObject.GetComponent<UnityEngine.UI.Button>() != null)
		{
			nm = "Button:" + nm;
		}
		else if (r.gameObject.GetComponent<UnityEngine.UI.Toggle>() != null)
		{
			nm = "Toggle:" + nm;
		}
		return nm;
	}

	private bool ShouldShow()
	{
		if (ForceVisible || errors.Count > 0)
		{
			return true;
		}
		if (PlayerPrefs.GetInt("CHDiag", 0) == 1)
		{
			return true;
		}
		string scene = SceneManager.GetActiveScene().name;
		return scene == "Warning" || scene == "SaveFileSelection";
	}

	private void OnGUI()
	{
		if (!ShouldShow())
		{
			return;
		}
		try
		{
			if (style == null)
			{
				style = new GUIStyle(GUI.skin.label);
				style.fontSize = Mathf.Max(12, Mathf.RoundToInt(Screen.height * 0.0185f));
				style.wordWrap = true;
				style.normal.textColor = new Color(1f, 0.95f, 0.55f, 1f);
			}
			StringBuilder sb = new StringBuilder();
			Scene scene = SceneManager.GetActiveScene();
			sb.Append("CH diag | ").Append(scene.name);
			sb.Append(" | ES=").Append(EventSystem.current != null ? "ok" : "NULL");
			sb.Append(" | tap=").Append(lastTap).Append(" hit=").Append(lastHit);
			for (int i = 0; i < errors.Count; i++)
			{
				sb.Append("\nERR: ").Append(errors[i]);
			}
			float h = style.fontSize * 2.1f + errors.Count * style.fontSize * 1.5f;
			Rect r = new Rect(0f, Screen.height - h, Screen.width, h);
			GUI.color = new Color(0f, 0f, 0f, 0.62f);
			GUI.DrawTexture(r, Texture2D.whiteTexture);
			GUI.color = Color.white;
			GUI.Label(new Rect(8f, r.y + 3f, r.width - 16f, r.height - 6f), sb.ToString(), style);
		}
		catch (Exception)
		{
		}
	}
}

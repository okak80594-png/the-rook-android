using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

// Captures the last script exception/error and writes a small log file to the
// app's OBB folder (Download/../obb/com.narezany.crackhouse/crackhouse-log.txt)
// so crashes can be diagnosed on a phone without logcat. Also keeps the last
// error in PlayerPrefs and shows a dismissible banner on the main menu.
public sealed class CrackHouseCrashGuard : MonoBehaviour
{
	private const string PrefCrash = "CrackHouseLastCrashV1";
	private const string LogFileName = "crackhouse-log.txt";

	private static bool hooked;
	private static CrackHouseCrashGuard instance;
	private static readonly List<string> recent = new List<string>();
	private static string logText = "";
	private static string logPath;
	private static string lastSavedKey = "";
	private static float lastSaveAt = -10f;

	private static string bannerText = "";
	private static bool bannerVisible;
	private static bool detailsOpen;
	private static int errorCount;
	private static GUIStyle textStyle;
	private static int textStyleSize;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
	private static void Init()
	{
		if (!hooked)
		{
			hooked = true;
			Application.logMessageReceived += OnLog;
			SceneManager.sceneLoaded += OnSceneLoaded;
			Note("app start");
		}
		if (instance == null)
		{
			GameObject go = new GameObject("CrackHouseCrashGuard");
			go.hideFlags = HideFlags.HideInHierarchy;
			Object.DontDestroyOnLoad(go);
			instance = go.AddComponent<CrackHouseCrashGuard>();
		}
	}

	private void Awake()
	{
		if (string.IsNullOrEmpty(bannerText))
		{
			bannerText = PlayerPrefs.GetString(PrefCrash, "");
			bannerVisible = !string.IsNullOrEmpty(bannerText);
		}
	}

	private static string ResolveLogPath()
	{
		if (logPath != null)
		{
			return logPath;
		}
		try
		{
			string p = "/storage/emulated/0/Android/obb/" + Application.identifier + "/" + LogFileName;
			File.WriteAllText(p, "");
			logPath = p;
			return logPath;
		}
		catch (System.Exception)
		{
		}
		try
		{
			string p2 = Path.Combine(Application.persistentDataPath, LogFileName);
			File.WriteAllText(p2, "");
			logPath = p2;
			return logPath;
		}
		catch (System.Exception)
		{
		}
		logPath = "";
		return "";
	}

	private static void AppendFile(string line)
	{
		try
		{
			if (string.IsNullOrEmpty(line))
			{
				return;
			}
			logText += line + "\n";
			if (logText.Length > 9000)
			{
				logText = logText.Substring(logText.Length - 9000);
			}
			string p = ResolveLogPath();
			if (!string.IsNullOrEmpty(p))
			{
				File.WriteAllText(p, logText);
			}
		}
		catch (System.Exception)
		{
		}
	}

	public static void Note(string message)
	{
		try
		{
			string sc = "?";
			try { sc = SceneManager.GetActiveScene().name; } catch (System.Exception) { }
			AppendFile("[" + System.DateTime.Now.ToString("HH:mm:ss") + "] [" + sc + "] " + message);
		}
		catch (System.Exception)
		{
		}
	}

	private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
	{
		Note("sceneLoaded: " + scene.name);
	}

	private static void OnLog(string condition, string stackTrace, LogType type)
	{
		if (type != LogType.Exception && type != LogType.Error && type != LogType.Assert)
		{
			return;
		}
		try
		{
			string sceneName = "?";
			try { sceneName = SceneManager.GetActiveScene().name; } catch (System.Exception) { }
			string msg = condition ?? "";
			string st = stackTrace ?? "";
			string key = msg + "\n" + st;
			string entry = "[" + System.DateTime.Now.ToString("HH:mm:ss") + "] [" + sceneName + "] " + msg;
			if (st.Length > 0)
			{
				entry += "\n" + st;
			}
			if (entry.Length > 1700)
			{
				entry = entry.Substring(0, 1700) + "...";
			}
			errorCount++;
			recent.Add(entry);
			if (recent.Count > 12)
			{
				recent.RemoveAt(0);
			}
			bannerText = entry;
			bannerVisible = true;
			detailsOpen = false;
			float now = Time.realtimeSinceStartup;
			bool isException = type == LogType.Exception;
			if (key != lastSavedKey && (now - lastSaveAt >= 1.5f || isException))
			{
				lastSavedKey = key;
				lastSaveAt = now;
				PlayerPrefs.SetString(PrefCrash, entry);
				PlayerPrefs.Save();
				AppendFile("ERROR(" + type + "): " + entry);
			}
		}
		catch (System.Exception)
		{
		}
	}

	private void OnGUI()
	{
		if (!bannerVisible || string.IsNullOrEmpty(bannerText))
		{
			return;
		}
		string sc = "";
		try { sc = SceneManager.GetActiveScene().name; } catch (System.Exception) { }
		if (sc != "MainMenu")
		{
			// Outside the main menu only a small corner button is shown so
			// error spam does not cover the game.
			if (GUI.Button(new Rect(6f, 6f, Mathf.Max(54f, Screen.height * 0.09f), Mathf.Max(34f, Screen.height * 0.06f)), "ERR " + errorCount))
			{
				detailsOpen = !detailsOpen;
			}
			if (!detailsOpen)
			{
				return;
			}
		}
		float w = Mathf.Min(Screen.width * 0.78f, 1400f);
		float h = Mathf.Min(Screen.height * 0.46f, 760f);
		Rect box = new Rect(Screen.width * 0.015f, Screen.height * 0.025f, w, h);
		Color oldBg = GUI.backgroundColor;
		GUI.backgroundColor = new Color(0f, 0f, 0f, 0.86f);
		GUI.Box(box, GUIContent.none);
		GUI.backgroundColor = oldBg;
		int size = Mathf.Max(12, Mathf.RoundToInt(Screen.height / 44f));
		if (textStyle == null || textStyleSize != size)
		{
			textStyle = new GUIStyle(GUI.skin.label);
			textStyle.fontSize = size;
			textStyle.wordWrap = true;
			textStyle.richText = false;
			textStyle.alignment = TextAnchor.UpperLeft;
			textStyle.normal.textColor = new Color(1f, 0.84f, 0.55f, 1f);
			textStyleSize = size;
		}
		GUILayout.BeginArea(new Rect(box.x + 12f, box.y + 10f, box.width - 24f, box.height - 20f));
		GUILayout.Label("Last error (dismiss to clear):", textStyle);
		GUILayout.Label(bannerText, textStyle);
		GUILayout.FlexibleSpace();
		if (GUILayout.Button("Dismiss", GUILayout.Height(Mathf.Max(48f, Screen.height * 0.09f))))
		{
			bannerVisible = false;
			detailsOpen = false;
			bannerText = "";
			lastSavedKey = "";
			PlayerPrefs.DeleteKey(PrefCrash);
			PlayerPrefs.Save();
		}
		GUILayout.EndArea();
	}
}

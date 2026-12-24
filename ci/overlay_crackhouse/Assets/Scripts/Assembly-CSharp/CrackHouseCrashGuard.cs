using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

// Silent diagnostic logger. It never draws anything on screen and never writes
// PlayerPrefs. Exceptions are de-duplicated and flushed to the OBB folder in
// throttled batches, so repeated logging can never tank the frame rate again.
public sealed class CrackHouseCrashGuard : MonoBehaviour
{
	private const string PrefCrash = "CrackHouseLastCrashV1";
	private const string LogFileName = "crackhouse-log.txt";
	private const int MaxUniqueErrors = 40;
	private const int MaxPendingLines = 200;
	private const float FlushInterval = 0.75f;

	private static bool hooked;
	private static CrackHouseCrashGuard instance;
	private static readonly HashSet<string> seenErrors = new HashSet<string>();
	private static readonly List<string> pending = new List<string>(64);
	private static readonly StringBuilder builder = new StringBuilder(2048);
	private static string logPath;
	private static bool logPathReady;
	private static float nextFlush;
	private static int uniqueErrors;
	private static int dropped;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
	private static void Init()
	{
		if (!hooked)
		{
			hooked = true;
			Application.logMessageReceived += OnLog;
			SceneManager.sceneLoaded += OnSceneLoaded;
			DeleteOldBannerPref();
			Note("app start");
		}
		if (instance == null)
		{
			GameObject go = new GameObject("CrackHouseCrashGuard");
			go.hideFlags = HideFlags.HideInHierarchy;
			UnityEngine.Object.DontDestroyOnLoad(go);
			instance = go.AddComponent<CrackHouseCrashGuard>();
		}
	}

	private static void DeleteOldBannerPref()
	{
		try
		{
			if (PlayerPrefs.HasKey(PrefCrash))
			{
				PlayerPrefs.DeleteKey(PrefCrash);
				PlayerPrefs.Save();
			}
		}
		catch (Exception)
		{
		}
	}

	private static string ResolveLogPath()
	{
		if (logPathReady)
		{
			return logPath;
		}
		logPathReady = true;
		logPath = "";
		try
		{
			string p = "/storage/emulated/0/Android/obb/" + Application.identifier + "/" + LogFileName;
			File.WriteAllText(p, "");
			logPath = p;
			return logPath;
		}
		catch (Exception)
		{
		}
		try
		{
			string p2 = Path.Combine(Application.persistentDataPath, LogFileName);
			File.WriteAllText(p2, "");
			logPath = p2;
		}
		catch (Exception)
		{
			logPath = "";
		}
		return logPath;
	}

	private static void Enqueue(string line)
	{
		if (string.IsNullOrEmpty(line))
		{
			return;
		}
		if (pending.Count >= MaxPendingLines)
		{
			pending.RemoveAt(0);
			dropped++;
		}
		pending.Add(line);
	}

	public static void Note(string message)
	{
		try
		{
			string sc = "?";
			try { sc = SceneManager.GetActiveScene().name; } catch (Exception) { }
			Enqueue("[" + DateTime.Now.ToString("HH:mm:ss") + "] [" + sc + "] " + message);
		}
		catch (Exception)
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
			string msg = condition ?? "";
			string st = stackTrace ?? "";
			string key = msg + "\n" + st;
			if (seenErrors.Contains(key))
			{
				return;
			}
			if (uniqueErrors >= MaxUniqueErrors)
			{
				return;
			}
			seenErrors.Add(key);
			uniqueErrors++;
			string sceneName = "?";
			try { sceneName = SceneManager.GetActiveScene().name; } catch (Exception) { }
			string entry = "[" + DateTime.Now.ToString("HH:mm:ss") + "] [" + sceneName + "] ERROR(" + type + "): " + msg;
			if (st.Length > 0)
			{
				entry += "\n" + st;
			}
			if (entry.Length > 1200)
			{
				entry = entry.Substring(0, 1200) + "...";
			}
			Enqueue(entry);
		}
		catch (Exception)
		{
		}
	}

	private void Update()
	{
		if (pending.Count == 0)
		{
			return;
		}
		float now = Time.unscaledTime;
		if (pending.Count < MaxPendingLines && now < nextFlush)
		{
			return;
		}
		Flush();
	}

	private static void Flush()
	{
		if (pending.Count == 0)
		{
			return;
		}
		string p = ResolveLogPath();
		if (string.IsNullOrEmpty(p))
		{
			pending.Clear();
			dropped = 0;
			return;
		}
		builder.Length = 0;
		for (int i = 0; i < pending.Count; i++)
		{
			builder.Append(pending[i]);
			builder.Append('\n');
		}
		if (dropped > 0)
		{
			builder.Append("[dropped " + dropped + " older lines]\n");
			dropped = 0;
		}
		pending.Clear();
		nextFlush = Time.unscaledTime + FlushInterval;
		try
		{
			File.AppendAllText(p, builder.ToString());
		}
		catch (Exception)
		{
			try
			{
				string p2 = Path.Combine(Application.persistentDataPath, LogFileName);
				File.AppendAllText(p2, builder.ToString());
				logPath = p2;
			}
			catch (Exception)
			{
			}
		}
	}

	private void OnApplicationQuit()
	{
		Flush();
	}

	private void OnDestroy()
	{
		if (instance == this)
		{
			Flush();
		}
	}
}

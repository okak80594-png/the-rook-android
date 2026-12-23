using System;
using System.IO;
using System.Runtime.Serialization.Formatters.Binary;
using UnityEngine;

// Android-safe replacement for the exported SaveLoadManager.
// The original used Environment.SpecialFolder.ApplicationData, which is an
// empty string on Android, so saving threw before SceneManager.LoadScene and
// LoadPlayer opened a bogus file path.
public static class SaveLoadManager
{
	private static string cachedDir;

	public static string GetCurrentPlatformPath()
	{
		if (!string.IsNullOrEmpty(cachedDir))
		{
			return cachedDir;
		}
		string path = null;
		try
		{
			path = Application.persistentDataPath;
		}
		catch (Exception)
		{
		}
		if (string.IsNullOrEmpty(path))
		{
			try
			{
				path = Application.temporaryCachePath;
			}
			catch (Exception)
			{
			}
		}
		if (string.IsNullOrEmpty(path))
		{
			path = ".";
		}
		cachedDir = path;
		return cachedDir;
	}

	private static string SavesDir()
	{
		string dir = Path.Combine(GetCurrentPlatformPath(), "RaldiSaves");
		try
		{
			Directory.CreateDirectory(dir);
		}
		catch (Exception ex)
		{
			ReportError("mkdir: " + ex.GetType().Name + ": " + ex.Message);
		}
		return dir;
	}

	public static void SavePlayer(PlayerData data)
	{
		try
		{
			if (data == null)
			{
				data = new PlayerData();
			}
			Normalize(data);
			string dir = SavesDir();
			int saveId = PlayerPrefs.GetInt("CurrentSave", 0);
			string path = Path.Combine(dir, saveId + ".raldi");
			byte[] bytes;
			BinaryFormatter formatter = new BinaryFormatter();
			using (MemoryStream ms = new MemoryStream())
			{
				formatter.Serialize(ms, data);
				bytes = ms.ToArray();
			}
			string tmp = path + ".tmp";
			File.WriteAllBytes(tmp, bytes);
			if (File.Exists(path))
			{
				File.Delete(path);
			}
			File.Move(tmp, path);
			Debug.Log("[CrackHouseSave] saved " + saveId + " (" + bytes.Length + " bytes)");
		}
		catch (Exception ex)
		{
			ReportError("save: " + ex.GetType().Name + ": " + ex.Message);
		}
		try
		{
			PlayerStats ps = UnityEngine.Object.FindObjectOfType<PlayerStats>();
			if (ps != null && ps.showLoadIndication && ps.loadIndication != null)
			{
				UnityEngine.Object.Instantiate(ps.loadIndication);
			}
		}
		catch (Exception)
		{
		}
	}

	public static PlayerData LoadPlayer(int saveid)
	{
		try
		{
			string path = Path.Combine(SavesDir(), saveid + ".raldi");
			if (!File.Exists(path))
			{
				return NewData();
			}
			byte[] bytes = File.ReadAllBytes(path);
			if (bytes == null || bytes.Length == 0)
			{
				return NewData();
			}
			BinaryFormatter formatter = new BinaryFormatter();
			PlayerData loaded;
			using (MemoryStream ms = new MemoryStream(bytes))
			{
				loaded = formatter.Deserialize(ms) as PlayerData;
			}
			if (loaded == null)
			{
				return NewData();
			}
			Normalize(loaded);
			return loaded;
		}
		catch (Exception ex)
		{
			ReportError("load(" + saveid + "): " + ex.GetType().Name + ": " + ex.Message);
			return NewData();
		}
	}

	private static PlayerData NewData()
	{
		PlayerData data = new PlayerData();
		Normalize(data);
		return data;
	}

	private static void Normalize(PlayerData data)
	{
		if (data.objectasks == null || data.objectasks.Length != 8)
		{
			data.objectasks = new int[8];
		}
		if (string.IsNullOrEmpty(data.name) || data.name == "-")
		{
			data.name = "Player";
		}
	}

	private static void ReportError(string msg)
	{
		try
		{
			CrackHouseDiagnostics.ReportError(msg);
		}
		catch (Exception)
		{
		}
		Debug.LogWarning("[CrackHouseSave] " + msg);
	}
}

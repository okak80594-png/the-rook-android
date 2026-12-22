using System.IO;
using System.Text;
using UnityEngine;

public class SaveLoadSystem : MonoBehaviour
{
	public static SaveLoadSystem Instance;

	public PlayerData Data = new PlayerData();

	public static SaveLoadSystem Get()
	{
		if (Instance != null)
		{
			return Instance;
		}
		SaveLoadSystem existing = UnityEngine.Object.FindObjectOfType<SaveLoadSystem>();
		if (existing != null)
		{
			Instance = existing;
			return existing;
		}
		GameObject go = new GameObject("SaveLoadSystem");
		UnityEngine.Object.DontDestroyOnLoad(go);
		Instance = go.AddComponent<SaveLoadSystem>();
		return Instance;
	}

	private void Awake()
	{
		Instance = this;
		Load("Save", true);
	}

	[ContextMenu("ContextSave")]
	public void ContextSave()
	{
		Save("Save", true);
	}

	public static void EnforceUnlocked(PlayerData data)
	{
		if (data == null)
		{
			return;
		}
		if (data.modeData == null || data.modeData.Length < 8)
		{
			ModeData[] oldModes = data.modeData;
			data.modeData = new ModeData[8];
			if (oldModes != null)
			{
				for (int i = 0; i < oldModes.Length && i < data.modeData.Length; i++)
				{
					data.modeData[i] = oldModes[i];
				}
			}
		}
		for (int i = 0; i < data.modeData.Length; i++)
		{
			if (data.modeData[i] == null)
			{
				data.modeData[i] = new ModeData();
			}
			data.modeData[i].beaten = true;
			if (data.modeData[i].rank < 0) data.modeData[i].rank = 0;
			if (data.modeData[i].takes < 0) data.modeData[i].takes = 0;
		}
		if (data.objectasks == null || data.objectasks.Length < 6)
		{
			bool[] oldTasks = data.objectasks;
			data.objectasks = new bool[6];
			if (oldTasks != null)
			{
				for (int i = 0; i < oldTasks.Length && i < data.objectasks.Length; i++)
				{
					data.objectasks[i] = oldTasks[i];
				}
			}
		}
		for (int i = 0; i < data.objectasks.Length; i++)
		{
			data.objectasks[i] = true;
		}
		data.foundWaster = true;
		data.GotGameboy = true;
		data.unlockedJazz = true;
		data.daldiPrimeUnlocked = true;
		data.BeatDaldos = true;
	}

	public void Save(string name = "Save", bool useSelectedFile = true)
	{
		EnforceUnlocked(Data);
		string text = Application.persistentDataPath + "/" + name;
		if (useSelectedFile)
		{
			text += PlayerPrefs.GetInt("SelectedFile", 0).ToString();
		}
		string json = JsonUtility.ToJson(Data);
		File.WriteAllBytes(text, Encoding.UTF8.GetBytes(Encrypt(json)));
	}

	[ContextMenu("Load", true)]
	public void Load(string name = "Save", bool useSelectedFile = true)
	{
		string text = Application.persistentDataPath + "/" + name;
		if (useSelectedFile)
		{
			text += PlayerPrefs.GetInt("SelectedFile", 0).ToString();
		}
		if (!File.Exists(text))
		{
			Debug.Log("shit dont be there");
			Data = new PlayerData();
			EnforceUnlocked(Data);
			return;
		}
		string thing = Encoding.UTF8.GetString(File.ReadAllBytes(text));
		Data = JsonUtility.FromJson<PlayerData>(Decrypt(thing));
		if (Data == null)
		{
			Data = new PlayerData();
		}
		EnforceUnlocked(Data);
	}

	public void Delete()
	{
		string text = Application.persistentDataPath + "/Save" + PlayerPrefs.GetInt("SelectedFile", 0).ToString();
		if (!File.Exists(text))
		{
			Debug.Log("cant delete BECAUSE ITS NOT THERE");
			return;
		}
		File.Delete(text);
	}

	private void OnDestroy()
	{
		if (Instance == this)
		{
			Instance = null;
		}
	}

	private string Encrypt(string thing)
	{
		string text = "";
		char[] array = thing.ToCharArray();
		for (int i = 0; i < array.Length; i++)
		{
			text += ((char)(array[i] + Application.productName.Length)).ToString();
		}
		return text;
	}

	private string Decrypt(string thing)
	{
		string text = "";
		char[] array = thing.ToCharArray();
		for (int i = 0; i < array.Length; i++)
		{
			text += ((char)(array[i] - Application.productName.Length)).ToString();
		}
		return text;
	}
}

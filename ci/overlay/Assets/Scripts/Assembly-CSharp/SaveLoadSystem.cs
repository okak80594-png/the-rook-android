using System.IO;
using System.Text;
using UnityEngine;

public class SaveLoadSystem : MonoBehaviour
{
	public PlayerData Data = new PlayerData();

	private void Awake()
	{
		Load("Save", true);
	}

	[ContextMenu("ContextSave")]
	public void ContextSave()
	{
		Save("Save", true);
	}

	public void Save(string name = "Save", bool useSelectedFile = true)
	{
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
			return;
		}
		string thing = Encoding.UTF8.GetString(File.ReadAllBytes(text));
		Data = JsonUtility.FromJson<PlayerData>(Decrypt(thing));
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

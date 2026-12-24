using System;
using System.Collections;
using System.IO;
using SimpleFileBrowser;
using UnityEngine;
using UnityEngine.Networking;

// Android-safe replacement for the LapMaker file picker/loader.
//  - requests media/storage read permission before opening the browser
//  - works around the broken UISkin reference in SimpleFileBrowserCanvas
//  - copies the picked file into persistentDataPath and loads it via file:// URI
public class OpenFile : MonoBehaviour
{
	public static OpenFile LapMaker;

	public Sprite image;

	public AudioClip Audio;

	public bool AudioLoaded;

	public bool ImageLoaded;

	public string[] HistoryAudio;

	public string[] HistoryImage;

	private string _path;

	private string _path2;

	private GameControllerScript gc;

	private void Awake()
	{
		LapMaker = this;
		if (HistoryAudio == null) HistoryAudio = new string[0];
		if (HistoryImage == null) HistoryImage = new string[0];
	}

	private void Start()
	{
		LapMaker = this;
		if (gc == null) gc = GameControllerScript.current;
	}

	// Scene UnityEvent calls this before RequestWebAudio/RequestWebImage.
	public void fileType(string type)
	{
	}

	public void RequestWebAudio()
	{
		RequestReadPermission(true);
		AudioLoaded = false;
		FileBrowser.AskPermissions = false;
		FileBrowser.SingleClickMode = true;
		FileBrowser.SetFilters(true, new FileBrowser.Filter("Audios", ".mp3"));
		FileBrowser.SetDefaultFilter(".mp3");
		FileBrowser.SetExcludedExtensions(".lnk", ".tmp", ".zip", ".rar", ".exe", ".png", ".jpg");
		SetupQuickLinks("Music");
		StartCoroutine(GetAudioLink());
	}

	public void RequestWebImage()
	{
		RequestReadPermission(false);
		ImageLoaded = false;
		FileBrowser.AskPermissions = false;
		FileBrowser.SingleClickMode = true;
		FileBrowser.SetFilters(true, new FileBrowser.Filter("Images", ".jpg", ".png"));
		FileBrowser.SetDefaultFilter(".png");
		FileBrowser.SetExcludedExtensions(".lnk", ".tmp", ".zip", ".rar", ".exe", ".mp3");
		SetupQuickLinks("Pictures");
		StartCoroutine(GetImageLink());
	}

	private static void SetupQuickLinks(string preferred)
	{
		try
		{
			FileBrowser.ClearQuickLinks();
			AddLink("Storage", "/storage/emulated/0");
			AddLink("Download", "/storage/emulated/0/Download");
			AddLink("Music", "/storage/emulated/0/Music");
			AddLink("Pictures", "/storage/emulated/0/Pictures");
			AddLink("DCIM", "/storage/emulated/0/DCIM");
			AddLink("App", Application.persistentDataPath);
		}
		catch (Exception e)
		{
			Debug.LogWarning("[LapMaker] quick links: " + e.Message);
		}
	}

	private static void AddLink(string name, string path)
	{
		try
		{
			if (!string.IsNullOrEmpty(path) && Directory.Exists(path))
			{
				FileBrowser.AddQuickLink(name, path);
			}
		}
		catch (Exception)
		{
		}
	}

	private static string InitialFolder()
	{
		string[] roots = new string[]
		{
			"/storage/emulated/0",
			"/storage/emulated/0/Download",
			Application.persistentDataPath
		};
		for (int i = 0; i < roots.Length; i++)
		{
			try
			{
				if (!string.IsNullOrEmpty(roots[i]) && Directory.Exists(roots[i])) return roots[i];
			}
			catch (Exception)
			{
			}
		}
		return null;
	}

	private IEnumerator GetImageLink()
	{
		string start = InitialFolder();
		yield return FileBrowser.WaitForLoadDialog(FileBrowser.PickMode.Files, false, start, null, "Choose photo", "Load");
		if (!FileBrowser.Success || FileBrowser.Result == null || FileBrowser.Result.Length == 0)
		{
			yield break;
		}
		string source = FileBrowser.Result[0];
		string local = CopyToAppFolder(source);
		if (string.IsNullOrEmpty(local))
		{
			Debug.LogWarning("[LapMaker] image copy failed: " + source);
			yield break;
		}
		_path2 = local;
		yield return GetImage(local);
	}

	private IEnumerator GetAudioLink()
	{
		string start = InitialFolder();
		yield return FileBrowser.WaitForLoadDialog(FileBrowser.PickMode.Files, false, start, null, "Choose music", "Load");
		if (!FileBrowser.Success || FileBrowser.Result == null || FileBrowser.Result.Length == 0)
		{
			yield break;
		}
		string source = FileBrowser.Result[0];
		string local = CopyToAppFolder(source);
		if (string.IsNullOrEmpty(local))
		{
			Debug.LogWarning("[LapMaker] audio copy failed: " + source);
			yield break;
		}
		_path = local;
		yield return GetAudioClip();
	}

	private static string CopyToAppFolder(string source)
	{
		if (string.IsNullOrEmpty(source)) return null;
		try
		{
			if (!File.Exists(source)) return null;
			string name = Path.GetFileName(source);
			if (string.IsNullOrEmpty(name)) name = "lap_file";
			foreach (char c in Path.GetInvalidFileNameChars())
			{
				name = name.Replace(c, '_');
			}
			string dir = Path.Combine(Application.persistentDataPath, "LapMaker");
			Directory.CreateDirectory(dir);
			string dest = Path.Combine(dir, name);
			if (string.Equals(Path.GetFullPath(source), Path.GetFullPath(dest), StringComparison.OrdinalIgnoreCase))
			{
				return dest;
			}
			File.Copy(source, dest, true);
			FileInfo fi = new FileInfo(dest);
			if (fi.Exists && fi.Length > 0) return dest;
		}
		catch (Exception e)
		{
			Debug.LogWarning("[LapMaker] copy error: " + e);
		}
		return null;
	}

	private static string ToFileUri(string path)
	{
		if (string.IsNullOrEmpty(path)) return path;
		if (path.StartsWith("file://", StringComparison.OrdinalIgnoreCase)) return path;
		if (path.StartsWith("content://", StringComparison.OrdinalIgnoreCase)) return path;
		try
		{
			return new Uri(Path.GetFullPath(path)).AbsoluteUri;
		}
		catch (Exception)
		{
			return "file://" + path;
		}
	}

	private IEnumerator GetAudioClip()
	{
		string uri = ToFileUri(_path);
		if (string.IsNullOrEmpty(uri))
		{
			AudioLoaded = false;
			yield break;
		}
		using (UnityWebRequest www = UnityWebRequestMultimedia.GetAudioClip(uri, AudioType.MPEG))
		{
			yield return www.SendWebRequest();
			if (www.result != UnityWebRequest.Result.Success)
			{
				Debug.LogWarning("[LapMaker] audio load failed: " + www.error);
				AudioLoaded = false;
				yield break;
			}
			AudioClip clip = DownloadHandlerAudioClip.GetContent(www);
			if (clip == null)
			{
				AudioLoaded = false;
				yield break;
			}
			Audio = clip;
			AudioLoaded = true;
			Debug.Log("[LapMaker] audio loaded");
		}
	}

	private IEnumerator GetImage(string mediaUrl)
	{
		string uri = ToFileUri(mediaUrl);
		if (string.IsNullOrEmpty(uri))
		{
			ImageLoaded = false;
			yield break;
		}
		using (UnityWebRequest request = UnityWebRequestTexture.GetTexture(uri))
		{
			yield return request.SendWebRequest();
			if (request.result != UnityWebRequest.Result.Success)
			{
				Debug.LogWarning("[LapMaker] image load failed: " + request.error);
				ImageLoaded = false;
				yield break;
			}
			Texture2D texture = DownloadHandlerTexture.GetContent(request);
			if (texture == null)
			{
				ImageLoaded = false;
				yield break;
			}
			image = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
			ImageLoaded = image != null;
			Debug.Log("[LapMaker] image loaded");
		}
	}

	private static void RequestReadPermission(bool audio)
	{
#if UNITY_ANDROID && !UNITY_EDITOR
		try
		{
			int sdk = 0;
			using (AndroidJavaClass version = new AndroidJavaClass("android.os.Build$VERSION"))
			{
				sdk = version.GetStatic<int>("SDK_INT");
			}
			string perm;
			if (sdk >= 33)
			{
				perm = audio ? "android.permission.READ_MEDIA_AUDIO" : "android.permission.READ_MEDIA_IMAGES";
			}
			else
			{
				perm = "android.permission.READ_EXTERNAL_STORAGE";
			}
			if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(perm))
			{
				UnityEngine.Android.Permission.RequestUserPermission(perm);
			}
		}
		catch (Exception e)
		{
			Debug.LogWarning("[LapMaker] permission request: " + e.Message);
		}
#endif
	}

	public void AddCustomLap()
	{
		if (!AudioLoaded || !ImageLoaded) return;
		try
		{
			if (gc == null) gc = GameControllerScript.current;
			if (gc == null) gc = UnityEngine.Object.FindObjectOfType<GameControllerScript>();
			if (gc == null) return;
			if (HistoryAudio == null) HistoryAudio = new string[0];
			if (HistoryImage == null) HistoryImage = new string[0];
			Array.Resize(ref HistoryAudio, HistoryAudio.Length + 1);
			HistoryAudio[HistoryAudio.Length - 1] = _path;
			Array.Resize(ref HistoryImage, HistoryImage.Length + 1);
			HistoryImage[HistoryImage.Length - 1] = _path2;
			if (gc.LapMusicsInOrder == null) gc.LapMusicsInOrder = new AudioClip[0];
			if (gc.LapImages == null) gc.LapImages = new Sprite[0];
			Array.Resize(ref gc.LapMusicsInOrder, gc.LapMusicsInOrder.Length + 1);
			gc.LapMusicsInOrder[gc.LapMusicsInOrder.Length - 1] = Audio;
			Array.Resize(ref gc.LapImages, gc.LapImages.Length + 1);
			gc.LapImages[gc.LapImages.Length - 1] = image;
			gc.UpdateLapMax();
			Audio = null;
			image = null;
			AudioLoaded = false;
			ImageLoaded = false;
			Debug.Log("[LapMaker] custom lap added");
		}
		catch (Exception e)
		{
			Debug.LogWarning("[LapMaker] AddCustomLap: " + e);
		}
	}

	public void WriteResultAudio(string path)
	{
		_path = path;
	}

	public void WriteResultImage(string path)
	{
		_path2 = path;
	}

	public void WriteResultAudio(string[] paths)
	{
		if (paths != null && paths.Length != 0)
		{
			_path = "";
			foreach (string text in paths)
			{
				_path = _path + text + "\n";
			}
		}
	}

	public void WriteResultImage(string[] paths)
	{
		if (paths != null && paths.Length != 0)
		{
			_path2 = "";
			foreach (string text in paths)
			{
				_path2 = _path2 + text + "\n";
			}
		}
	}
}

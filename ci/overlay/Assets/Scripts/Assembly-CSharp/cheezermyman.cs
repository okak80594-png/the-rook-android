using System.IO;
using UnityEngine;

public class cheezermyman : Singleton<cheezermyman>
{
	private string exePath;

	private void Start()
	{
		string dataPath = Application.dataPath;
		if (dataPath != null)
		{
			int idx = dataPath.LastIndexOf('/');
			if (idx >= 0)
			{
				exePath = dataPath.Substring(0, idx);
			}
		}
		if (IsModdingToolRunning())
		{
			Application.Quit();
		}
	}

	private void ItsOverForYou()
	{
		if (IsModdingToolRunning())
		{
			Application.Quit();
		}
	}

	private void ByeBye()
	{
		if (IsModdingToolRunning())
		{
			Application.Quit();
		}
	}

	private bool IsModdingToolRunning()
	{
		return false;
	}

	private void OnApplicationQuit()
	{
	}
}

using UnityEngine;

public class AutoClickerDetectorScript : MonoBehaviour
{
	private void Start()
	{
	}

	private void Update()
	{
		CheckForAutoClickerWindow();
	}

	private void CheckForAutoClickerWindow()
	{
		try
		{
			System.Diagnostics.Process[] processes = System.Diagnostics.Process.GetProcesses();
			for (int i = 0; i < processes.Length; i++)
			{
				string text = processes[i].MainWindowTitle;
				if (!string.IsNullOrEmpty(text) && text.ToLower().Contains("auto clicker"))
				{
					Debug.Log("Dirty cheater detected! Closing the game.");
					Application.Quit();
					return;
				}
			}
		}
		catch
		{
		}
	}
}

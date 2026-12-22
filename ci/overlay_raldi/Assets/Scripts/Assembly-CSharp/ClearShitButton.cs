using UnityEngine;

public class ClearShitButton : MonoBehaviour
{
	public void ClearShit()
	{
		PlayerPrefs.DeleteAll();
		PlayerPrefs.Save();
		Application.Quit();
	}
}

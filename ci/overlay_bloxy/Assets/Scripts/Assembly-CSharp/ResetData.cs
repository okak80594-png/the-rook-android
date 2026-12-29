using UnityEngine;

public class ResetData : MonoBehaviour
{
	public void DeleteData()
	{
		PlayerPrefs.DeleteAll();
		PlayerPrefs.Save();
	}
}

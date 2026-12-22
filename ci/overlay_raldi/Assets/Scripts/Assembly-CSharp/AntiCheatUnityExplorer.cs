using UnityEngine;
using UnityEngine.SceneManagement;

public class AntiCheatUnityExplorer : MonoBehaviour
{
	public bool IsUnityExplorer()
	{
		string[] names = new string[4] { "com.sinai.unityexplorer", "UnityExplorer", "Unity Explorer", "i fuckin hate coding" };
		bool flag = false;
		for (int i = 0; i < names.Length; i++)
		{
			GameObject gameObject = GameObject.Find(names[i]);
			if (gameObject != null)
			{
				Destroy(gameObject);
				flag = true;
			}
		}
		if (flag)
		{
			SceneManager.LoadScene("Cheater");
		}
		return flag;
	}
}

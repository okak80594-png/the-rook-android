using UnityEngine;
using UnityEngine.SceneManagement;

public class StartButton : MonoBehaviour
{
	public enum Map
	{
		SchoolHouse = 0,
		CrackHouse = 1,
		ShitHouse = 2,
		EpicHouse = 3,
		PublicDemo = 4,
		The8Pages = 5,
		Blox = 6,
		LappingSchool = 7,
		War = 8
	}

	public Map currentMap;

	public void StartGame()
	{
		Time.timeScale = 1f;
		AudioListener.pause = false;
		string scene = currentMap.ToString();
		PlayerPrefs.SetString("bloxy_scene", scene);
		SceneManager.LoadScene(scene);
	}
}

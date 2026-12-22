using UnityEngine;
using UnityEngine.SceneManagement;

public class CursorRestorer : MonoBehaviour
{
	private void Awake()
	{
		Object.DontDestroyOnLoad(base.gameObject);
		SceneManager.sceneLoaded += OnSceneLoaded;
	}

	private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
	{
		CursorTracker.RestoreCursor();
	}
}

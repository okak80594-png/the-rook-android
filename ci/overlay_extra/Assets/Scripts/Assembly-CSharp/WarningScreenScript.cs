using UnityEngine;
using UnityEngine.SceneManagement;

// Fast Android replacement for Extra's warning screen: auto-continues after a
// short unscaled delay (also accepts a tap), no 5s wait.
public class WarningScreenScript : MonoBehaviour
{
	public AudioSource music;

	public AudioClip accept;

	private float elapsed;
	private bool loading;

	private void Update()
	{
		elapsed += Time.unscaledDeltaTime;
		if (loading)
		{
			return;
		}
		if (elapsed >= 0.5f || UnityEngine.Input.touchCount > 0 || UnityEngine.Input.anyKeyDown)
		{
			loading = true;
			SceneManager.LoadScene("SaveFileSelection");
		}
	}
}

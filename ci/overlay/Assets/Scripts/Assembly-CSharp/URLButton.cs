using UnityEngine;

public class URLButton : MonoBehaviour
{
	public string url;

	public void OpenTheURL()
	{
		Application.OpenURL(url);
	}
}

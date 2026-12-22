using UnityEngine;

public class OpenLink : MonoBehaviour
{
	public string link;

	public void OpenTheFuckingLink()
	{
		Application.OpenURL(link);
	}
}

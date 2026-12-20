using UnityEngine;
using UnityEngine.UI;

public class BackButtonScript : MonoBehaviour
{
	private Button button;

	public GameObject screen;

	private void Start()
	{
		button = GetComponent<Button>();
		if (button != null)
		{
			button.onClick.AddListener(CloseScreen);
		}
	}

	private void CloseScreen()
	{
		if (screen != null)
		{
			screen.SetActive(false);
		}
	}
}

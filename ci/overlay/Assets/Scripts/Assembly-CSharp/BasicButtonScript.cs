using UnityEngine;
using UnityEngine.UI;

public class BasicButtonScript : MonoBehaviour
{
	private Button button;

	public GameObject screen;

	private void Start()
	{
		button = GetComponent<Button>();
		if (button != null)
		{
			button.onClick.AddListener(OpenScreen);
		}
	}

	private void OpenScreen()
	{
		if (screen != null)
		{
			screen.SetActive(true);
		}
	}
}

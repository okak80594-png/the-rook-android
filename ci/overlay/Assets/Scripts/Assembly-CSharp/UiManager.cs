using MaterialKit;
using UnityEngine;
using UnityEngine.UI;

public class UiManager : MonoBehaviour
{
	public CanvasScaler normScaler;

	public DpCanvasScaler dpiScaler;

	public RectTransform[] transforms;

	private void Start()
	{
		int num = PlayerPrefs.GetInt("UiSize", 0);
		int num2 = PlayerPrefs.GetInt("UiHeight", 0);
		switch (num)
		{
		case 1:
			normScaler.referenceResolution = new Vector2(640f, 480f);
			break;
		case 2:
			normScaler.referenceResolution = new Vector2(800f, 600f);
			break;
		case 3:
			normScaler.referenceResolution = new Vector2(900f, 720f);
			break;
		case 4:
			normScaler.referenceResolution = new Vector2(1024f, 720f);
			break;
		}
		if (num2 == 1)
		{
			for (int i = 0; i < transforms.Length; i++)
			{
				Vector3 position = transforms[i].position;
				position.y += (float)(Screen.height / 8);
				transforms[i].position = position;
			}
		}
		else if (num2 == 2)
		{
			for (int i = 0; i < transforms.Length; i++)
			{
				Vector3 position = transforms[i].position;
				position.y += (float)(Screen.height / 4);
				transforms[i].position = position;
			}
		}
	}
}

using TMPro;
using UnityEngine;

public class DisplayVersion : MonoBehaviour
{
	private TMP_Text tmpText;

	private void Start()
	{
		tmpText = GetComponent<TMP_Text>();
		if (tmpText != null)
		{
			tmpText.text = Application.version;
		}
	}
}

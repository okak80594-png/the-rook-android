using TMPro;
using UnityEngine;

public class TextUnderliner : MonoBehaviour
{
	public TMP_Text text;

	public void Underline()
	{
		if (text != null)
		{
			text.fontStyle = (FontStyles)4;
		}
	}

	public void Ununderline()
	{
		if (text != null)
		{
			text.fontStyle = (FontStyles)0;
		}
	}
}

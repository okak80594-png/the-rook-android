using UnityEngine;
using UnityEngine.UI;

// Android port: this field must still be able to open the soft keyboard.
public class NoKeyboardScript : InputField
{
	protected override void Start()
	{
		if ((int)keyboardType < 0)
		{
			keyboardType = TouchScreenKeyboardType.Default;
		}
		base.Start();
	}
}

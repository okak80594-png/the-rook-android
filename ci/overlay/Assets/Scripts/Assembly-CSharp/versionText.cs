using TMPro;
using UnityEngine;

[RequireComponent(typeof(TMP_Text))]
public class versionText : MonoBehaviour
{
	private void Start()
	{
		string text = "Daldi's House U.D. v" + Application.version;
		if (Application.isEditor)
		{
			text += "(Editor)";
		}
		TMP_Text component = GetComponent<TMP_Text>();
		if (component != null)
		{
			component.text = text;
		}
	}
}

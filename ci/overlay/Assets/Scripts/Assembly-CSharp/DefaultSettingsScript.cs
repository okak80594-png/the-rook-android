using UnityEngine;

public class DefaultSettingsScript : MonoBehaviour
{
	public OptionsManager options;

	private void Start()
	{
		if (options != null)
		{
			options.SetSettings();
		}
	}
}

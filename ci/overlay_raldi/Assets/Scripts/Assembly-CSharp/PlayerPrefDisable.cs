using UnityEngine;

public class PlayerPrefDisable : MonoBehaviour
{
	[SerializeField]
	private string pref;

	[SerializeField]
	private bool reverseCheck;

	[SerializeField]
	private GameObject targetObject;

	private void LateUpdate()
	{
		if (targetObject != null)
		{
			bool flag = PlayerPrefs.GetInt(pref, 0) == 1;
			if (reverseCheck)
			{
				flag = !flag;
			}
			if (targetObject.activeSelf != flag)
			{
				targetObject.SetActive(flag);
			}
		}
	}
}

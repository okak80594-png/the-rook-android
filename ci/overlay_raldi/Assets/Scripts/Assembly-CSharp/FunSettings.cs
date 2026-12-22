using UnityEngine;

public class FunSettings : MonoBehaviour
{
	public RectTransform tabs;

	public GameObject[] buttons;

	private int curTab;

	private void Start()
	{
		CheckTab();
	}

	public void Left()
	{
		curTab--;
		CheckTab();
	}

	public void Right()
	{
		curTab++;
		CheckTab();
	}

	private void CheckTab()
	{
		GameObject[] tabObjects = GameObject.FindGameObjectsWithTag("FunSettingTab");
		if (tabObjects == null || buttons == null || tabObjects.Length == 0 || buttons.Length == 0)
		{
			return;
		}
		if (curTab < 0) curTab = 0;
		if (curTab >= tabObjects.Length) curTab = tabObjects.Length - 1;
		if (buttons.Length > 0 && buttons[0] != null)
		{
			buttons[0].SetActive(curTab > 0);
		}
		if (buttons.Length > 1 && buttons[1] != null)
		{
			buttons[1].SetActive(curTab < tabObjects.Length - 1);
		}
		if (tabs != null)
		{
			Vector3 pos = tabs.localPosition;
			tabs.localPosition = new Vector3((float)(-curTab) * 640f, pos.y, pos.z);
		}
	}
}

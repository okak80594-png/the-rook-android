using TMPro;
using UnityEngine;

public class JailTextScript : MonoBehaviour
{
	public DoorScript door;

	private TMP_Text text;

	private void Start()
	{
		text = GetComponent<TMP_Text>();
	}

	private void Update()
	{
		if (text == null)
		{
			return;
		}
		if (door != null && door.chipLockTime > 0f)
		{
			text.text = "You got jail time! \n" + Mathf.CeilToInt(door.chipLockTime) + " seconds remain!";
		}
		else
		{
			text.text = "";
		}
	}
}

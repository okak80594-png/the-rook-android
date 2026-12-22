using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

public class PauseMenuScript : MonoBehaviour
{
	public TMP_Text piss;

	public GameControllerScript gc;

	private bool usingJoystick => false;

	private void Start()
	{
		string mode = PlayerPrefs.GetString("ModeShit", "");
		if (piss != null)
		{
			piss.text = "Gamemode: " + mode;
		}
	}

	private void Update()
	{
		if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == null && gc != null && gc.mouseLocked)
		{
			gc.UnlockMouse();
		}
	}
}

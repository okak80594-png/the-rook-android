using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class UIController : MonoBehaviour
{
	public CursorControllerScript cc;

	private bool joystickEnabled;

	public bool controlMouse;

	public bool unlockOnStart;

	public bool uiControlEnabled;

	public Selectable firstButton;

	public Selectable dummyButtonPC;

	public Selectable dummyButtonElse;

	public string buttonTag;

	public bool usingJoystick => false;

	private void Start()
	{
		if (unlockOnStart && !joystickEnabled && cc != null)
		{
			cc.UnlockCursor();
		}
	}

	private void OnEnable()
	{
		if (dummyButtonPC != null)
		{
			dummyButtonPC.Select();
		}
		UpdateControllerType();
	}

	private void Update()
	{
		UpdateControllerType();
	}

	public void SwitchMenu()
	{
		UpdateControllerType();
	}

	private void UpdateControllerType()
	{
		if (joystickEnabled)
		{
			joystickEnabled = false;
			if (controlMouse && cc != null)
			{
				cc.UnlockCursor();
			}
		}
		UIUpdate();
	}

	private void UIUpdate()
	{
		if (!uiControlEnabled || !joystickEnabled)
		{
			return;
		}
		EventSystem current = EventSystem.current;
		if (current == null || current.currentSelectedGameObject == null)
		{
			return;
		}
		if (current.currentSelectedGameObject.tag != buttonTag && firstButton != null)
		{
			firstButton.Select();
		}
	}

	public void EnableControl()
	{
		uiControlEnabled = true;
	}

	public void DisableControl()
	{
		uiControlEnabled = false;
	}

	private void SelectDummy()
	{
	}
}

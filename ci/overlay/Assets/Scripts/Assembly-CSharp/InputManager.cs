using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.InputSystem;
using ControlFreak2;

public class InputManager : Singleton<InputManager>
{
	public delegate void OnKeyDown(InputAction inputPressed);

	public delegate void OnKey(InputAction inputPressed);

	public delegate void OnKeyUp(InputAction inputPressed);

	public delegate void OnScroll(bool up);

	public static InputManager Current;

	[CompilerGenerated]
	private static OnKeyDown m_OnKeyDownEvent;

	[CompilerGenerated]
	private static OnKey m_OnKeyEvent;

	[CompilerGenerated]
	private static OnKeyUp m_OnKeyUpEvent;

	[CompilerGenerated]
	private static OnScroll m_OnScrollEvent;

	private PlayerInput _playerInput;

	private InputAction _move;

	private InputAction _run;

	private InputAction _jump;

	private InputAction _useItem;

	private InputAction _interact;

	private InputAction _drop;

	private InputAction _slot1;

	private InputAction _slot2;

	private InputAction _slot3;

	private InputAction _slot4;

	private InputAction _slot5;

	private InputAction _lookbehind;

	private InputAction _pause;

	private InputAction _flipOff;

	private InputAction _sell;

	private InputAction _console;

	private InputAction _enter;

	private InputAction _backspace;

	public Vector2 MoveInput { get; private set; }

	public static event OnKeyDown OnKeyDownEvent
	{
		[CompilerGenerated]
		add
		{
			m_OnKeyDownEvent += value;
		}
		[CompilerGenerated]
		remove
		{
			m_OnKeyDownEvent -= value;
		}
	}

	public static event OnKey OnKeyEvent
	{
		[CompilerGenerated]
		add
		{
			m_OnKeyEvent += value;
		}
		[CompilerGenerated]
		remove
		{
			m_OnKeyEvent -= value;
		}
	}

	public static event OnKeyUp OnKeyUpEvent
	{
		[CompilerGenerated]
		add
		{
			m_OnKeyUpEvent += value;
		}
		[CompilerGenerated]
		remove
		{
			m_OnKeyUpEvent -= value;
		}
	}

	public static event OnScroll OnScrollEvent
	{
		[CompilerGenerated]
		add
		{
			m_OnScrollEvent += value;
		}
		[CompilerGenerated]
		remove
		{
			m_OnScrollEvent -= value;
		}
	}

	private new void Awake()
	{
		Current = this;
		_playerInput = GetComponent<PlayerInput>();
	}

	public void ActivatePlayerInputs(bool enable)
	{
		if (enable)
		{
			_playerInput.ActivateInput();
		}
		else
		{
			_playerInput.DeactivateInput();
		}
	}

	private void OnEnable()
	{
		SetupInputs();
	}

	private void SetupInputs()
	{
		_move = _playerInput.actions.FindAction("Move");
		_run = _playerInput.actions.FindAction("Run");
		_useItem = _playerInput.actions.FindAction("UseItem");
		_interact = _playerInput.actions.FindAction("Interact");
		_jump = _playerInput.actions.FindAction("Jump");
		_drop = _playerInput.actions.FindAction("Drop");
		_slot1 = _playerInput.actions.FindAction("Slot1");
		_slot2 = _playerInput.actions.FindAction("Slot2");
		_slot3 = _playerInput.actions.FindAction("Slot3");
		_slot4 = _playerInput.actions.FindAction("Slot4");
		_slot5 = _playerInput.actions.FindAction("Slot5");
		_lookbehind = _playerInput.actions.FindAction("LookBehind");
		_pause = _playerInput.actions.FindAction("Pause");
		_flipOff = _playerInput.actions.FindAction("FlipOff");
		_sell = _playerInput.actions.FindAction("Sell");
		_console = _playerInput.actions.FindAction("Console");
		_enter = _playerInput.actions.FindAction("Enter");
		_backspace = _playerInput.actions.FindAction("Backspace");
		Debug.Log("All Inputs are Set");
	}

	private void Update()
	{
		foreach (InputAction inputAction in _playerInput.actions)
		{
			if (inputAction.WasPressedThisFrame())
			{
				m_OnKeyDownEvent?.Invoke(inputAction);
			}
			if (inputAction.IsPressed())
			{
				m_OnKeyEvent?.Invoke(inputAction);
			}
			if (inputAction.WasReleasedThisFrame())
			{
				m_OnKeyUpEvent?.Invoke(inputAction);
			}
		}
		MoveInput = _move.ReadValue<Vector2>();
		if (DaldiMobileInput.Move.sqrMagnitude > 0.0001f)
		{
			MoveInput = DaldiMobileInput.Move;
		}
		// ISIL uncertain: the original discards the result of IsPressed()
		_run.IsPressed();
		float num = CF2Input.GetAxis("Mouse ScrollWheel");
		if (num != 0f)
		{
			m_OnScrollEvent?.Invoke(num > 0f);
		}
	}

	public bool GetSlotDown(int slotID)
	{
		if (DaldiMobileInput.ConsumeSlot(slotID))
		{
			return true;
		}
		switch (slotID)
		{
		case 0:
			return _slot1.WasPressedThisFrame();
		case 1:
			return _slot2.WasPressedThisFrame();
		case 2:
			return _slot3.WasPressedThisFrame();
		case 3:
			return _slot4.WasPressedThisFrame();
		case 4:
			return _slot5.WasPressedThisFrame();
		default:
			return false;
		}
	}

	public bool GetActionDown(string actionName)
	{
		if (DaldiMobileInput.ConsumeDown(actionName))
		{
			return true;
		}
		return CheckInput(actionName).WasPressedThisFrame();
	}

	public bool GetAction(string actionName)
	{
		if (actionName == "Run" && DaldiMobileInput.RunToggle)
		{
			return true;
		}
		if (DaldiMobileInput.IsHeld(actionName))
		{
			return true;
		}
		return CheckInput(actionName).IsPressed();
	}

	public bool GetActionUp(string actionName)
	{
		if (DaldiMobileInput.ConsumeUp(actionName))
		{
			return true;
		}
		return CheckInput(actionName).WasReleasedThisFrame();
	}

	public string GetKeyName(string actionName)
	{
		return InputActionRebindingExtensions.GetBindingDisplayString(CheckInput(actionName), 0);
	}

	private InputAction CheckInput(string actionName)
	{
		switch (actionName)
		{
		case "Move":
			return _move;
		case "Run":
			return _run;
		case "Jump":
			return _jump;
		case "UseItem":
			return _useItem;
		case "Interact":
			return _interact;
		case "Drop":
			return _drop;
		case "LookBehind":
			return _lookbehind;
		case "Pause":
			return _pause;
		case "FlipOff":
			return _flipOff;
		case "Sell":
			return _sell;
		case "Console":
			return _console;
		case "Enter":
			return _enter;
		case "Backspace":
			return _backspace;
		default:
			return null;
		}
	}
}

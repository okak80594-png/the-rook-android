using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(-9000)]
public class BloxyInputManager : Singleton<BloxyInputManager>
{
	public Vector2 MoveInput { get; private set; }

	public bool ControlsVisible = true;
	public bool UsingTouch { get; private set; }

	private static readonly string[] ActionNames =
	{
		"Jump", "LookBehind", "UseItem", "Interact", "Run", "DropItem", "Pause", "Enter", "Next"
	};

	private readonly Dictionary<string, bool> held = new Dictionary<string, bool>();
	private readonly Dictionary<string, bool> prev = new Dictionary<string, bool>();

	private float lookAccumX;
	private float lookAccumY;
	private bool runToggle;
	private int primaryClickFrame = -1;

	protected override void Awake()
	{
		base.Awake();
		foreach (string a in ActionNames)
		{
			held[a] = false;
			prev[a] = false;
		}
	}

	private static string Canon(string actionName)
	{
		if (string.IsNullOrEmpty(actionName)) return "";
		switch (actionName.Trim().ToLowerInvariant().Replace(" ", ""))
		{
			case "jump": return "Jump";
			case "lookbehind": return "LookBehind";
			case "look": return "LookBehind";
			case "lookback": return "LookBehind";
			case "useitem": return "UseItem";
			case "use": return "UseItem";
			case "interact": return "Interact";
			case "grab": return "Interact";
			case "run": return "Run";
			case "sprint": return "Run";
			case "dropitem": return "DropItem";
			case "drop": return "DropItem";
			case "pause": return "Pause";
			case "enter": return "Enter";
			case "next": return "Next";
			case "nextitem": return "Next";
		}
		return actionName.Trim();
	}

	public bool GetActionDown(string actionName)
	{
		string k = Canon(actionName);
		return held.TryGetValue(k, out bool h) && h && !prev[k];
	}

	public bool GetAction(string actionName)
	{
		string k = Canon(actionName);
		return held.TryGetValue(k, out bool h) && h;
	}

	public bool GetActionUp(string actionName)
	{
		string k = Canon(actionName);
		return (!held.TryGetValue(k, out bool h) || !h) && prev.TryGetValue(k, out bool p) && p;
	}

	public bool GetSlotDown(int slotID)
	{
		if (slotID < 0 || slotID > 2) return false;
		if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1 + slotID))) return true;
		if (Input.GetKeyDown((KeyCode)((int)KeyCode.Keypad1 + slotID))) return true;
		if (BloxyMobileInput.ConsumeSlot(slotID)) return true;
		return false;
	}

	public bool PrimaryClickDown()
	{
		return primaryClickFrame == Time.frameCount;
	}

	public Vector2 ConsumeLookDelta()
	{
		Vector2 v = new Vector2(lookAccumX, lookAccumY);
		lookAccumX = 0f;
		lookAccumY = 0f;
		return v;
	}

	public bool RunActive => held["Run"] || runToggle;
	public int CurrentSlot { get; private set; }

	private bool controlsDisabled
	{
		get
		{
			if (!ControlsVisible) return true;
			if (BloxyMobileInput.Active) return false;
			return GameControllerScript.Instance != null && (GameControllerScript.Instance.learningActive || GameControllerScript.Instance.gamePaused);
		}
	}

	private void Update()
	{
		foreach (string a in ActionNames)
		{
			prev[a] = held[a];
			held[a] = false;
		}
		MoveInput = Vector2.zero;

		if (Input.touchCount > 0) UsingTouch = true;

		if (controlsDisabled)
		{
			runToggle = false;
			return;
		}

		Vector2 move = Vector2.zero;
		Vector2 look = Vector2.zero;

		// Keyboard / desktop fallback.
		bool lookBehindKey = Input.GetKey(KeyCode.Space);
		bool useKey = Input.GetKey(KeyCode.F) || (Input.GetMouseButton(0) && !Application.isMobilePlatform);
		bool interactKey = Input.GetKey(KeyCode.E);
		bool runKey = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
		bool dropKey = Input.GetKey(KeyCode.Q);
		bool pauseKey = Input.GetKey(KeyCode.Escape);
		bool enterKey = Input.GetKey(KeyCode.Return) || Input.GetKey(KeyCode.KeypadEnter);
		bool nextKey = Input.GetKey(KeyCode.Tab) || Input.GetKey(KeyCode.R);

		if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) move.y += 1f;
		if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) move.y -= 1f;
		if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) move.x += 1f;
		if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) move.x -= 1f;

		bool mLookBehind = false;
		bool mUse = false;
		bool mInteract = false;
		bool mRun = false;
		bool mDrop = false;
		bool mPause = false;
		bool mEnter = false;
		bool mNext = false;

		// Control Freak 2 mobile input.
		if (BloxyMobileInput.Active)
		{
			Vector2 mv = BloxyMobileInput.Move;
			if (mv.sqrMagnitude > 1f) mv = mv.normalized;
			move += mv;
			lookAccumX += BloxyMobileInput.ConsumeLookX();
			lookAccumY += BloxyMobileInput.ConsumeLookY();
			mLookBehind = BloxyMobileInput.IsHeld("LookBehind");
			mUse = BloxyMobileInput.IsHeld("UseItem");
			mInteract = BloxyMobileInput.IsHeld("Interact");
			mRun = BloxyMobileInput.IsHeld("Run");
			mDrop = BloxyMobileInput.IsHeld("DropItem");
			mPause = BloxyMobileInput.IsHeld("Pause");
			mEnter = BloxyMobileInput.IsHeld("Enter");
			mNext = BloxyMobileInput.IsHeld("Next");
		}

		held["Jump"] = false;
		held["LookBehind"] = lookBehindKey || mLookBehind;
		held["UseItem"] = useKey || mUse;
		held["Interact"] = interactKey || mInteract;
		held["Run"] = runKey || runToggle || mRun;
		held["DropItem"] = dropKey || mDrop;
		held["Pause"] = pauseKey || mPause;
		held["Enter"] = enterKey || mEnter;
		held["Next"] = nextKey || mNext;

		if (GetActionDown("UseItem") || GetActionDown("Interact"))
		{
			primaryClickFrame = Time.frameCount;
		}
		if (GetActionDown("Next"))
		{
			CurrentSlot = (CurrentSlot + 1) % 3;
		}

		// Desktop mouse look when no mobile rig is active.
		if (!BloxyMobileInput.Active)
		{
			look.x += Input.GetAxisRaw("Mouse X") * 10f;
			look.y += Input.GetAxisRaw("Mouse Y") * 10f;
		}
		lookAccumX += look.x;
		lookAccumY += look.y;

		if (move.sqrMagnitude > 1f) move = move.normalized;
		MoveInput = move;
	}
}

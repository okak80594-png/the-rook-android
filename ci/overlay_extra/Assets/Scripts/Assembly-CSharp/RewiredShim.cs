using UnityEngine;

namespace Rewired
{
	public enum ControllerType
	{
		Keyboard,
		Mouse,
		Joystick,
		Unknown
	}

	public class Controller
	{
		public ControllerType type = ControllerType.Keyboard;
	}

	public class Controllers
	{
		private readonly Controller keyboard = new Controller();

		public Controller GetLastActiveController()
		{
			return keyboard;
		}
	}

	public class Player
	{
		public Controllers controllers = new Controllers();

		public bool GetButton(string action)
		{
			return CrackHouseMobileInput.RewiredButton(action);
		}

		public bool GetButtonDown(string action)
		{
			return CrackHouseMobileInput.RewiredButtonDown(action);
		}

		public bool GetButtonUp(string action)
		{
			return CrackHouseMobileInput.RewiredButtonUp(action);
		}

		public float GetAxis(string action)
		{
			return CrackHouseMobileInput.RewiredAxis(action);
		}

		public float GetAxisRaw(string action)
		{
			return CrackHouseMobileInput.RewiredAxis(action);
		}
	}

	public class Players
	{
		private readonly Player player = new Player();

		public Player GetPlayer(int id)
		{
			return player;
		}
	}

	public static class ReInput
	{
		public static Players players = new Players();
	}
}

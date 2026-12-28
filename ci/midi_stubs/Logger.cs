using UnityEngine;

namespace FluidMidi
{
	internal static class Logger
	{
		public static void AddReference()
		{
		}

		public static void RemoveReference()
		{
		}

		public static void Log(string message)
		{
			Debug.Log("Fluid MIDI: " + message);
		}

		public static void LogWarning(string message)
		{
			Debug.LogWarning("Fluid MIDI: " + message);
		}

		public static void LogError(string message)
		{
			Debug.LogError("Fluid MIDI: " + message);
		}
	}
}

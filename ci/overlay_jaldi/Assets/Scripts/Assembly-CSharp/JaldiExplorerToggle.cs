using System;
using System.Reflection;
using UnityEngine;

// Toggles the real UnityExplorer UI loaded by BepInEx via its static
// UnityExplorer.UI.UIManager.ShowMenu property.
public static class JaldiExplorerToggle
{
	private static Type uiManagerType;
	private static PropertyInfo showMenuProperty;
	private static float nextResolveTime;
	private static bool pending;
	private static bool pendingTarget;

	public static bool IsOpen
	{
		get
		{
			if (pending) return pendingTarget;
			if (showMenuProperty == null) return false;
			try
			{
				object value = showMenuProperty.GetValue(null, null);
				return value is bool && (bool)value;
			}
			catch
			{
				return false;
			}
		}
	}

	public static bool IsReady
	{
		get { return showMenuProperty != null && IsUiReady(); }
	}

	public static bool IsPending
	{
		get { return pending; }
	}

	public static void Toggle()
	{
		Request(!IsOpen);
	}

	public static void Request(bool open)
	{
		pending = true;
		pendingTarget = open;
		Resolve();
		Apply();
	}

	public static void Update()
	{
		if (showMenuProperty == null && Time.unscaledTime >= nextResolveTime)
		{
			Resolve();
		}
		if (pending)
		{
			Apply();
		}
	}

	private static void Resolve()
	{
		nextResolveTime = Time.unscaledTime + 0.5f;
		if (uiManagerType == null)
		{
			Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
			for (int i = 0; i < assemblies.Length && uiManagerType == null; i++)
			{
				try
				{
					uiManagerType = assemblies[i].GetType("UnityExplorer.UI.UIManager", false);
				}
				catch
				{
				}
			}
		}
		if (uiManagerType != null && showMenuProperty == null)
		{
			try
			{
				showMenuProperty = uiManagerType.GetProperty("ShowMenu", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
			}
			catch
			{
				showMenuProperty = null;
			}
		}
	}

	private static object GetStaticMember(string name)
	{
		if (uiManagerType == null) return null;
		try
		{
			PropertyInfo p = uiManagerType.GetProperty(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
			if (p != null && p.CanRead) return p.GetValue(null, null);
		}
		catch
		{
		}
		try
		{
			FieldInfo f = uiManagerType.GetField(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
			if (f != null) return f.GetValue(null);
			FieldInfo[] fields = uiManagerType.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
			for (int i = 0; i < fields.Length; i++)
			{
				if (fields[i].Name.IndexOf(name, StringComparison.OrdinalIgnoreCase) >= 0)
				{
					return fields[i].GetValue(null);
				}
			}
		}
		catch
		{
		}
		return null;
	}

	private static bool IsUiReady()
	{
		object initializing = GetStaticMember("Initializing");
		if (initializing is bool && (bool)initializing) return false;
		object uiBase = GetStaticMember("UiBase");
		object uiCanvas = GetStaticMember("UICanvas");
		return uiBase != null || uiCanvas != null;
	}

	private static void Apply()
	{
		if (showMenuProperty == null || !IsUiReady()) return;
		try
		{
			showMenuProperty.SetValue(null, pendingTarget, null);
			pending = false;
		}
		catch (Exception e)
		{
			nextResolveTime = Time.unscaledTime + 0.5f;
			Debug.Log("[Jaldi-Explorer] toggle pending: " + e.Message);
		}
	}
}

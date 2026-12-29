using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Runtime-only mobile glue: installs the persistent Control Freak 2 rig and
// disables the old exported SimpleTouch/ProTouch mobile hierarchy so CF2 is
// the only touch control UI in game scenes.
public static class BloxyMobilePatch
{
	private static bool hooked;
	private static BloxyMobileControls controls;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
	private static void Init()
	{
		if (!hooked)
		{
			SceneManager.sceneLoaded += OnSceneLoaded;
			hooked = true;
		}
		EnsureControls();
		Apply();
	}

	private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
	{
		EnsureControls();
		BloxyMobileInput.ClearAll();
		Apply();
	}

	private static void EnsureControls()
	{
		if (controls != null)
		{
			return;
		}
		GameObject go = new GameObject("BloxyMobileRuntime");
		go.hideFlags = HideFlags.HideInHierarchy;
		UnityEngine.Object.DontDestroyOnLoad(go);
		controls = go.AddComponent<BloxyMobileControls>();
	}

	private static void Apply()
	{
		DisableLegacyMobileControls();
	}

	public static void DisableLegacyMobileControls()
	{
		try
		{
			GameObject mcRoot = GameObject.Find("MobileControls");
			if (mcRoot != null && mcRoot.activeSelf)
			{
				mcRoot.SetActive(false);
			}

			MobileController mc = FindObjectIncludingInactive<MobileController>();
			if (mc != null)
			{
				if (mc.enabled)
				{
					mc.enabled = false;
				}
				if (mc.simpleControls != null && mc.simpleControls.activeSelf)
				{
					mc.simpleControls.SetActive(false);
				}
				if (mc.proControls != null && mc.proControls.activeSelf)
				{
					mc.proControls.SetActive(false);
				}
				if (mc.gameObject.activeSelf && mc.gameObject.name == "MobileControls")
				{
					mc.gameObject.SetActive(false);
				}
			}

			PlayerScript ps = FindObjectIncludingInactive<PlayerScript>();
			if (ps != null)
			{
				DisableCanvas(ps.mobile1);
				DisableCanvas(ps.mobile2);
			}
		}
		catch (Exception)
		{
		}
	}

	private static void DisableCanvas(Canvas canvas)
	{
		if (canvas == null)
		{
			return;
		}
		if (canvas.enabled)
		{
			canvas.enabled = false;
		}
		if (canvas.gameObject.activeSelf)
		{
			canvas.gameObject.SetActive(false);
		}
	}

	private static T FindObjectIncludingInactive<T>() where T : Component
	{
		T[] all = Resources.FindObjectsOfTypeAll<T>();
		for (int i = 0; i < all.Length; i++)
		{
			T c = all[i];
			if (c == null)
			{
				continue;
			}
			GameObject go = c.gameObject;
			if (go != null && go.scene.IsValid() && go.scene.isLoaded)
			{
				return c;
			}
		}
		return null;
	}
}

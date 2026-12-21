using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Runtime-only mobile glue for the restored Daldi demo.
//  - keeps the original scene/HUD layout untouched (no resolution or canvas
//    rewriting, no moving item slots)
//  - runs at 90 FPS target
//  - disables the game's old mobile control hierarchy so Control Freak 2 is
//    the only touch control UI
//  - keeps UI touchers/event system working and wires the original HUD item
//    slots to the existing GameControllerScript slot selection as a fallback
public static class DaldiMobilePatch
{
	private static bool hooked;
	private static DaldiMobileRuntimeRunner runner;

	private static Transform itemSlots;
	private static GameControllerScript gameController;
	private static RawImage[] fallbackSlotImages;
	private static Transform fallbackSlotContainer;

	private static bool eventSystemFixed;
	private static bool itemTextRaycastDisabled;
	private static float nextSlotsSearch;
	private static float nextControllerSearch;
	private static float nextLegacySearch;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
	private static void Init()
	{
		if (!hooked)
		{
			SceneManager.sceneLoaded += OnSceneLoaded;
			hooked = true;
		}
		EnsureRunner();
		ApplyFrameRate();
		ResetSceneState();
		Apply();
	}

	private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
	{
		EnsureRunner();
		ApplyFrameRate();
		ResetSceneState();
		Apply();
	}

	private static void ApplyFrameRate()
	{
		try
		{
			PropertyInfo vsync = typeof(QualitySettings).GetProperty("vSyncCount", BindingFlags.Public | BindingFlags.Static);
			if (vsync != null && vsync.CanWrite)
			{
				vsync.SetValue(null, 0, null);
			}
			PropertyInfo target = typeof(Application).GetProperty("targetFrameRate", BindingFlags.Public | BindingFlags.Static);
			if (target != null && target.CanWrite)
			{
				target.SetValue(null, 90, null);
			}
		}
		catch (Exception)
		{
		}
	}

	private static void ResetSceneState()
	{
		itemSlots = null;
		gameController = null;
		fallbackSlotImages = null;
		fallbackSlotContainer = null;
		eventSystemFixed = false;
		itemTextRaycastDisabled = false;
		nextSlotsSearch = 0f;
		nextControllerSearch = 0f;
		nextLegacySearch = 0f;
		DaldiMobileInput.ClearAll();
	}

	private static void EnsureRunner()
	{
		if (runner != null)
		{
			return;
		}
		GameObject go = new GameObject("DaldiMobileRuntime");
		go.hideFlags = HideFlags.HideInHierarchy;
		UnityEngine.Object.DontDestroyOnLoad(go);
		runner = go.AddComponent<DaldiMobileRuntimeRunner>();
		go.AddComponent<DaldiMobileControls>();
	}

	private static void Apply()
	{
		EnsureEventSystem();
		DisableLegacyMobileControls();
		Transform slots = ResolveItemSlots();
		if (slots != null)
		{
			DisableItemTextRaycast(slots);
			ResolveGameController();
			EnsureItemSlotInteraction();
		}
	}

	// Called periodically by the hidden runner.
	internal static void Poll()
	{
		if (!eventSystemFixed)
		{
			EnsureEventSystem();
		}
		if (Time.unscaledTime >= nextLegacySearch)
		{
			nextLegacySearch = Time.unscaledTime + 1f;
			DisableLegacyMobileControls();
		}
		if (itemSlots == null && Time.unscaledTime >= nextSlotsSearch)
		{
			nextSlotsSearch = Time.unscaledTime + 0.75f;
			Transform slots = ResolveItemSlots();
			if (slots != null)
			{
				DisableItemTextRaycast(slots);
			}
		}
		if (itemSlots != null)
		{
			if (!itemTextRaycastDisabled)
			{
				DisableItemTextRaycast(itemSlots);
			}
			if (gameController == null && Time.unscaledTime >= nextControllerSearch)
			{
				nextControllerSearch = Time.unscaledTime + 0.75f;
				ResolveGameController();
			}
			EnsureItemSlotInteraction();
		}
	}

	// The demo scene still contains the old SimpleTouch/ProTouch mobile
	// hierarchy. CF2 replaces it completely; keep it disabled everywhere.
	private static void DisableLegacyMobileControls()
	{
		Transform root = FindInScene("Player/PlayerVCam/MobileControls");
		if (root != null && root.gameObject.activeSelf)
		{
			root.gameObject.SetActive(false);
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

	private static Transform ResolveItemSlots()
	{
		if (itemSlots != null)
		{
			return itemSlots;
		}
		GameObject slots = GameObject.Find("UI/Hud/ItemSlots");
		if (slots == null)
		{
			slots = GameObject.Find("ItemSlots");
		}
		if (slots != null)
		{
			itemSlots = slots.transform;
			return itemSlots;
		}
		itemSlots = FindInScene("UI/Hud/ItemSlots");
		if (itemSlots == null)
		{
			itemSlots = FindInScene("ItemSlots");
		}
		return itemSlots;
	}

	private static void DisableItemTextRaycast(Transform slots)
	{
		if (itemTextRaycastDisabled || slots == null)
		{
			return;
		}
		// The "There's nothing..." label overlaps the lower part of the slot
		// row; it is display-only and must not swallow touches meant for slots.
		Transform text = slots.Find("ItemText");
		if (text != null)
		{
			Graphic graphic = text.GetComponent<Graphic>();
			if (graphic != null)
			{
				graphic.raycastTarget = false;
			}
		}
		itemTextRaycastDisabled = true;
	}

	private static Transform FindInScene(string path)
	{
		if (string.IsNullOrEmpty(path))
		{
			return null;
		}
		int slash = path.IndexOf('/');
		string rootName = slash >= 0 ? path.Substring(0, slash) : path;
		string rest = slash >= 0 ? path.Substring(slash + 1) : null;
		GameObject root = GameObject.Find(rootName);
		if (root == null)
		{
			return null;
		}
		if (rest == null)
		{
			return root.transform;
		}
		return root.transform.Find(rest);
	}

	private static T FindObjectIncludingInactive<T>() where T : UnityEngine.Object
	{
		T[] all = UnityEngine.Object.FindObjectsOfType<T>(true);
		for (int i = 0; i < all.Length; i++)
		{
			if (all[i] != null)
			{
				return all[i];
			}
		}
		return null;
	}

	internal static GameControllerScript ResolveGameControllerPublic()
	{
		return ResolveGameController();
	}

	private static GameControllerScript ResolveGameController()
	{
		if (gameController != null)
		{
			return gameController;
		}
		Transform player = FindInScene("Player");
		if (player != null)
		{
			PlayerScript ps = player.GetComponent<PlayerScript>();
			if (ps != null && ps.gc != null)
			{
				gameController = ps.gc;
				return gameController;
			}
		}
		gameController = FindObjectIncludingInactive<GameControllerScript>();
		return gameController;
	}

	private static void EnsureItemSlotInteraction()
	{
		GameControllerScript gc = gameController;
		RawImage[] slots = gc != null ? gc.itemSlot : null;
		bool attached = false;

		if (slots != null && slots.Length > 0)
		{
			for (int i = 0; i < slots.Length; i++)
			{
				RawImage slot = slots[i];
				if (slot == null)
				{
					continue;
				}
				AttachSlotHandler(slot, gc, i);
				attached = true;
			}
		}

		if (!attached)
		{
			Transform container = ResolveItemSlots();
			if (container != null)
			{
				RawImage[] fallback = ResolveFallbackSlots(container);
				for (int i = 0; i < fallback.Length; i++)
				{
					RawImage slot = fallback[i];
					if (slot == null)
					{
						continue;
					}
					int index = ParseTrailingIndex(slot.gameObject.name);
					if (index < 0)
					{
						index = i;
					}
					AttachSlotHandler(slot, gc, index);
					attached = true;
				}
			}
		}

		if (attached)
		{
			EnsureRaycasterForSlots();
			EnsureEventSystem();
		}
	}

	private static RawImage[] ResolveFallbackSlots(Transform container)
	{
		if (container == null)
		{
			return new RawImage[0];
		}
		if (fallbackSlotContainer == container && fallbackSlotImages != null && fallbackSlotImages.Length > 0)
		{
			bool alive = true;
			for (int i = 0; i < fallbackSlotImages.Length; i++)
			{
				if (fallbackSlotImages[i] == null)
				{
					alive = false;
					break;
				}
			}
			if (alive)
			{
				return fallbackSlotImages;
			}
		}

		fallbackSlotContainer = container;
		RawImage[] all = container.GetComponentsInChildren<RawImage>(true);
		List<KeyValuePair<int, RawImage>> named = new List<KeyValuePair<int, RawImage>>();
		for (int i = 0; i < all.Length; i++)
		{
			RawImage ri = all[i];
			if (ri == null)
			{
				continue;
			}
			string n = ri.gameObject.name;
			if (n != null && n.StartsWith("ItemSlot", StringComparison.Ordinal))
			{
				named.Add(new KeyValuePair<int, RawImage>(ParseTrailingIndex(n), ri));
			}
		}
		if (named.Count > 0)
		{
			named.Sort(delegate(KeyValuePair<int, RawImage> a, KeyValuePair<int, RawImage> b)
			{
				return a.Key.CompareTo(b.Key);
			});
			fallbackSlotImages = new RawImage[named.Count];
			for (int i = 0; i < named.Count; i++)
			{
				fallbackSlotImages[i] = named[i].Value;
			}
		}
		else
		{
			fallbackSlotImages = all;
		}
		return fallbackSlotImages;
	}

	private static void AttachSlotHandler(RawImage slot, GameControllerScript gc, int index)
	{
		if (slot == null)
		{
			return;
		}
		slot.raycastTarget = true;
		slot.raycastPadding = new Vector4(-4f, -4f, -4f, -4f);
		DaldiItemSlotClickRelay relay = slot.GetComponent<DaldiItemSlotClickRelay>();
		if (relay == null)
		{
			relay = slot.gameObject.AddComponent<DaldiItemSlotClickRelay>();
		}
		relay.controller = gc;
		relay.slotIndex = index;
	}

	private static void EnsureRaycasterForSlots()
	{
		Transform container = itemSlots;
		Canvas canvas = container != null ? container.GetComponentInParent<Canvas>() : null;
		if (canvas == null && gameController != null && gameController.itemSlot != null)
		{
			for (int i = 0; i < gameController.itemSlot.Length; i++)
			{
				RawImage slot = gameController.itemSlot[i];
				if (slot == null)
				{
					continue;
				}
				canvas = slot.GetComponentInParent<Canvas>();
				if (canvas != null)
				{
					break;
				}
			}
		}
		if (canvas == null)
		{
			return;
		}
		GraphicRaycaster raycaster = canvas.GetComponent<GraphicRaycaster>();
		if (raycaster == null)
		{
			raycaster = canvas.gameObject.AddComponent<GraphicRaycaster>();
		}
		if (!raycaster.enabled)
		{
			raycaster.enabled = true;
		}
	}

	private static void EnsureEventSystem()
	{
		if (eventSystemFixed)
		{
			return;
		}
		EventSystem existing = EventSystem.current;
		if (existing == null)
		{
			existing = FindObjectIncludingInactive<EventSystem>();
		}
		if (existing == null)
		{
			GameObject go = new GameObject("EventSystem");
			go.AddComponent<EventSystem>();
			go.AddComponent<StandaloneInputModule>();
			eventSystemFixed = true;
			return;
		}
		bool hadInputSystemModule = false;
		MonoBehaviour[] modules = existing.GetComponents<MonoBehaviour>();
		for (int i = 0; i < modules.Length; i++)
		{
			MonoBehaviour mb = modules[i];
			if (mb != null && mb.GetType().Name == "InputSystemUIInputModule")
			{
				if (mb.enabled)
				{
					mb.enabled = false;
				}
				hadInputSystemModule = true;
			}
		}
		StandaloneInputModule standalone = existing.GetComponent<StandaloneInputModule>();
		if (standalone == null)
		{
			standalone = existing.gameObject.AddComponent<StandaloneInputModule>();
		}
		standalone.enabled = true;
		if (!existing.gameObject.activeSelf)
		{
			existing.gameObject.SetActive(true);
		}
		if (!existing.enabled)
		{
			existing.enabled = true;
		}
		if (hadInputSystemModule)
		{
			existing.gameObject.SetActive(false);
			existing.gameObject.SetActive(true);
		}
		eventSystemFixed = true;
	}

	private static int ParseTrailingIndex(string name)
	{
		if (string.IsNullOrEmpty(name))
		{
			return -1;
		}
		int end = name.Length;
		int start = end;
		while (start > 0 && name[start - 1] >= '0' && name[start - 1] <= '9')
		{
			start--;
		}
		if (start == end)
		{
			return -1;
		}
		int value = 0;
		for (int i = start; i < end; i++)
		{
			value = value * 10 + (name[i] - '0');
			if (value > 100000)
			{
				return -1;
			}
		}
		return value;
	}
}

// Hidden, persistent poller so handlers are rebuilt/re-attached after a scene load.
internal sealed class DaldiMobileRuntimeRunner : MonoBehaviour
{
	private float nextPoll;

	private void Update()
	{
		if (Time.unscaledTime < nextPoll)
		{
			return;
		}
		nextPoll = Time.unscaledTime + 0.35f;
		DaldiMobilePatch.Poll();
	}
}

// Click relay attached at runtime to each inventory item slot RawImage.
internal sealed class DaldiItemSlotClickRelay : MonoBehaviour, IPointerClickHandler
{
	public GameControllerScript controller;
	public int slotIndex;

	public void OnPointerClick(PointerEventData eventData)
	{
		if (eventData != null && eventData.button != PointerEventData.InputButton.Left)
		{
			return;
		}
		GameControllerScript gc = controller != null ? controller : DaldiMobilePatch.ResolveGameControllerPublic();
		if (gc == null)
		{
			return;
		}
		gc.SelectItemSlot(slotIndex);
	}
}

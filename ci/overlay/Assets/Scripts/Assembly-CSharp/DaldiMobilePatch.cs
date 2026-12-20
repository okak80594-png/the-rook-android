using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Runtime-only mobile layout/input tweaks for the restored Daldi demo.
public static class DaldiMobilePatch
{
	// Controls in the mobile control canvases (touch buttons, joystick and
	// touch pads) are uniformly shrunk around their own anchors. 0.82 keeps
	// them comfortably tappable while taking noticeably less screen space.
	private const float MobileControlScale = 0.82f;

	private static bool hooked;
	private static DaldiMobileRuntimeRunner runner;

	private static Transform itemSlots;
	private static GameControllerScript gameController;
	private static RawImage[] fallbackSlotImages;
	private static Transform fallbackSlotContainer;

	private static bool mobileControlsDiscovered;
	private static readonly List<Canvas> mobileCanvases = new List<Canvas>();
	private static readonly HashSet<int> scaledControls = new HashSet<int>();

	private static bool anySlotHandlerAttached;
	private static bool eventSystemFixed;
	private static bool itemTextRaycastDisabled;
	private static float nextSlotsSearch;
	private static float nextControllerSearch;
	private static float nextUiFix;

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
		mobileControlsDiscovered = false;
		mobileCanvases.Clear();
		scaledControls.Clear();
		anySlotHandlerAttached = false;
		eventSystemFixed = false;
		itemTextRaycastDisabled = false;
		nextSlotsSearch = 0f;
		nextControllerSearch = 0f;
		nextUiFix = 0f;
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

	private static void ForceResolution()
	{
		try
		{
			if (Screen.width != 1280 || Screen.height != 720)
			{
				Screen.SetResolution(1280, 720, true);
			}
		}
		catch (Exception)
		{
		}
	}

	private static void NormalizeUi()
	{
		CanvasScaler[] scalers = UnityEngine.Object.FindObjectsOfType<CanvasScaler>(true);
		for (int i = 0; i < scalers.Length; i++)
		{
			CanvasScaler scaler = scalers[i];
			if (scaler == null)
			{
				continue;
			}
			Canvas canvas = scaler.GetComponent<Canvas>();
			if (canvas != null && canvas.renderMode == RenderMode.WorldSpace)
			{
				continue;
			}
			if (scaler.uiScaleMode != CanvasScaler.ScaleMode.ScaleWithScreenSize)
			{
				scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
			}
			if (scaler.referenceResolution.x != 1280f || scaler.referenceResolution.y != 720f)
			{
				scaler.referenceResolution = new Vector2(1280f, 720f);
			}
			if (scaler.screenMatchMode != CanvasScaler.ScreenMatchMode.MatchWidthOrHeight)
			{
				scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
			}
			if (Mathf.Abs(scaler.matchWidthOrHeight - 1f) > 0.001f)
			{
				scaler.matchWidthOrHeight = 1f;
			}
		}
	}

	private static void Apply()
	{
		ForceResolution();
		NormalizeUi();
		// Move the item inventory away from the top-right corner to the free
		// area on the left, just under the notebook counter.
		Transform slots = ResolveItemSlots();
		if (slots != null)
		{
			PlaceItemSlots(slots);
		}

		ApplyMobileControlScale();

		if (slots != null)
		{
			ResolveGameController();
			EnsureItemSlotInteraction();
		}
		EnsureEventSystem();
	}

	// Called periodically by the hidden runner. Cheap when everything is set up.
	internal static void Poll()
	{
		if (itemSlots != null)
		{
			PlaceItemSlots(itemSlots);
		}
		else if (Time.unscaledTime >= nextSlotsSearch)
		{
			nextSlotsSearch = Time.unscaledTime + 0.75f;
			Transform slots = ResolveItemSlots();
			if (slots != null)
			{
				PlaceItemSlots(slots);
			}
		}

		if (Time.unscaledTime >= nextUiFix)
		{
			nextUiFix = Time.unscaledTime + 0.75f;
			NormalizeUi();
		}
		ApplyMobileControlScale();
		if (!eventSystemFixed)
		{
			EnsureEventSystem();
		}

		// Item slot/GameController polling only matters once an inventory exists;
		// avoids repeated scene scans in menu-only scenes.
		if (itemSlots != null)
		{
			if (gameController == null && Time.unscaledTime >= nextControllerSearch)
			{
				nextControllerSearch = Time.unscaledTime + 0.75f;
				ResolveGameController();
			}
			EnsureItemSlotInteraction();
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
		// Find including inactive hierarchies (e.g. while the HUD is hidden).
		itemSlots = FindInScene("UI/Hud/ItemSlots");
		if (itemSlots == null)
		{
			itemSlots = FindInScene("ItemSlots");
		}
		return itemSlots;
	}

	private static void PlaceItemSlots(Transform slots)
	{
		if (slots == null)
		{
			return;
		}
		RectTransform rt = slots.GetComponent<RectTransform>();
		if (rt == null)
		{
			return;
		}
		rt.anchorMin = new Vector2(0f, 1f);
		rt.anchorMax = new Vector2(0f, 1f);
		rt.pivot = new Vector2(0f, 1f);
		rt.anchoredPosition = new Vector2(10f, -85f);

		if (!itemTextRaycastDisabled)
		{
			// The "There's nothing..." label overlaps the lower part of the
			// slot row; it is display-only and must not swallow touches meant
			// for the item slots.
			Transform text = slots.Find("ItemText");
			if (text != null)
			{
				Graphic graphic = text.GetComponent<Graphic>();
				if (graphic != null)
				{
					graphic.raycastTarget = false;
				}
				itemTextRaycastDisabled = true;
			}
		}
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
		// GameObject.Find only sees active objects, but Transform.Find below
		// still finds inactive children under an active root (e.g. mobile
		// controls or a hidden HUD).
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

	// Unity stubs expose FindObjectsOfType<T>(includeInactive) but not
	// FindObjectOfType<T>(includeInactive), so wrap the former.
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

	private static void ApplyMobileControlScale()
	{
		if (!mobileControlsDiscovered)
		{
			DiscoverMobileCanvases();
		}
		for (int i = 0; i < mobileCanvases.Count; i++)
		{
			ScaleCanvasControls(mobileCanvases[i]);
		}
	}

	private static void DiscoverMobileCanvases()
	{
		mobileControlsDiscovered = true;
		List<Canvas> found = new List<Canvas>();

		// 1. PlayerScript.mobile1 / mobile2 (SimpleTouchDPI / SimpleTouchScaled).
		PlayerScript ps = null;
		GameObject playerGo = GameObject.Find("Player");
		if (playerGo != null)
		{
			ps = playerGo.GetComponent<PlayerScript>();
		}
		if (ps == null)
		{
			ps = FindObjectIncludingInactive<PlayerScript>();
		}
		if (ps != null)
		{
			AddCanvas(found, ps.mobile1);
			AddCanvas(found, ps.mobile2);
			Transform a = ps.mobile1 != null ? ps.mobile1.transform : null;
			if (a == null && ps.mobile2 != null)
			{
				a = ps.mobile2.transform;
			}
			if (a != null && a.parent != null)
			{
				// SimpleTouch (parent of both canvases) -> MobileControls root.
				Transform root = a.parent.parent != null ? a.parent.parent : a.parent;
				AddCanvasesUnder(found, root);
			}
		}

		// 2. MobileController.simpleControls / proControls and its root.
		Transform mcTransform = FindInScene("Player/PlayerVCam/MobileControls");
		MobileController mc = mcTransform != null ? mcTransform.GetComponent<MobileController>() : null;
		if (mc == null)
		{
			mc = FindObjectIncludingInactive<MobileController>();
		}
		if (mc != null)
		{
			AddCanvas(found, mc.GetComponent<Canvas>());
			if (mc.simpleControls != null)
			{
				AddCanvasesUnder(found, mc.simpleControls.transform);
			}
			if (mc.proControls != null)
			{
				AddCanvasesUnder(found, mc.proControls.transform);
			}
			AddCanvasesUnder(found, mc.transform);
		}

		// 3. Fallback: scene canvases known to hold mobile controls.
		if (found.Count == 0)
		{
			Canvas[] all = UnityEngine.Object.FindObjectsOfType<Canvas>(true);
			for (int i = 0; i < all.Length; i++)
			{
				Canvas c = all[i];
				if (c == null)
				{
					continue;
				}
				string n = c.gameObject.name;
				if (n == "SimpleTouchDPI" || n == "SimpleTouchScaled" || n == "ProTouch" || HasAncestorNamed(c.transform.parent, "MobileControls"))
				{
					AddCanvas(found, c);
				}
			}
		}

		for (int i = 0; i < found.Count; i++)
		{
			AddCanvas(mobileCanvases, found[i]);
		}
	}

	private static void AddCanvasesUnder(List<Canvas> list, Transform root)
	{
		if (root == null)
		{
			return;
		}
		Canvas[] canvases = root.GetComponentsInChildren<Canvas>(true);
		for (int i = 0; i < canvases.Length; i++)
		{
			AddCanvas(list, canvases[i]);
		}
	}

	private static void AddCanvas(List<Canvas> list, Canvas canvas)
	{
		if (canvas == null || list.Contains(canvas))
		{
			return;
		}
		list.Add(canvas);
	}

	private static bool HasAncestorNamed(Transform t, string name)
	{
		int guard = 0;
		while (t != null && guard++ < 64)
		{
			if (t.name == name)
			{
				return true;
			}
			t = t.parent;
		}
		return false;
	}

	private static void ScaleCanvasControls(Canvas canvas)
	{
		if (canvas == null)
		{
			return;
		}
		Transform canvasTransform = canvas.transform;
		Transform content = null;

		// The scene hierarchy puts all controls under "Touch Controller"
		// (SimpleTouchDPI/ProTouch) or "Touch ControllerScaled".
		int childCount = canvasTransform.childCount;
		for (int i = 0; i < childCount; i++)
		{
			Transform child = canvasTransform.GetChild(i);
			if (child != null && child.name != null && child.name.StartsWith("Touch Controller", StringComparison.Ordinal))
			{
				content = child;
				break;
			}
		}

		if (content != null)
		{
			// Shrink each control around its own anchor so controls stay in
			// their corners/edges instead of drifting toward the middle.
			int count = content.childCount;
			for (int i = 0; i < count; i++)
			{
				ScaleControl(content.GetChild(i));
			}
		}
		else
		{
			int count = canvasTransform.childCount;
			for (int i = 0; i < count; i++)
			{
				ScaleControl(canvasTransform.GetChild(i));
			}
		}
	}

	private static void ScaleControl(Transform control)
	{
		if (control == null)
		{
			return;
		}
		int id = control.GetInstanceID();
		if (scaledControls.Contains(id))
		{
			return;
		}
		RectTransform rt = control as RectTransform;
		if (rt == null)
		{
			rt = control.GetComponent<RectTransform>();
		}
		if (rt == null)
		{
			return;
		}
		Vector3 scale = rt.localScale;
		// Do not lock in a zero scale if a control is temporarily collapsed;
		// retry on a later poll when it has a real size again.
		if (Mathf.Approximately(scale.x, 0f) || Mathf.Approximately(scale.y, 0f))
		{
			return;
		}
		float sx = Mathf.Abs(scale.x - 1f) < 0.01f ? 1f : scale.x;
		float sy = Mathf.Abs(scale.y - 1f) < 0.01f ? 1f : scale.y;
		rt.localScale = new Vector3(sx * MobileControlScale, sy * MobileControlScale, scale.z);
		scaledControls.Add(id);
	}

	// ISIL/resolution note: the game only uses this instance when present.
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
			// Fallback (e.g. before GameControllerScript.itemSlot is assigned):
			// use the ItemSlot0..4 RawImages below UI/Hud/ItemSlots.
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
			anySlotHandlerAttached = true;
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
		// Make sure the slot image receives pointer/touch raycasts. Its
		// texture/data updates are left completely to GameControllerScript.
		slot.raycastTarget = true;
		// Slightly expand the touch area (visually unchanged) since the slots
		// are small on a phone screen.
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
			if (!anySlotHandlerAttached)
			{
				return;
			}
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

// Hidden, persistent poller so handlers are rebuilt/re-attached when the HUD or
// GameControllerScript appears (or after a scene load).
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

// Fallback binding so this file also compiles/runs before/without a direct
// GameControllerScript.SelectItemSlot(int) declaration. When the instance
// method exists it is bound directly by the compiler and this wrapper is unused.
internal static class DaldiGameControllerExtensions
{
	private static bool selectLookupDone;
	private static MethodInfo selectMethod;
	private static bool updateLookupDone;
	private static MethodInfo updateMethod;

	public static void SelectItemSlot(this GameControllerScript gc, int index)
	{
		if (gc == null)
		{
			return;
		}
		if (!selectLookupDone)
		{
			selectLookupDone = true;
			selectMethod = typeof(GameControllerScript).GetMethod("SelectItemSlot", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, new Type[] { typeof(int) }, null);
		}
		if (selectMethod != null)
		{
			selectMethod.Invoke(gc, new object[] { index });
			return;
		}
		RawImage[] slots = gc.itemSlot;
		if (slots == null || slots.Length == 0)
		{
			return;
		}
		if (index < 0)
		{
			index = 0;
		}
		if (index >= slots.Length)
		{
			index = slots.Length - 1;
		}
		gc.itemSelected = index;
		if (!updateLookupDone)
		{
			updateLookupDone = true;
			updateMethod = typeof(GameControllerScript).GetMethod("UpdateItemSelection", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
		}
		if (updateMethod != null)
		{
			updateMethod.Invoke(gc, null);
		}
	}
}

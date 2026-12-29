using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MenuController : MonoBehaviour
{
	public UIController uc;
	public Selectable firstButton;
	public Selectable dummyButtonPC;
	public Selectable dummyButtonElse;
	public GameObject back;

	private static readonly string[] MapScenes =
	{
		"LappingSchool",
		"SchoolHouse",
		"CrackHouse",
		"ShitHouse",
		"EpicHouse",
		"PublicDemo",
		"The8Pages",
		"War"
	};

	private static readonly string[] MapLabels =
	{
		"LAPPING SCHOOL",
		"SCHOOLHOUSE",
		"CRACKHOUSE",
		"SHITHOUSE",
		"EPIC HOUSE",
		"PUBLIC DEMO",
		"SLENDYB'S FOREST",
		"ROBOT WAR"
	};

	private static readonly Color[] MapColors =
	{
		new Color(0.98f, 0.78f, 0.20f, 1f),
		new Color(0.48f, 0.78f, 0.98f, 1f),
		new Color(0.96f, 0.60f, 0.52f, 1f),
		new Color(0.80f, 0.72f, 0.52f, 1f),
		new Color(0.74f, 0.62f, 0.96f, 1f),
		new Color(0.50f, 0.86f, 0.68f, 1f),
		new Color(0.42f, 0.76f, 0.44f, 1f),
		new Color(0.78f, 0.80f, 0.86f, 1f)
	};

	private GUIStyle btnStyle;
	private GUIStyle titleStyle;
	private GUIStyle subStyle;
	private GUIStyle mapStyle;
	private GUIStyle bottomStyle;
	private GUIStyle mapsButtonStyle;
	private GameObject[] hideWhenOpen;
	private Canvas nativeCanvas;
	private float tapLock;
	private bool ownsOverlay;
	private bool mapMode = true;
	private int pendingNativeEnableFrame = -1;

	private void Start()
	{
		Time.timeScale = 1f;
		AudioListener.pause = false;
		Cursor.lockState = CursorLockMode.None;
		Cursor.visible = true;
		// MainMenu has one MenuController on every panel; only the active
		// MainMenu panel must draw and handle the Android map selector.
		ownsOverlay = gameObject.name == "MainMenu";
		if (!ownsOverlay) return;

		nativeCanvas = GetComponent<Canvas>();
		if (nativeCanvas != null) nativeCanvas.enabled = false;
		RenameNativeLabels();

		List<GameObject> list = new List<GameObject>();
		string[] names = { "PlayMenu", "OptionsMenu", "Credits", "UISizeMenu", "MobileControlsMenu", "Controls", "ControlMapper", "ModifiersMen", "Story", "MenuMenu", "Old", "LoadScreen" };
		foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
		{
			foreach (string n in names)
			{
				FindDeepAll(root.transform, n, list);
			}
		}
		hideWhenOpen = list.ToArray();

		btnStyle = new GUIStyle(GUI.skin.box);
		btnStyle.alignment = TextAnchor.MiddleCenter;
		btnStyle.fontStyle = FontStyle.Bold;
		btnStyle.normal.textColor = Color.black;

		titleStyle = new GUIStyle(GUI.skin.label);
		titleStyle.alignment = TextAnchor.MiddleCenter;
		titleStyle.fontStyle = FontStyle.Bold;
		titleStyle.normal.textColor = Color.white;

		subStyle = new GUIStyle(GUI.skin.label);
		subStyle.alignment = TextAnchor.MiddleCenter;
		subStyle.fontStyle = FontStyle.Bold;
		subStyle.normal.textColor = new Color(0.85f, 0.88f, 0.95f, 1f);

		mapStyle = new GUIStyle(GUI.skin.box);
		mapStyle.alignment = TextAnchor.MiddleCenter;
		mapStyle.fontStyle = FontStyle.Bold;
		mapStyle.normal.textColor = new Color(0.04f, 0.04f, 0.06f, 1f);

		bottomStyle = new GUIStyle(GUI.skin.box);
		bottomStyle.alignment = TextAnchor.MiddleCenter;
		bottomStyle.fontStyle = FontStyle.Bold;
		bottomStyle.normal.textColor = Color.white;

		mapsButtonStyle = new GUIStyle(GUI.skin.box);
		mapsButtonStyle.alignment = TextAnchor.MiddleCenter;
		mapsButtonStyle.fontStyle = FontStyle.Bold;
		mapsButtonStyle.normal.textColor = Color.black;
	}

	private static void FindDeepAll(Transform root, string name, List<GameObject> list)
	{
		if (root == null) return;
		if (root.name == name) list.Add(root.gameObject);
		for (int i = 0; i < root.childCount; i++)
		{
			FindDeepAll(root.GetChild(i), name, list);
		}
	}

	private void RenameNativeLabels()
	{
		RenameLabel("Schoolhouse", "Schoolhouse");
		RenameLabel("SchoolhouseBlox", "Lapping School");
		RenameLabel("Crackhouse", "Crackhouse");
		RenameLabel("Shithouse", "Shithouse");
		RenameLabel("Epichouse", "Epic House");
		RenameLabel("Public Demo", "Public Demo");
		RenameLabel("Slender", "SlendyB's Forest");
		RenameLabel("RobotWar", "Robot War");
	}

	private void RenameLabel(string objectName, string newText)
	{
		foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
		{
			Transform[] all = root.GetComponentsInChildren<Transform>(true);
			for (int i = 0; i < all.Length; i++)
			{
				Transform t = all[i];
				if (t == null || t.name != objectName) continue;
				bool changed = false;
				foreach (TMP_Text tmp in t.GetComponentsInChildren<TMP_Text>(true))
				{
					if (tmp != null) { tmp.text = newText; changed = true; }
				}
				foreach (UnityEngine.UI.Text txt in t.GetComponentsInChildren<UnityEngine.UI.Text>(true))
				{
					if (txt != null) { txt.text = newText; changed = true; }
				}
				if (changed) return;
			}
		}
	}

	private bool OverlayVisible()
	{
		if (!ownsOverlay) return false;
		if (SceneManager.GetActiveScene().name != "MainMenu") return false;
		if (hideWhenOpen != null)
		{
			foreach (GameObject go in hideWhenOpen)
			{
				if (go != null && go.scene.IsValid() && go.activeInHierarchy) return false;
			}
		}
		return true;
	}

	private Rect GridRect()
	{
		float marginX = Mathf.Max(20f, Screen.width * 0.035f);
		float top = Screen.height * 0.17f;
		float bottom = Screen.height * 0.13f;
		return new Rect(marginX, top, Mathf.Max(100f, Screen.width - marginX * 2f), Mathf.Max(100f, Screen.height - top - bottom));
	}

	private Rect MapRect(int index)
	{
		Rect g = GridRect();
		float gapX = Mathf.Max(12f, Screen.width * 0.018f);
		float gapY = Mathf.Max(10f, Screen.height * 0.022f);
		float bw = (g.width - gapX) * 0.5f;
		float bh = (g.height - gapY * 3f) / 4f;
		int col = index % 2;
		int row = index / 2;
		return new Rect(g.x + col * (bw + gapX), g.y + row * (bh + gapY), bw, bh);
	}

	private Rect MoreRect()
	{
		float marginX = Mathf.Max(20f, Screen.width * 0.035f);
		float h = Mathf.Max(44f, Screen.height * 0.075f);
		float w = Mathf.Min(Screen.width * 0.30f, 620f);
		return new Rect(marginX, Screen.height - h - Screen.height * 0.03f, w, h);
	}

	private Rect ExitRect()
	{
		float marginX = Mathf.Max(20f, Screen.width * 0.035f);
		float h = Mathf.Max(44f, Screen.height * 0.075f);
		float w = Mathf.Min(Screen.width * 0.22f, 420f);
		return new Rect(Screen.width - w - marginX, Screen.height - h - Screen.height * 0.03f, w, h);
	}

	private Rect MapsToggleRect()
	{
		float w = Mathf.Max(140f, Screen.width * 0.12f);
		float h = Mathf.Max(44f, Screen.height * 0.075f);
		return new Rect(Screen.width * 0.025f, Screen.height * 0.035f, w, h);
	}

	private bool ReadTap(out Vector2 p)
	{
		p = Vector2.zero;
		for (int i = 0; i < Input.touchCount; i++)
		{
			Touch t = Input.GetTouch(i);
			if (t.phase == TouchPhase.Began)
			{
				p = new Vector2(t.position.x, Screen.height - t.position.y);
				return true;
			}
		}
		if (Input.GetMouseButtonDown(0))
		{
			p = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y);
			return true;
		}
		return false;
	}

	private void Update()
	{
		if (tapLock > 0f) tapLock -= Time.unscaledDeltaTime;
		if (!ownsOverlay) return;

		if (!mapMode && pendingNativeEnableFrame >= 0 && Time.frameCount >= pendingNativeEnableFrame)
		{
			pendingNativeEnableFrame = -1;
			if (nativeCanvas != null) nativeCanvas.enabled = true;
		}
		if (!OverlayVisible()) return;
		if (mapMode && nativeCanvas != null && nativeCanvas.enabled) nativeCanvas.enabled = false;
		if (tapLock > 0f) return;
		Vector2 p;
		if (!ReadTap(out p)) return;

		if (mapMode)
		{
			for (int i = 0; i < MapScenes.Length; i++)
			{
				if (MapRect(i).Contains(p))
				{
					tapLock = 1f;
					StartMap(MapScenes[i]);
					return;
				}
			}
			if (MoreRect().Contains(p))
			{
				tapLock = 0.3f;
				mapMode = false;
				pendingNativeEnableFrame = Time.frameCount + 2;
				return;
			}
			if (ExitRect().Contains(p))
			{
				tapLock = 0.5f;
				Application.Quit();
				return;
			}
		}
		else if (MapsToggleRect().Contains(p))
		{
			tapLock = 0.3f;
			mapMode = true;
			pendingNativeEnableFrame = -1;
			if (nativeCanvas != null) nativeCanvas.enabled = false;
		}
	}

	private void StartMap(string scene)
	{
		PlayerPrefs.SetString("bloxy_scene", scene);
		Time.timeScale = 1f;
		AudioListener.pause = false;
		SceneManager.LoadScene(scene);
	}

	private void DrawBoxButton(Rect r, string text, GUIStyle style, Color background, Color foreground)
	{
		Color prev = GUI.color;
		GUI.color = new Color(0f, 0f, 0f, 0.9f);
		GUI.DrawTexture(new Rect(r.x - 3f, r.y - 3f, r.width + 6f, r.height + 6f), Texture2D.whiteTexture);
		GUI.color = background;
		GUI.DrawTexture(r, Texture2D.whiteTexture);
		GUI.color = prev;
		Color old = style.normal.textColor;
		style.normal.textColor = foreground;
		GUI.Label(r, text, style);
		style.normal.textColor = old;
	}

	private void OnGUI()
	{
		if (!OverlayVisible()) return;
		if (btnStyle == null) return;
		GUI.depth = -1000;

		if (!mapMode)
		{
			mapsButtonStyle.fontSize = Mathf.Max(16, Mathf.RoundToInt(Screen.height * 0.036f));
			DrawBoxButton(MapsToggleRect(), "MAPS", mapsButtonStyle, new Color(0.98f, 0.78f, 0.20f, 0.96f), Color.black);
			GUI.depth = 0;
			return;
		}

		Color prevColor = GUI.color;
		GUI.color = new Color(0.035f, 0.04f, 0.065f, 0.97f);
		GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
		GUI.color = prevColor;

		titleStyle.fontSize = Mathf.Max(26, Mathf.RoundToInt(Mathf.Min(Screen.height * 0.060f, Screen.width * 0.042f)));
		GUI.Label(new Rect(0f, Screen.height * 0.025f, Screen.width, Screen.height * 0.085f), "BLOXYB'S LAPPING SCHOOL", titleStyle);
		subStyle.fontSize = Mathf.Max(17, Mathf.RoundToInt(Mathf.Min(Screen.height * 0.034f, Screen.width * 0.025f)));
		GUI.Label(new Rect(0f, Screen.height * 0.105f, Screen.width, Screen.height * 0.055f), "CHOOSE A MAP", subStyle);

		mapStyle.fontSize = Mathf.Max(18, Mathf.RoundToInt(Mathf.Min(Screen.height * 0.042f, Screen.width * 0.026f)));
		for (int i = 0; i < MapLabels.Length; i++)
		{
			Rect r = MapRect(i);
			Color prev = GUI.color;
			GUI.color = new Color(0f, 0f, 0f, 0.92f);
			GUI.DrawTexture(new Rect(r.x - 3f, r.y - 3f, r.width + 6f, r.height + 6f), Texture2D.whiteTexture);
			GUI.color = MapColors[i];
			GUI.DrawTexture(r, Texture2D.whiteTexture);
			GUI.color = prev;
			Color old = mapStyle.normal.textColor;
			mapStyle.normal.textColor = new Color(0.03f, 0.03f, 0.05f, 1f);
			GUI.Label(r, MapLabels[i], mapStyle);
			mapStyle.normal.textColor = old;
		}

		bottomStyle.fontSize = Mathf.Max(15, Mathf.RoundToInt(Mathf.Min(Screen.height * 0.032f, Screen.width * 0.02f)));
		DrawBoxButton(MoreRect(), "MORE / SETTINGS", bottomStyle, new Color(0.24f, 0.28f, 0.36f, 0.96f), Color.white);
		DrawBoxButton(ExitRect(), "EXIT GAME", bottomStyle, new Color(0.46f, 0.16f, 0.16f, 0.96f), Color.white);
		GUI.depth = 0;
	}
}

using System.Collections.Generic;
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

	private GUIStyle btnStyle;
	private GUIStyle subStyle;
	private GameObject[] hideWhenOpen;
	private float tapLock;
	private bool ownsOverlay;

	private void Start()
	{
		Time.timeScale = 1f;
		AudioListener.pause = false;
		Cursor.lockState = CursorLockMode.None;
		Cursor.visible = true;
		// MainMenu has one MenuController on every panel; only the active
		// MainMenu panel must draw and handle the Android scene shortcuts.
		ownsOverlay = gameObject.name == "MainMenu";
		if (!ownsOverlay) return;
		List<GameObject> list = new List<GameObject>();
		string[] names = { "PlayMenu", "OptionsMenu", "Credits", "UISizeMenu", "MobileControlsMenu", "Controls", "ControlMapper", "ModifiersMen", "Story" };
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
		subStyle = new GUIStyle(GUI.skin.box);
		subStyle.alignment = TextAnchor.MiddleCenter;
		subStyle.fontStyle = FontStyle.Bold;
		subStyle.normal.textColor = Color.white;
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

	private Rect LapRect()
	{
		float w = Mathf.Max(240f, Screen.width * 0.27f);
		float h = Mathf.Max(56f, Screen.height * 0.085f);
		return new Rect(Screen.width - w - Screen.width * 0.025f, Screen.height * 0.035f, w, h);
	}

	private Rect SchoolRect()
	{
		Rect r = LapRect();
		return new Rect(r.x, r.y + r.height + 10f, r.width, r.height);
	}

	private void Update()
	{
		if (tapLock > 0f) tapLock -= Time.unscaledDeltaTime;
		if (!OverlayVisible()) return;
		if (tapLock > 0f) return;
		bool tapped = false;
		Vector2 p = Vector2.zero;
		for (int i = 0; i < Input.touchCount; i++)
		{
			Touch t = Input.GetTouch(i);
			if (t.phase == TouchPhase.Began)
			{
				tapped = true;
				p = new Vector2(t.position.x, Screen.height - t.position.y);
				break;
			}
		}
		if (!tapped && Input.GetMouseButtonDown(0))
		{
			tapped = true;
			p = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y);
		}
		if (!tapped) return;
		if (LapRect().Contains(p))
		{
			tapLock = 1f;
			StartMap("LappingSchool");
		}
		else if (SchoolRect().Contains(p))
		{
			tapLock = 1f;
			StartMap("SchoolHouse");
		}
	}

	private void StartMap(string scene)
	{
		PlayerPrefs.SetString("bloxy_scene", scene);
		Time.timeScale = 1f;
		AudioListener.pause = false;
		SceneManager.LoadScene(scene);
	}

	private void OnGUI()
	{
		if (!OverlayVisible()) return;
		if (btnStyle == null) return;
		GUI.depth = -1000;
		btnStyle.fontSize = Mathf.Max(16, Mathf.RoundToInt(Screen.height * 0.038f));
		subStyle.fontSize = Mathf.Max(13, Mathf.RoundToInt(Screen.height * 0.028f));

		Rect lap = LapRect();
		Color prev = GUI.color;
		GUI.color = new Color(0.95f, 0.72f, 0.05f, 0.96f);
		GUI.DrawTexture(lap, Texture2D.whiteTexture);
		GUI.color = Color.black;
		GUI.Label(lap, "LAPPING SCHOOL", btnStyle);
		Rect school = SchoolRect();
		GUI.color = new Color(0.15f, 0.55f, 0.95f, 0.94f);
		GUI.DrawTexture(school, Texture2D.whiteTexture);
		GUI.color = Color.white;
		GUI.Label(school, "SCHOOLHOUSE", subStyle);
		GUI.color = prev;
		GUI.depth = 0;
	}
}

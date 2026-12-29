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

	private void Start()
	{
		Time.timeScale = 1f;
		AudioListener.pause = false;
		Cursor.lockState = CursorLockMode.None;
		Cursor.visible = true;
		if (uc != null)
		{
			List<GameObject> list = new List<GameObject>();
			string[] names = { "PlayMenu", "OptionsMenu", "Credits", "UISizeMenu", "MobileControlsMenu", "Controls", "ControlMapper", "ModifiersMen", "Story" };
			foreach (string n in names)
			{
				foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
				{
					Transform t = FindDeep(root.transform, n);
					if (t != null) { list.Add(t.gameObject); break; }
				}
			}
			hideWhenOpen = list.ToArray();
		}
		btnStyle = new GUIStyle(GUI.skin.box);
		btnStyle.alignment = TextAnchor.MiddleCenter;
		btnStyle.fontStyle = FontStyle.Bold;
		btnStyle.normal.textColor = Color.white;
		subStyle = new GUIStyle(GUI.skin.box);
		subStyle.alignment = TextAnchor.MiddleCenter;
		subStyle.fontStyle = FontStyle.Bold;
		subStyle.normal.textColor = Color.white;
	}

	private static Transform FindDeep(Transform root, string name)
	{
		if (root == null) return null;
		if (root.name == name) return root;
		for (int i = 0; i < root.childCount; i++)
		{
			Transform r = FindDeep(root.GetChild(i), name);
			if (r != null) return r;
		}
		return null;
	}

	private bool OverlayVisible()
	{
		if (uc == null) return false;
		if (SceneManager.GetActiveScene().name != "MainMenu") return false;
		if (hideWhenOpen != null)
		{
			foreach (GameObject go in hideWhenOpen)
			{
				if (go != null && go.activeInHierarchy) return false;
			}
		}
		return true;
	}

	private Rect LapRect()
	{
		float w = Mathf.Max(220f, Screen.width * 0.27f);
		float h = Mathf.Max(52f, Screen.height * 0.085f);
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
	}
}

using TMPro;
using UnityEngine;

public class EnterNameScript : MonoBehaviour
{
	public new TMP_InputField name;

	private bool wasFocused;

	private void Awake()
	{
		if (PlayerPrefs.HasKey("Name") && PlayerPrefs.GetInt("Renaming", 0) != 1)
		{
			LoadScene("MainMenu");
		}
	}

	private void Start()
	{
		if (name != null)
		{
			name.text = PlayerPrefs.GetString("Name", "");
			name.onEndEdit.AddListener(OnEndEdit);
			name.ActivateInputField();
		}
	}

	private void Update()
	{
		if (name == null)
		{
			return;
		}
		if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
		{
			TrySubmit();
			return;
		}
		if (name.isFocused)
		{
			wasFocused = true;
			// RS3/Android soft keyboards often only dismiss on Done; treat the
			// hardware back / keyboard close as submit when text is valid.
			if (Input.GetKeyDown(KeyCode.Escape) && !string.IsNullOrWhiteSpace(name.text))
			{
				TrySubmit();
			}
		}
		else if (wasFocused)
		{
			wasFocused = false;
			TrySubmit();
		}
	}

	private void OnEndEdit(string value)
	{
		TrySubmit();
	}

	private void TrySubmit()
	{
		if (name == null || string.IsNullOrWhiteSpace(name.text))
		{
			return;
		}
		PlayerPrefs.SetString("Name", name.text.Trim());
		PlayerPrefs.SetInt("Renaming", 0);
		PlayerPrefs.Save();
		LoadScene("MainMenu");
	}

	private void LoadScene(string sceneName)
	{
		UnityEngine.SceneManagement.SceneManager.LoadScene(sceneName);
	}
}

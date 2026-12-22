using TMPro;
using UnityEngine;

public class EnterNameScript : MonoBehaviour
{
	public new TMP_InputField name;

	private bool wasFocused;

	private bool submitted;

	private void Awake()
	{
		if (PlayerPrefs.HasKey("Name") && PlayerPrefs.GetInt("Renaming", 0) != 1)
		{
			LoadScene("MainMenu");
		}
	}

	private void Start()
	{
		if (name == null)
		{
			return;
		}
		name.shouldHideSoftKeyboard = false;
		name.shouldHideMobileInput = false;
		name.lineType = TMP_InputField.LineType.SingleLine;
		name.keyboardType = TouchScreenKeyboardType.Default;
		name.text = PlayerPrefs.GetString("Name", "");
		name.onEndEdit.AddListener(OnEndEdit);
		name.onSubmit.AddListener(OnEndEdit);
		StartCoroutine(FocusFieldNextFrame());
	}

	private System.Collections.IEnumerator FocusFieldNextFrame()
	{
		yield return null;
		if (name == null || submitted)
		{
			yield break;
		}
		if (UnityEngine.EventSystems.EventSystem.current != null)
		{
			UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(name.gameObject);
		}
		name.ActivateInputField();
	}

	private void Update()
	{
		if (name == null || submitted)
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
			// Hardware back / keyboard close on Android is treated as submit
			// when something was typed.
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
		if (submitted || name == null || string.IsNullOrWhiteSpace(name.text))
		{
			return;
		}
		submitted = true;
		PlayerPrefs.SetString("Name", name.text.Replace("\n", "").Replace("\r", "").Trim());
		PlayerPrefs.SetInt("Renaming", 0);
		PlayerPrefs.Save();
		LoadScene("MainMenu");
	}

	private void LoadScene(string sceneName)
	{
		UnityEngine.SceneManagement.SceneManager.LoadScene(sceneName);
	}
}

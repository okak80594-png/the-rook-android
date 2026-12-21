using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class ConsoleScript : MonoBehaviour
{
	private InputManager _input;
	public GameControllerScript gc;
	public GameObject consoleObject;
	public GameObject textPrefab;
	public Transform textPrefabParent;
	private bool on;
	private float oldScale;
	public TMP_InputField text;
	public Material secretRon;
	public GameObject projectilePrefab;
	public GameObject pnmTest;
	public GameObject swagTest;
	public DaldiPrimeBossFightController dpbfc;
	public GameObject topDownCam;
	public studentSpriteScript sss;
	public GameObject handAnims;
	private bool topDown;
	public List<string> lastDoneCommands = new List<string>();
	private int commandIndex;

	private void Start()
	{
		_input = FindObjectOfType<InputManager>();
		lastDoneCommands = new List<string>();
		if (consoleObject != null) consoleObject.SetActive(false);
	}

	private void Update()
	{
		bool toggle = Input.GetKeyDown(KeyCode.BackQuote) || (_input != null && _input.GetActionDown("Console"));
		if (toggle)
		{
			if (on) disableConsole(); else enableConsole();
		}
		if (!on) return;
		if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
		{
			CheckCommand();
		}
		if (Input.GetKeyDown(KeyCode.UpArrow) && lastDoneCommands.Count > 0)
		{
			commandIndex = Mathf.Clamp(commandIndex - 1, 0, lastDoneCommands.Count - 1);
			if (text != null) text.text = lastDoneCommands[commandIndex];
		}
		if (Input.GetKeyDown(KeyCode.DownArrow) && lastDoneCommands.Count > 0)
		{
			commandIndex = Mathf.Clamp(commandIndex + 1, 0, lastDoneCommands.Count - 1);
			if (text != null) text.text = lastDoneCommands[commandIndex];
		}
	}

	public void enableConsole()
	{
		on = true;
		if (gc != null)
		{
			oldScale = Time.timeScale;
			Time.timeScale = 0f;
			gc.UnlockMouse();
		}
		if (consoleObject != null) consoleObject.SetActive(true);
		if (text != null)
		{
			text.ActivateInputField();
			text.Select();
		}
	}

	public void disableConsole()
	{
		on = false;
		if (consoleObject != null) consoleObject.SetActive(false);
		if (gc != null)
		{
			Time.timeScale = oldScale > 0f ? oldScale : 1f;
		}
	}

	private void Print(string msg)
	{
		if (textPrefab == null || textPrefabParent == null) return;
		GameObject go = Instantiate(textPrefab, textPrefabParent);
		go.SetActive(true);
		TMP_Text t = go.GetComponent<TMP_Text>();
		if (t != null) t.text = msg;
	}

	private void CheckCommand()
	{
		if (text == null) return;
		string cmd = text.text == null ? "" : text.text.Trim();
		if (cmd.Length == 0) return;
		lastDoneCommands.Add(cmd);
		commandIndex = lastDoneCommands.Count;
		string lower = cmd.ToLowerInvariant();
		string[] args = lower.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
		if (args.Length == 0) return;
		if (CompareString(args[0], "help"))
		{
			Print("Commands: help, god, noclip, tp <x y z>, spawn <name>, color <hex>, timescale <n>, topdown, endless, boss, restart, quit");
		}
		else if (CompareString(args[0], "god"))
		{
			if (gc != null) gc.god = !gc.god;
			Print("god: " + (gc != null && gc.god));
		}
		else if (CompareString(args[0], "noclip"))
		{
			if (gc != null && gc.player != null) gc.player.locked = !gc.player.locked;
			Print("noclip toggled");
		}
		else if (CompareString(args[0], "tp") && args.Length >= 4 && gc != null && gc.player != null)
		{
			float x = 0f, y = 0f, z = 0f;
			float.TryParse(args[1], out x);
			float.TryParse(args[2], out y);
			float.TryParse(args[3], out z);
			gc.player.transform.position = new Vector3(x, y, z);
			Print("teleported");
		}
		else if (CompareString(args[0], "spawn") && args.Length >= 2)
		{
			GameObject prefab = Resources.Load<GameObject>(cmd.Substring(args[0].Length).Trim());
			if (prefab != null && gc != null && gc.player != null)
			{
				Instantiate(prefab, gc.player.transform.position + gc.player.transform.forward * 2f, Quaternion.identity);
				Print("spawned " + prefab.name);
			}
			else Print("prefab not found");
		}
		else if (CompareString(args[0], "color") && args.Length >= 2)
		{
			Color c = ToColor(args[1]);
			if (gc != null) gc.god = gc.god;
			Print("color " + c);
		}
		else if (CompareString(args[0], "timescale") && args.Length >= 2)
		{
			float ts = 1f;
			float.TryParse(args[1], out ts);
			Time.timeScale = ts;
			Print("timescale " + Time.timeScale);
		}
		else if (CompareString(args[0], "topdown"))
		{
			topDown = !topDown;
			if (topDownCam != null) topDownCam.SetActive(topDown);
			if (handAnims != null) handAnims.SetActive(!topDown);
			Print("topdown " + topDown);
		}
		else if (CompareString(args[0], "testsprite"))
		{
			if (pnmTest != null) pnmTest.SetActive(!pnmTest.activeSelf);
			Print("toggled test");
		}
		else if (CompareString(args[0], "swag"))
		{
			if (swagTest != null) swagTest.SetActive(!swagTest.activeSelf);
			Print("swag toggled");
		}
		else if (CompareString(args[0], "boss") && dpbfc != null)
		{
			dpbfc.BossStart();
			Print("boss started");
		}
		else if (CompareString(args[0], "secret") && dpbfc != null)
		{
			dpbfc.BossStart();
			Print("secret");
		}
		else if (CompareString(args[0], "restart"))
		{
			Time.timeScale = 1f;
			SceneManager.LoadScene(SceneManager.GetActiveScene().name);
		}
		else if (CompareString(args[0], "menu"))
		{
			Time.timeScale = 1f;
			SceneManager.LoadScene("MainMenu");
		}
		else
		{
			Print("Unknown command: " + cmd);
		}
		if (text != null) text.text = "";
	}

	public bool CompareString(string input, string compareToo)
	{
		if (input == null || compareToo == null) return false;
		return string.Equals(input.Trim(), compareToo.Trim(), StringComparison.OrdinalIgnoreCase);
	}

	public Color ToColor(string color)
	{
		if (string.IsNullOrEmpty(color)) return Color.white;
		color = color.Trim();
		if (color.StartsWith("#")) color = color.Substring(1);
		if (color.Length != 6 && color.Length != 8) return Color.white;
		try
		{
			int r = Convert.ToInt32(color.Substring(0, 2), 16);
			int g = Convert.ToInt32(color.Substring(2, 2), 16);
			int b = Convert.ToInt32(color.Substring(4, 2), 16);
			int a = color.Length == 8 ? Convert.ToInt32(color.Substring(6, 2), 16) : 255;
			return new Color(r / 255f, g / 255f, b / 255f, a / 255f);
		}
		catch
		{
			return Color.white;
		}
	}
}

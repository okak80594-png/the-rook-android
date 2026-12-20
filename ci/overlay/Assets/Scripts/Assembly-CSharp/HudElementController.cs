using GameJolt.API;
using UnityEngine;

public class HudElementController : MonoBehaviour
{
	public GameObject[] hudElements;

	public GameObject flipOff;

	public GameObject escapeHud;

	public float timer;

	private InputManager _input;

	private bool Offed;

	private void Start()
	{
		_input = FindObjectOfType<InputManager>();
	}

	private void Update()
	{
		if (timer > 0f)
		{
			timer -= Time.deltaTime;
			Offed = false;
		}
		else if (!Offed)
		{
			for (int i = 0; i < hudElements.Length; i++)
			{
				hudElements[i].SetActive(false);
			}
			Offed = true;
		}
		if (_input.GetActionDown("FlipOff") && flipOff != null && Time.timeScale != 0f)
		{
			flipOff.SetActive(false);
			flipOff.SetActive(true);
			Trophies.TryUnlock(249187);
		}
	}

	public void Active(int num, float time)
	{
		hudElements[num].SetActive(false);
		hudElements[num].SetActive(true);
		timer = time;
	}
}

using UnityEngine;

public class PauseMenuScript : MonoBehaviour
{
	public GameControllerScript gc;

	public GameObject[] students;

	public GameObject studette;

	public GameObject MainMenu;

	public GameObject Settings;

	public AudioSource aud;

	public AudioSource mus;

	public AudioClip djStop;

	private bool usingJoystick => false;

	public void OnEnable()
	{
		for (int i = 0; i < students.Length; i++)
		{
			students[i].SetActive(false);
		}
		studette.SetActive(false);
		if (Random.Range(0, 250) < 2)
		{
			studette.SetActive(true);
		}
		else
		{
			students[Random.Range(0, students.Length)].SetActive(true);
		}
		Settings.SetActive(false);
		MainMenu.SetActive(true);
		aud.PlayOneShot(djStop);
	}

	private void Update()
	{
		if (!usingJoystick && gc.mouseLocked)
		{
			gc.UnlockMouse();
		}
	}
}

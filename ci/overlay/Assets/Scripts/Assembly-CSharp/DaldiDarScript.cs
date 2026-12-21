using UnityEngine;

public class DaldiDarScript : MonoBehaviour
{
	public HarHarDarScript har;
	public DarCamera[] DaldiCams;
	public int StartingCam = 4;
	public int CurCam;
	public float moveTimer;
	public AudioClip slap;

	private void Start()
	{
		CurCam = StartingCam;
		UpdatePos();
		moveTimer = Random.Range(25f, 35f);
	}

	private void Update()
	{
		if (moveTimer > 0f)
		{
			moveTimer -= Time.deltaTime;
			return;
		}
		if (DaldiCams == null || CurCam < 0 || CurCam >= DaldiCams.Length || DaldiCams[CurCam] == null)
		{
			return;
		}
		DarCamera cam = DaldiCams[CurCam];
		if (cam.TransitionableCams == null || cam.TransitionableCams.Length == 0)
		{
			return;
		}
		int id = cam.TransitionableCams[Random.Range(0, cam.TransitionableCams.Length)];
		bool special = false;
		if (id == 420)
		{
			special = true;
			if (har != null && har.LeftDoor != null && !har.LeftDoor.open)
			{
				har.GameOver();
			}
		}
		else if (id == 421)
		{
			special = true;
			if (har != null && har.MiddleDoor != null && !har.MiddleDoor.open)
			{
				har.GameOver();
			}
		}
		else if (id == 422)
		{
			special = true;
			if (har != null && har.RightDoor != null && !har.RightDoor.open)
			{
				har.GameOver();
			}
		}
		CurCam = special ? StartingCam : id;
		UpdatePos();
		moveTimer = Random.Range(25f, 35f);
		if (har != null && har.aud != null)
		{
			har.aud.PlayOneShot(slap);
		}
	}

	public void UpdatePos()
	{
		if (DaldiCams != null)
		{
			for (int i = 0; i < DaldiCams.Length; i++)
			{
				if (DaldiCams[i] != null && DaldiCams[i].pose != null)
				{
					DaldiCams[i].pose.SetActive(false);
				}
			}
		}
		if (CurCam < 420 && DaldiCams != null && CurCam >= 0 && CurCam < DaldiCams.Length && DaldiCams[CurCam] != null && DaldiCams[CurCam].pose != null)
		{
			DaldiCams[CurCam].pose.SetActive(true);
		}
	}
}

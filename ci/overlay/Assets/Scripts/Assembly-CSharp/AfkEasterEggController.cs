using GameJolt.API;
using UnityEngine;

public class AfkEasterEggController : MonoBehaviour
{
	public float timer = 1200f;

	public GameObject disconnectJumpscare;

	private GameControllerScript gc;

	private bool Disconnected;

	private void Start()
	{
		gc = FindObjectOfType<GameControllerScript>();
	}

	private void Update()
	{
		if (Disconnected)
		{
			return;
		}
		if (DaldisHouseUD.ExtraFuctions.CheckInput())
		{
			timer = 1200f;
			return;
		}
		if (timer > 0f)
		{
			timer -= Time.deltaTime;
			return;
		}
		if (gc != null)
		{
			gc.learningActive = true;
			gc.UnlockMouse();
			if (disconnectJumpscare != null)
			{
				disconnectJumpscare.SetActive(true);
			}
			Disconnected = true;
			Trophies.TryUnlock(261938);
		}
	}
}

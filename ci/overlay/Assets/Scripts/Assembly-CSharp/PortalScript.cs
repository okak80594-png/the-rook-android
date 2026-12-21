using UnityEngine;

public class PortalScript : MonoBehaviour
{
	public GameControllerScript gc;

	public SpriteRenderer sprite;

	public bool beatGameArlead;

	private float maxLaps;

	private void Start()
	{
		LoadData(SaveLoadSystem.Get().Data);
	}

	private void LoadData(PlayerData data)
	{
		if (data != null && gc != null && data.modeData != null && gc.modeID < data.modeData.Length && data.modeData[gc.modeID] != null)
		{
			beatGameArlead = data.modeData[gc.modeID].beaten;
		}
		maxLaps = 3f;
	}

	private void OnTriggerEnter(Collider other)
	{
		if (other != null && other.transform != null && other.transform.name == "Player" && gc != null && gc.exitsReached >= 3 && gc.mode != "Prime" && gc.lap < maxLaps && beatGameArlead)
		{
			gc.nextLap();
			if (sprite != null)
			{
				sprite.enabled = false;
			}
		}
	}

	public void FixedUpdate()
	{
		bool visible = gc != null && gc.exitsReached >= 3 && gc.mode != "Prime" && gc.lap < maxLaps && beatGameArlead;
		if (sprite != null)
		{
			sprite.enabled = visible;
		}
	}
}

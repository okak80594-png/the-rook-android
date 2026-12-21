using UnityEngine;

public class DebugFirstPrizeScript : MonoBehaviour
{
	public Transform player;

	public Transform first;

	private void Start()
	{
	}

	private void Update()
	{
		if (first != null)
		{
			Vector3 pos = first.position;
			pos.y += 0f;
			float fwdX = first.forward.x;
			float fwdZ = first.forward.z;
			Vector3 target = new Vector3(pos.x + fwdX * 3f, pos.y, pos.z + fwdZ * 3f);
			if (player != null)
			{
				player.position = target;
			}
		}
	}
}

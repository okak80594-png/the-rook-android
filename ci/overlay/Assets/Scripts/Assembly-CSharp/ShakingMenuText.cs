using UnityEngine;

public class ShakingMenuText : MonoBehaviour
{
	private Vector3 originalPositon;

	private bool canDo;

	public float ShakeAmount = 6f;

	private void Start()
	{
		originalPositon = base.transform.localPosition;
		canDo = true;
	}

	private void Update()
	{
		if (canDo)
		{
			base.transform.localPosition = originalPositon + new Vector3(Random.Range(0f - ShakeAmount, ShakeAmount), Random.Range(0f - ShakeAmount, ShakeAmount), 0f);
		}
	}
}

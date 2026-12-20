using UnityEngine;

public class MobileController : MonoBehaviour
{
	public GameObject simpleControls;

	public GameObject proControls;

	private bool active;

	private void Start()
	{
		base.gameObject.SetActive(false);
	}

	private void Update()
	{
		if (!InputTypeManager.usingTouch)
		{
			if (active)
			{
				if (proControls != null)
				{
					proControls.SetActive(false);
				}
				if (simpleControls != null)
				{
					simpleControls.SetActive(false);
				}
				active = false;
			}
		}
		else if (!active)
		{
			if (simpleControls != null)
			{
				simpleControls.SetActive(true);
			}
			active = true;
		}
	}

	private void ActivateMobileControls()
	{
		if (simpleControls != null)
		{
			simpleControls.SetActive(true);
		}
		active = true;
	}

	private void DeactivateMobileControls()
	{
		if (proControls != null)
		{
			proControls.SetActive(false);
		}
		if (simpleControls != null)
		{
			simpleControls.SetActive(false);
		}
		active = false;
	}
}

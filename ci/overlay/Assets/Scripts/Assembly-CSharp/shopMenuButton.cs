using TMPro;
using UnityEngine;

public class shopMenuButton : MonoBehaviour
{
	public AudioSource aud;

	public AudioClip buySound;

	public int cost;

	public int id;

	public GameControllerScript gc;

	public TMP_Text monText;

	private void OnEnable()
	{
		if (gc != null && gc.mm != null && monText != null)
		{
			monText.text = gc.mm.money.ToString();
		}
	}

	public void buy()
	{
		if (gc != null && gc.mm != null && gc.mm.money >= (float)cost)
		{
			if (aud != null)
			{
				aud.PlayOneShot(buySound);
			}
			gc.CollectItem(id);
			if (gc != null && gc.mm != null)
			{
				gc.mm.money -= (float)cost;
				if (monText != null)
				{
					monText.text = "x" + gc.mm.money.ToString();
				}
				gc.mm.updateCounter();
			}
		}
	}
}

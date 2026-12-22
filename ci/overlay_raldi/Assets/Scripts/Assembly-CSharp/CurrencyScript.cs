using TMPro;
using UnityEngine;

public class CurrencyScript : MonoBehaviour
{
	public GameControllerScript gc;

	public TextMeshProUGUI textMesh;

	public Transform playerTransform;

	private AudioSource audioDevice;

	public double quarters;

	private void Start()
	{
		audioDevice = GetComponent<AudioSource>();
		UpdateCurrency();
	}

	private void Update()
	{
	}

	public void AddCurrency(double amount = 1.0)
	{
		quarters += amount;
		UpdateCurrency();
	}

	public void RemoveCurrency(double amount = 1.0)
	{
		quarters -= amount;
		if (quarters < 0.0)
		{
			quarters = 0.0;
		}
		UpdateCurrency();
	}

	private void UpdateCurrency()
	{
		if (textMesh != null)
		{
			textMesh.SetText(quarters.ToString());
		}
	}
}

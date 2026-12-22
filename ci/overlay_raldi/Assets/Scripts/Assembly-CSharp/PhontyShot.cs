using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class PhontyShot : MonoBehaviour
{
	public GameObject phonty;

	public float forceAmount;

	public float delayBeforeLoading;

	public GameControllerScript gc;

	private Rigidbody rb;

	private void Start()
	{
		rb = GetComponent<Rigidbody>();
		TeleportInFrontOfPhonty();
		ApplyForce();
		SetUpMainCamera();
		StartCoroutine(LoadSceneAfterDelay(delayBeforeLoading));
	}

	private void TeleportInFrontOfPhonty()
	{
		if (phonty == null) return;
		base.transform.position = phonty.transform.position + phonty.transform.forward * 5f + Vector3.up;
		base.transform.LookAt(phonty.transform.position);
	}

	private void ApplyForce()
	{
		if (rb == null) rb = GetComponent<Rigidbody>();
		if (rb == null) return;
		Vector3 vector = (phonty != null) ? (base.transform.position - phonty.transform.position).normalized : base.transform.forward;
		rb.AddForce(vector * forceAmount, ForceMode.Impulse);
	}

	private void SetUpMainCamera()
	{
		Camera main = Camera.main;
		if (main != null && phonty != null)
		{
			main.transform.position = phonty.transform.position + Vector3.up * 2f - phonty.transform.forward * 4f;
			main.transform.LookAt(phonty.transform.position + Vector3.up * 2f);
		}
	}

	private IEnumerator LoadSceneAfterDelay(float delay)
	{
		yield return new WaitForSeconds(delay);
		SceneManager.LoadScene("GameOver");
	}
}

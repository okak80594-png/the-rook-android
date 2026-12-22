using UnityEngine;

public class ClickIndicator : MonoBehaviour
{
	public enum ClickBehavior
	{
		Normal = 0,
		DetentionCard = 1,
		Hammer = 2,
		Quarter = 3,
		SafetyScissors = 4,
		Tape = 5,
		USB = 6,
		Lock = 7,
		Key = 8,
		CoinSlot = 9
	}

	public GameObject indicator;

	public Transform playerTransform;

	public GameControllerScript gc;

	public ClickBehavior currentBehavior;

	private string[] _10tags;

	private string[] _15tags;

	private string[] _10names;

	private string[] _15names;

	private float distance;

	private void Start()
	{
		if (gc == null) gc = FindObjectOfType<GameControllerScript>();
		if (playerTransform == null && gc != null) playerTransform = gc.playerTransform;
		_10tags = new string[0];
		_15tags = new string[0];
		_10names = new string[0];
		_15names = new string[0];
		if (indicator != null) indicator.SetActive(false);
	}

	private void LateUpdate()
	{
		if (indicator == null) return;
		Camera main = Camera.main;
		if (main == null)
		{
			indicator.SetActive(false);
			return;
		}
		Ray ray = main.ScreenPointToRay(new Vector3(Screen.width / 2, Screen.height / 2, 0f));
		RaycastHit hit;
		if (!Physics.Raycast(ray, out hit))
		{
			indicator.SetActive(false);
			return;
		}
		distance = hit.distance;
		bool flag = false;
		switch (currentBehavior)
		{
			case ClickBehavior.DetentionCard: flag = CheckDetentionCardBehavior(hit); break;
			case ClickBehavior.Hammer: flag = CheckHammerBehavior(hit); break;
			case ClickBehavior.Quarter: flag = CheckQuarterBehavior(hit); break;
			case ClickBehavior.SafetyScissors: flag = CheckSafetyScissorsBehavior(hit); break;
			case ClickBehavior.Tape: flag = CheckTapeBehavior(hit); break;
			case ClickBehavior.USB: flag = CheckUSBBehavior(hit); break;
			case ClickBehavior.Lock: flag = CheckLockBehavior(hit); break;
			case ClickBehavior.Key: flag = CheckKeyBehavior(hit); break;
			case ClickBehavior.CoinSlot: flag = CheckCoinSlotBehavior(hit); break;
			default: flag = CheckNormalBehavior(hit, distance); break;
		}
		indicator.SetActive(flag);
		if (flag)
		{
			indicator.transform.position = hit.point;
			indicator.transform.rotation = Quaternion.LookRotation(hit.normal, Vector3.up);
		}
	}

	private bool CheckNormalBehavior(RaycastHit raycastHit, float distance)
	{
		if (playerTransform != null && Vector3.Distance(playerTransform.position, raycastHit.point) > 10f) return false;
		if (currentBehavior == ClickBehavior.Normal && raycastHit.collider != null)
		{
			string tag = raycastHit.collider.tag;
			return tag == "Door" || tag == "SwingingDoor" || raycastHit.collider.name == "TapePlayer";
		}
		return false;
	}

	private bool CheckDetentionCardBehavior(RaycastHit raycastHit) { return raycastHit.collider != null && raycastHit.collider.name.Contains("Detention"); }
	private bool CheckHammerBehavior(RaycastHit raycastHit) { return raycastHit.collider != null && raycastHit.collider.name.Contains("Hammer"); }
	private bool CheckSafetyScissorsBehavior(RaycastHit raycastHit) { return raycastHit.collider != null && raycastHit.collider.name.Contains("Scissors"); }
	private bool CheckUSBBehavior(RaycastHit raycastHit) { return raycastHit.collider != null && raycastHit.collider.name.Contains("USB"); }
	private bool CheckTapeBehavior(RaycastHit raycastHit) { return raycastHit.collider != null && raycastHit.collider.name == "TapePlayer"; }
	private bool CheckQuarterBehavior(RaycastHit raycastHit) { return raycastHit.collider != null && raycastHit.collider.name.Contains("Quarter"); }
	private bool CheckLockBehavior(RaycastHit raycastHit) { return raycastHit.collider != null && raycastHit.collider.name.Contains("Lock"); }
	private bool CheckKeyBehavior(RaycastHit raycastHit) { return raycastHit.collider != null && raycastHit.collider.name.Contains("Key"); }
	private bool CheckCoinSlotBehavior(RaycastHit raycastHit) { return raycastHit.collider != null && raycastHit.collider.name.Contains("Vending"); }
}

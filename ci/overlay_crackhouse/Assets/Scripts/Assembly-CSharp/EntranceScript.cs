using System.Collections;
using UnityEngine;

// Canonical absolute entrance/portal states (fixes Hard exits & lap portals):
//  - raised entrance   = local y baseLocalY       (baseLocalY is 0)
//  - lowered entrance  = local y baseLocalY - 10
//  - risen portal      = local y portalBaseLocalY (visible)
//  - hidden portal     = local y portalBaseLocalY - 12
// All operations are idempotent, so repeated Lower()/Raise() calls cannot
// push entrances/portals underground or into the sky.
public class EntranceScript : MonoBehaviour
{
	public Material map;
	public MeshRenderer wall;
	public GameObject portal;
	public GameObject portalboxcollider;
	public GameObject portalabel;

	private bool allexits;
	private bool captured;
	private float baseLocalY;
	private float portalBaseLocalY;

	private void Awake()
	{
		Capture();
	}

	private void Capture()
	{
		if (captured) return;
		captured = true;
		baseLocalY = base.transform.localPosition.y;
		if (portal != null)
		{
			portalBaseLocalY = portal.transform.localPosition.y;
		}
	}

	private void SetLocalY(float y)
	{
		Vector3 p = base.transform.localPosition;
		if (!Mathf.Approximately(p.y, y))
		{
			p.y = y;
			base.transform.localPosition = p;
		}
	}

	private void SetPortalLocalY(float y)
	{
		if (portal == null) return;
		Vector3 p = portal.transform.localPosition;
		if (!Mathf.Approximately(p.y, y))
		{
			p.y = y;
			portal.transform.localPosition = p;
		}
	}

	public IEnumerator Start()
	{
		Capture();
		LowerPortal();
		yield return new WaitForSeconds(1f);
		if (portal != null)
		{
			GameControllerScript gc = GameControllerScript.current;
			if (gc != null)
			{
				portal.SetActive(gc.mode == "hard");
			}
		}
	}

	public void Update()
	{
		GameControllerScript gc = GameControllerScript.current;
		if (gc == null || gc.mode != "hard") return;
		if (allexits || !gc.finaleMode || gc.exitsReached < 3) return;
		// Only the still-raised entrance gets its portal; lowered entrances
		// keep the portal hidden underground. Do not latch allexits when there
		// are no more laps yet, so adding a custom lap later can still open it.
		if (gc.HasMoreLaps() && IsRaised())
		{
			RaisePortal();
			allexits = true;
		}
	}

	public bool IsRaised()
	{
		Capture();
		return base.transform.localPosition.y > baseLocalY - 5f;
	}

	public void ResetForLap()
	{
		Capture();
		allexits = false;
		SetLocalY(baseLocalY - 10f);
		LowerPortal();
		GameControllerScript gc = GameControllerScript.current;
		if (portal != null)
		{
			portal.SetActive(gc != null && gc.mode == "hard");
		}
		if (portalboxcollider != null)
		{
			Lap2PortalColliderScript lp = portalboxcollider.GetComponent<Lap2PortalColliderScript>();
			if (lp != null) lp.ResetTrigger();
		}
		NearExitTriggerScript[] exits = GetComponentsInChildren<NearExitTriggerScript>(true);
		for (int i = 0; i < exits.Length; i++)
		{
			if (exits[i] != null) exits[i].ResetTrigger();
		}
	}

	public void Lower()
	{
		Capture();
		SetLocalY(baseLocalY - 10f);
		GameControllerScript gc = GameControllerScript.current;
		if (gc != null && gc.finaleMode && wall != null && map != null)
		{
			wall.material = map;
		}
	}

	public void Raise()
	{
		Capture();
		SetLocalY(baseLocalY);
	}

	public void LowerPortal()
	{
		Capture();
		SetPortalLocalY(portalBaseLocalY - 12f);
	}

	public void RaisePortal()
	{
		Capture();
		SetPortalLocalY(portalBaseLocalY);
	}
}

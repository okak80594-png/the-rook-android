using System;
using UnityEngine;

public class ReticleManager : MonoBehaviour
{
	public GameObject MouseCursor;

	public GameObject HammerCursor;

	public GameObject GunCursor;

	public Transform playerTransform;

	private void Start()
	{
		GameControllerScript gc = UnityEngine.Object.FindObjectOfType<GameControllerScript>();
		if (gc != null)
		{
			GameControllerScript.current = gc;
		}
	}

	private void Update()
	{
		GameControllerScript gc = GameControllerScript.current;
		if (gc == null)
		{
			gc = CrackHouseFastFind.CachedGameController();
		}
		if (gc == null)
		{
			return;
		}
		if (playerTransform == null)
		{
			PlayerScript p = CrackHouseFastFind.Player();
			if (p != null)
			{
				playerTransform = p.transform;
			}
		}
		if (playerTransform == null)
		{
			return;
		}

		Vector3 playerPos = playerTransform.position;
		bool hasHit = CrackHouseFastFind.CenterRaycast(out RaycastHit hit);
		bool flag = false;
		bool flag2 = false;
		bool flag3 = false;
		string objName = null;
		string objTag = null;
		float dist = float.MaxValue;
		if (hasHit)
		{
			Collider col = hit.collider;
			if (col != null)
			{
				objTag = col.tag;
				objName = col.gameObject.name;
				dist = Vector3.Distance(playerPos, hit.transform.position);
				if (objTag == "Door" && dist <= 15f)
				{
					flag = true;
				}
				else if (objTag == "Item" && dist <= 10f)
				{
					flag = true;
				}
				else if (objTag == "Notebook" && dist <= 10f)
				{
					flag = true;
				}
				else if (objTag == "Toilet" && dist <= 15f)
				{
					flag = true;
				}
				else if (objTag == "Sink" && dist <= 15f)
				{
					flag = true;
				}
				else if (string.Equals(objName, "ishaan", StringComparison.OrdinalIgnoreCase) && dist <= 15f)
				{
					flag = true;
				}
				else if (objTag == "PMarker" && dist <= 10f)
				{
					flag = true;
				}
				else if (objTag == "Niko12" && dist <= 10f)
				{
					flag = true;
				}
				else if (objTag == "waltuh" && dist <= 10f)
				{
					flag = true;
				}
			}
		}

		int selected = -1;
		if (gc.item != null && gc.itemSelected >= 0 && gc.itemSelected < gc.item.Length)
		{
			selected = gc.item[gc.itemSelected];
		}

		if (hasHit && objTag != null && selected == 16)
		{
			if (objTag == "HammerableWindow" && dist <= 10f)
			{
				flag2 = true;
			}
			else if (objTag == "BladderHammerable" && dist <= 10f)
			{
				flag2 = true;
			}
			else if (objTag == "Door" && dist <= 15f && objName.IndexOf("jail", StringComparison.OrdinalIgnoreCase) >= 0)
			{
				flag2 = true;
			}
			else if (objTag == "NPC" && dist <= 15f && objName.IndexOf("1st prize", StringComparison.OrdinalIgnoreCase) >= 0)
			{
				flag2 = true;
			}
		}
		if (selected == 9)
		{
			if (hasHit && objTag == "NPC" && dist <= 50f && objName.IndexOf("mrbeast", StringComparison.OrdinalIgnoreCase) >= 0 && gc.mrBeast != null && gc.mrBeast.beasting)
			{
				flag3 = true;
			}
			else if (gc.player != null && (gc.player.jumpRope || gc.player.dt_jumpRope))
			{
				flag3 = true;
			}
		}

		if (MouseCursor != null && MouseCursor.activeSelf != flag)
		{
			MouseCursor.SetActive(flag);
		}
		if (HammerCursor != null && HammerCursor.activeSelf != flag2)
		{
			HammerCursor.SetActive(flag2);
		}
		if (GunCursor != null && GunCursor.activeSelf != flag3)
		{
			GunCursor.SetActive(flag3);
		}
	}
}

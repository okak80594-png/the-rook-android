using System;
using UnityEngine;
using UnityEngine.UI;

[Serializable]
public class badge
{
	[SerializeField]
	public GameObject badgeObject;

	[SerializeField]
	public int modeID = -1;

	[SerializeField]
	public Image takeIcon;

	[SerializeField]
	public Image rankIcon;
}

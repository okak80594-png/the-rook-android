using System;
using UnityEngine;

[Serializable]
public class ItemType
{
	[SerializeField]
	public int ID;

	[SerializeField]
	public string name;

	[SerializeField]
	public Texture texture;

	[SerializeField]
	public Sprite sprite;

	[SerializeField]
	public float value;

	[SerializeField]
	public float Uses = 1f;

	[SerializeField]
	public bool ShowUses;
}

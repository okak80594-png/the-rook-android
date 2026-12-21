using System;
using UnityEngine;

[Serializable]
public class ProjectileType
{
	[SerializeField]
	public Sprite sprite;

	[SerializeField]
	public int ID;

	[SerializeField]
	public AudioClip throwSound;

	[SerializeField]
	public AudioClip pickupSound;

	[SerializeField]
	public string name;

	[SerializeField]
	public string desc;
}

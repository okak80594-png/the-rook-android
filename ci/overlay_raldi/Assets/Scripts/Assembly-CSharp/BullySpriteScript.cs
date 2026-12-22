using UnityEngine;

public class BullySpriteScript : MonoBehaviour
{
	public SpriteRenderer bully;

	public MeshRenderer bullyPoster;

	public Sprite oldBully;

	public Material oldBullyPoster;

	public Sprite newBully;

	public Material newBullyPoster;

	private int lastBullySpritePref;

	private void Start()
	{
		lastBullySpritePref = PlayerPrefs.GetInt("BullySprite", 0);
		UpdateBullySprite(lastBullySpritePref);
	}

	private void Update()
	{
		int @int = PlayerPrefs.GetInt("BullySprite", 0);
		if (@int != lastBullySpritePref)
		{
			lastBullySpritePref = @int;
			UpdateBullySprite(@int);
		}
	}

	private void UpdateBullySprite(int bullySpritePref)
	{
		if (bullySpritePref == 1)
		{
			if (bully != null && newBully != null) bully.sprite = newBully;
			if (bullyPoster != null && newBullyPoster != null) bullyPoster.material = newBullyPoster;
		}
		else
		{
			if (bully != null && oldBully != null) bully.sprite = oldBully;
			if (bullyPoster != null && oldBullyPoster != null) bullyPoster.material = oldBullyPoster;
		}
	}
}

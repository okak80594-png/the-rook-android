using UnityEngine;

public class DaveSpriteScript : MonoBehaviour
{
	public float debug;

	public int angle;

	public float angleF;

	private SpriteRenderer sprite;

	public Transform cam;

	public Transform body;

	public Sprite[] sprites;

	public Sprite daveReachSprite;

	public DaveScript dave;

	private void Start()
	{
		sprite = GetComponent<SpriteRenderer>();
	}

	private void LateUpdate()
	{
		if (cam == null || body == null) return;
		Vector3 vector = cam.position - body.position;
		vector.y = 0f;
		if (vector.sqrMagnitude > 0.0001f)
		{
			angleF = Mathf.Atan2(vector.x, vector.z) * 57.29578f;
			angle = Mathf.RoundToInt(angleF);
		}
		if (sprite == null) return;
		if (dave != null && dave.playerSeen && daveReachSprite != null)
		{
			sprite.sprite = daveReachSprite;
		}
		else if (sprites != null && sprites.Length > 0)
		{
			int num = Mathf.Abs(angle) / 45;
			num %= sprites.Length;
			sprite.sprite = sprites[num];
		}
	}
}

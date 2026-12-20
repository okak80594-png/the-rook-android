using UnityEngine;

public class SkyEffects : MonoBehaviour
{
	public float SkyboxSpinSpeed;

	public bool flashSkyEffect;

	public bool rainbow;

	private void Update()
	{
		Material skybox = RenderSettings.skybox;
		float rotation = Mathf.Repeat(Time.time * SkyboxSpinSpeed, 360f);
		if (rotation < 0f)
		{
			rotation = 0f;
		}
		else if (rotation > 360f)
		{
			rotation = 360f;
		}
		if (skybox != null)
		{
			skybox.SetFloat("_Rotation", rotation);
		}
	}
}

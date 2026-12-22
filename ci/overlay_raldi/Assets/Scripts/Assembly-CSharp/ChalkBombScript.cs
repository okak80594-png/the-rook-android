using UnityEngine;

public class ChalkBombScript : MonoBehaviour
{
	private BoxCollider box;

	private ParticleSystem ps;

	private void Start()
	{
		ps = GetComponent<ParticleSystem>();
		if (ps != null)
		{
			float num = Random.Range(50f, 60f);
			ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
			ParticleSystem.MainModule main = ps.main;
			main.duration = num;
			ps.Play();
		}
		box = GetComponent<BoxCollider>();
	}
}

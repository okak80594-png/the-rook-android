using System.Collections.Generic;
using UnityEngine;

public class HudGaugeManager : MonoBehaviour
{
	[SerializeField]
	private List<HudGauge> gauges;

	private List<HudGauge> sortedGauges;

	[SerializeField]
	private HudGauge gaugePrefab;

	[SerializeField]
	private float horizontalSlideSpeed;

	[SerializeField]
	private float verticalSlideSpeed;

	private float verticalGap;

	public bool test;

	public Sprite placeholderSprite;

	private void Update()
	{
		if (gauges == null) return;
		int num = 0;
		for (int i = 0; i < gauges.Count; i++)
		{
			if (gauges[i] != null && gauges[i].Active)
			{
				num++;
			}
		}
	}

	public HudGauge ActivateNewGauge(Sprite icon, float totalTime, Sprite subIcon = null)
	{
		if (gauges == null) gauges = new List<HudGauge>();
		HudGauge hudGauge = null;
		if (gaugePrefab != null)
		{
			hudGauge = Instantiate(gaugePrefab, base.transform);
		}
		else
		{
			GameObject gameObject = new GameObject("HudGauge");
			gameObject.transform.SetParent(base.transform, false);
			hudGauge = gameObject.AddComponent<HudGauge>();
		}
		hudGauge.Activate(icon, totalTime, subIcon);
		gauges.Add(hudGauge);
		return hudGauge;
	}

	private void DestroyGauge(HudGauge gauge)
	{
		if (gauge == null) return;
		if (gauges != null) gauges.Remove(gauge);
		Destroy(gauge.gameObject);
	}

	public void Clear()
	{
		if (gauges == null) return;
		for (int i = gauges.Count - 1; i >= 0; i--)
		{
			DestroyGauge(gauges[i]);
		}
		gauges.Clear();
	}
}

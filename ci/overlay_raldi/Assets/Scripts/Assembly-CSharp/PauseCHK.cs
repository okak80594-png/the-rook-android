using UnityEngine;

public class PauseCHK : MonoBehaviour
{
	public GameObject[] peepee;

	public GameObject[] holyShit;

	private void OnEnable()
	{
		if (peepee != null)
		{
			for (int i = 0; i < peepee.Length; i++)
			{
				if (peepee[i] != null)
				{
					peepee[i].SetActive(true);
				}
			}
		}
		if (holyShit != null)
		{
			for (int j = 0; j < holyShit.Length; j++)
			{
				if (holyShit[j] != null)
				{
					holyShit[j].SetActive(false);
				}
			}
		}
	}
}

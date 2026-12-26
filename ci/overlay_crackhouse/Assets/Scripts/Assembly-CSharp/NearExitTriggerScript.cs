using UnityEngine;

public class NearExitTriggerScript : MonoBehaviour
{
	public GameControllerScript gc;
	public EntranceScript es;
	private bool counted;

	public void ResetTrigger()
	{
		counted = false;
	}

	private void OnTriggerEnter(Collider other)
	{
		Handle(other);
	}

	private void OnTriggerStay(Collider other)
	{
		Handle(other);
	}

	private void Handle(Collider other)
	{
		if (gc == null) gc = GameControllerScript.current;
		if (gc == null || other == null) return;
		if (counted) return;
		if (!(gc.exitsReached < 3 && gc.finaleMode && other.CompareTag("Player"))) return;
		counted = true;
		if (gc.audioDevice != null) gc.audioDevice.PlayOneShot(gc.aud_Exit);
		gc.GiveScore(300);
		gc.exitsReached++;
		if (es == null) es = GetComponentInParent<EntranceScript>();
		if (es != null) es.Lower();
		gc.UpdateNotebookCount();
		if (gc.baldi != null)
		{
			gc.baldi.speed += 3f;
			if (gc.baldi.isActiveAndEnabled) gc.baldi.Hear(base.transform.position, 8f);
			if (gc.neilMode && gc.exitsReached == 3)
			{
				if (gc.neilambience != null) gc.neilambience.Stop();
				gc.baldi.gameObject.SetActive(value: false);
			}
		}
		if (!gc.neilMode && gc.mode != "hard")
		{
			if (gc.player != null && gc.player.playerVCam != null)
			{
				gc.player.playerVCam.m_Lens.FieldOfView += 40f;
			}
			gc.targetSchoolColor = new Color(gc.targetSchoolColor.r, (gc.targetSchoolColor.g * 255f - 40f) / 255f, (gc.targetSchoolColor.b * 255f - 40f) / 255f);
			if (gc.exitsReached == 2)
			{
				RenderSettings.fog = true;
				RenderSettings.fogColor = gc.endingFogColor;
				RenderSettings.ambientLight = Color.white;
				if (gc.musicBeat != null && gc.musicBeat.beatHit != null) gc.musicBeat.beatHit.RemoveAllListeners();
				if (gc.endSong != null)
				{
					gc.endSong.Stop();
					gc.endSong.volume = 0f;
				}
				if (gc.schoolMusic != null)
				{
					gc.schoolMusic.clip = gc.machineRev;
					gc.schoolMusic.loop = true;
					gc.schoolMusic.Play();
				}
				if (gc.baldi != null)
				{
					AudioSource bass = gc.baldi.GetComponent<AudioSource>();
					if (bass != null) bass.pitch = 0.5f;
				}
			}
			if (gc.exitsReached == 3 && gc.schoolMusic != null)
			{
				gc.schoolMusic.clip = gc.machineLoop;
				gc.schoolMusic.loop = true;
				gc.schoolMusic.Play();
			}
		}
	}
}

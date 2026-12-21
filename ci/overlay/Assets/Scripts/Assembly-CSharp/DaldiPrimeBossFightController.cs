using System.Collections;
using FluidMidi;
using TMPro;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

public class DaldiPrimeBossFightController : MonoBehaviour
{
	public GameControllerScript gc;
	private float nextSkySpin;
	public int BossHealth;
	private float LerpedHp;
	public Slider HealthBar;
	public int daldiHits;
	public daldiPrimeScript dal;
	public NavMeshAgent DaldiAgent;
	private bool isSchool;
	public bool inFight;
	public bool ActuallyInBossBcAllTheseBoolsAreFuckingUseless;
	private CameraScript cs;
	public corruptDaldiTimerScript corruptTimer;
	public CanvasGroup ItemInfoGroup;
	public TMP_Text ItemInfoName;
	public TMP_Text ItemInfoDesc;
	public GameObject primeParticles;
	public GameObject teleportParticles;
	public GameObject primeVCam;
	public GameObject explosionEffect;
	public GameObject daldiSprite;
	public GameObject BossUI;
	public GameObject DeathUI;
	public GameObject furneralArea;
	public SongPlayer bossMusic;
	public SongPlayer bossMusicDrums;
	public SongPlayer bossIntroMusic;
	public SongPlayer bossHitMusic;
	public AudioMixer MusicMixer;
	public AudioClip prime_preboss;
	public AudioClip prime_transition;
	public AudioClip prime_scream;
	public AudioClip prime_fakePhase2;
	public AudioClip mus_fakePhase2;
	public AudioClip[] comboSounds;
	public AudioClip comboS9;
	public AudioClip comboS10;
	private AudioSource source;
	public AudioSource ComboSource;
	public GameObject Throwable;
	public int amoutOfProj;
	public Transform wanderTarget;
	public AILocationSelectorScript wanderer;
	private float ProjectileCheckTimer;
	public GameObject theUI;
	public GameObject dogBubble;
	public Sentence dogDialogue;
	public Sentence dogDialogueAfter;
	public RectTransform dogTrans;
	public AudioSource dogMusic;
	public TMP_Text dogTxt;
	public AudioClip mus_mode;
	public GameObject[] titleCard;
	public VideoPlayer maskVerseMeme;
	public float comboTime;
	public int combo;
	public Slider comboTimer;
	public TMP_Text comboTxt;
	private float nextVal;
	public Animator comboAnim;
	public Vector3 PlayerPreFightPos;
	public int PreFightExit;
	private int dogLineIndex;
	private float dogLineTimer;
	private bool playingCutscene;

	private void Start()
	{
		if (gc == null) gc = FindObjectOfType<GameControllerScript>();
		if (cs == null) cs = FindObjectOfType<CameraScript>();
		source = GetComponent<AudioSource>();
		if (source == null) source = gameObject.AddComponent<AudioSource>();
		if (gc != null)
		{
			gc.bc = this;
			if (gc.player != null) PlayerPreFightPos = gc.player.transform.position;
		}
		BossHealth = 30;
		LerpedHp = 30f;
		daldiHits = 0;
		combo = 0;
		comboTime = 0f;
		nextSkySpin = 0f;
		amoutOfProj = 0;
		inFight = false;
		ActuallyInBossBcAllTheseBoolsAreFuckingUseless = false;
		if (ItemInfoGroup != null) ItemInfoGroup.alpha = 0f;
		if (BossUI != null) BossUI.SetActive(false);
		if (DeathUI != null) DeathUI.SetActive(false);
		if (furneralArea != null) furneralArea.SetActive(false);
		if (primeParticles != null) primeParticles.SetActive(false);
		if (teleportParticles != null) teleportParticles.SetActive(false);
		if (primeVCam != null) primeVCam.SetActive(false);
		if (daldiSprite != null) daldiSprite.SetActive(false);
		if (dogBubble != null) dogBubble.SetActive(false);
		if (titleCard != null)
		{
			for (int i = 0; i < titleCard.Length; i++)
			{
				if (titleCard[i] != null) titleCard[i].SetActive(false);
			}
		}
		if (HealthBar != null)
		{
			HealthBar.maxValue = 30f;
			HealthBar.value = 30f;
		}
		if (comboTimer != null)
		{
			comboTimer.maxValue = 16f;
			comboTimer.value = 0f;
		}
	}

	private void Update()
	{
		if (comboTime > 0f)
		{
			comboTime -= Time.deltaTime;
			if (comboTime <= 0f)
			{
				comboTime = 0f;
				combo = 0;
				if (comboTxt != null) comboTxt.text = "";
				if (comboAnim != null) comboAnim.SetTrigger("inactive");
			}
		}
		if (comboTimer != null) comboTimer.value = comboTime;
		if (HealthBar != null)
		{
			LerpedHp = Mathf.Lerp(LerpedHp, Mathf.Clamp(BossHealth, 0, 30), Time.deltaTime * 8f);
			HealthBar.value = LerpedHp;
		}
		if (RenderSettings.skybox != null)
		{
			RenderSettings.skybox.SetFloat("_Rotation", nextSkySpin);
		}
		if (dogBubble != null && dogBubble.activeSelf && dogTxt != null && dogDialogue != null && dogDialogue.lines != null && dogDialogue.lines.Length > 0)
		{
			dogLineTimer -= Time.deltaTime;
			if (dogLineTimer <= 0f)
			{
				dogLineIndex = Mathf.Clamp(dogLineIndex, 0, dogDialogue.lines.Length - 1);
				Line line = dogDialogue.lines[dogLineIndex];
				if (line != null)
				{
					dogTxt.text = line.Text;
					if (dogMusic != null)
					{
						AudioClip clip = line.UseVoiceClip ? line.VoiceClip : line.WriteSound;
						if (clip != null) dogMusic.PlayOneShot(clip);
					}
				}
				dogLineIndex++;
				if (dogLineIndex >= dogDialogue.lines.Length)
				{
					if (dogDialogueAfter != null && dogDialogueAfter.lines != null && dogDialogueAfter.lines.Length > 0)
					{
						dogDialogue = dogDialogueAfter;
						dogDialogueAfter = null;
						dogLineIndex = 0;
					}
					else
					{
						dogLineIndex = 0;
					}
				}
				dogLineTimer = 3f;
			}
		}
		if (ProjectileCheckTimer > 0f)
		{
			ProjectileCheckTimer -= Time.deltaTime;
		}
	}

	private void FixedUpdate()
	{
		if (!inFight) return;
		ProjectileCheckTimer -= Time.fixedDeltaTime;
		if (ProjectileCheckTimer <= 0f)
		{
			ProjectileCheckTimer = 2f;
			if (wanderer != null)
			{
				wanderer.GetNewTarget();
				if (wanderTarget != null && wanderer.newLocation != null && wanderer.newLocation.Length > 0)
				{
					Transform t = wanderer.newLocation[Random.Range(0, wanderer.newLocation.Length)];
					if (t != null) wanderTarget.position = t.position;
				}
			}
		}
		if (DaldiAgent != null && wanderTarget != null && !DaldiAgent.isStopped)
		{
			DaldiAgent.SetDestination(wanderTarget.position);
		}
	}

	public void SpawnProjectile(Vector3 projPosition, Quaternion projRotation, int forceType = -9)
	{
		if (Throwable == null) return;
		GameObject go = Instantiate(Throwable, projPosition, projRotation);
		if (go == null) return;
		ProjectileScript ps = go.GetComponent<ProjectileScript>();
		if (ps != null)
		{
			if (forceType != -9) ps.forceType = forceType;
			ps.Thrown = true;
		}
		amoutOfProj++;
	}

	public void DeleteAllProjectiles()
	{
		ProjectileScript[] all = FindObjectsOfType<ProjectileScript>();
		for (int i = 0; i < all.Length; i++)
		{
			if (all[i] != null && (all[i].Thrown || all[i].CompareTag("throw")))
			{
				Destroy(all[i].gameObject);
			}
		}
		amoutOfProj = 0;
	}

	public void AddCombo()
	{
		combo++;
		comboTime = 16f;
		if (comboTxt != null) comboTxt.text = combo.ToString();
		if (comboAnim != null) comboAnim.SetTrigger("active");
		AudioSource playSource = ComboSource != null ? ComboSource : source;
		if (playSource != null)
		{
			AudioClip clip = null;
			int m = combo % 10;
			if (m == 9) clip = comboS9;
			else if (m == 0) clip = comboS10;
			else if (comboSounds != null && comboSounds.Length > 0)
			{
				int idx = Mathf.Clamp(m, 0, comboSounds.Length - 1);
				clip = comboSounds[idx];
			}
			if (clip != null) playSource.PlayOneShot(clip);
		}
	}

	public void RestartBoss()
	{
		StopAllCoroutines();
		playingCutscene = false;
		if (bossMusic != null)
		{
			bossMusic.Stop();
			bossMusic.Tempo = 1f;
		}
		if (bossMusicDrums != null)
		{
			bossMusicDrums.Stop();
			bossMusicDrums.Tempo = 1f;
		}
		if (dal != null)
		{
			dal.isHit = false;
			dal.midiSpeed = 1f;
			dal.poseDelay = 1.25f;
		}
		if (ItemInfoGroup != null) ItemInfoGroup.alpha = 0f;
		comboTime = 0f;
		combo = 0;
		nextSkySpin = 0f;
		DeleteAllProjectiles();
		if (gc != null)
		{
			gc.god = false;
			if (gc.player != null) gc.player.transform.position = PlayerPreFightPos;
			if (gc.normalSky != null) RenderSettings.skybox = gc.normalSky;
		}
		if (BossUI != null) BossUI.SetActive(false);
		if (DeathUI != null) DeathUI.SetActive(false);
		if (furneralArea != null) furneralArea.SetActive(false);
		if (titleCard != null)
		{
			for (int i = 0; i < titleCard.Length; i++)
			{
				if (titleCard[i] != null) titleCard[i].SetActive(false);
			}
		}
		ActuallyInBossBcAllTheseBoolsAreFuckingUseless = false;
		PreBossStart(PreFightExit);
	}

	public void PreBossStart(int exit)
	{
		PreFightExit = exit;
		nextSkySpin = 0f;
		BossHealth = 31;
		daldiHits = 0;
		combo = 0;
		comboTime = 0f;
		inFight = false;
		ActuallyInBossBcAllTheseBoolsAreFuckingUseless = false;
		if (gc != null)
		{
			if (gc.player != null) PlayerPreFightPos = gc.player.transform.position;
			if (gc.primeSky != null) RenderSettings.skybox = gc.primeSky;
			gc.bossStart = false;
			gc.god = false;
			if (gc.DaldiTuter != null)
			{
				for (int i = 0; i < gc.DaldiTuter.Length; i++)
				{
					if (gc.DaldiTuter[i] != null) gc.DaldiTuter[i].SetActive(false);
				}
			}
		}
		if (bossIntroMusic != null && prime_preboss != null)
		{
			bossIntroMusic.Stop();
		}
		if (source != null && prime_preboss != null) source.PlayOneShot(prime_preboss);
		if (teleportParticles != null) teleportParticles.SetActive(true);
		if (primeVCam != null) primeVCam.SetActive(true);
		if (daldiSprite != null) daldiSprite.SetActive(true);
		if (dal != null)
		{
			dal.gameObject.SetActive(true);
			dal.isHit = false;
			dal.midiSpeed = 1f;
			dal.poseDelay = 1.25f;
		}
		if (DaldiAgent != null)
		{
			DaldiAgent.enabled = true;
			DaldiAgent.Warp(transform.position);
		}
		if (BossUI != null) BossUI.SetActive(true);
		if (HealthBar != null) HealthBar.value = 30f;
		if (ItemInfoGroup != null) ItemInfoGroup.alpha = 0f;
		if (comboTxt != null) comboTxt.text = "";
	}

	public void BossStart()
	{
		inFight = true;
		ActuallyInBossBcAllTheseBoolsAreFuckingUseless = true;
		BossHealth = 30;
		LerpedHp = 30f;
		daldiHits = 0;
		combo = 0;
		comboTime = 0f;
		if (gc != null)
		{
			gc.bossStart = true;
			gc.god = false;
			gc.canPause = true;
			if (gc.primeSky != null) RenderSettings.skybox = gc.primeSky;
			if (gc.player != null) gc.player.locked = false;
		}
		if (BossUI != null) BossUI.SetActive(true);
		if (furneralArea != null) furneralArea.SetActive(false);
		if (teleportParticles != null) teleportParticles.SetActive(false);
		if (bossIntroMusic != null) bossIntroMusic.Stop();
		if (bossMusic != null)
		{
			bossMusic.Tempo = 1f;
			if (!bossMusic.IsPlaying) bossMusic.Play();
		}
		if (bossMusicDrums != null)
		{
			bossMusicDrums.Tempo = 1f;
			if (!bossMusicDrums.IsPlaying) bossMusicDrums.Play();
		}
		if (dal != null)
		{
			dal.isHit = false;
			dal.midiSpeed = 1f;
			dal.poseDelay = 1.25f;
		}
		if (DaldiAgent != null)
		{
			DaldiAgent.enabled = true;
			DaldiAgent.isStopped = false;
			DaldiAgent.speed = 8f;
		}
		if (HealthBar != null) HealthBar.value = 30f;
	}

	private IEnumerator AfterBossStart()
	{
		yield return new WaitForSeconds(1.2f);
		if (source != null && prime_fakePhase2 != null) source.PlayOneShot(prime_fakePhase2);
		yield return new WaitForSeconds(1.5f);
		if (source != null && mus_fakePhase2 != null) source.PlayOneShot(mus_fakePhase2);
		if (bossMusic != null && bossMusic.IsPlaying) bossMusic.Pause();
		if (bossMusicDrums != null && bossMusicDrums.IsPlaying) bossMusicDrums.Pause();
		yield return new WaitForSeconds(1.5f);
		if (bossMusic != null) bossMusic.Resume();
		if (bossMusicDrums != null) bossMusicDrums.Resume();
		if (primeParticles != null) primeParticles.SetActive(true);
		if (dal != null) dal.isHit = false;
	}

	private IEnumerator endingCutscene()
	{
		if (playingCutscene) yield break;
		playingCutscene = true;
		inFight = false;
		ActuallyInBossBcAllTheseBoolsAreFuckingUseless = false;
		DeleteAllProjectiles();
		if (bossMusic != null) bossMusic.Stop();
		if (bossMusicDrums != null) bossMusicDrums.Stop();
		if (dal != null)
		{
			dal.isHit = true;
			dal.midiSpeed = 0.001f;
		}
		if (source != null && prime_scream != null) source.PlayOneShot(prime_scream);
		if (DaldiAgent != null) DaldiAgent.isStopped = true;
		if (primeParticles != null) primeParticles.SetActive(true);
		if (explosionEffect != null) explosionEffect.SetActive(true);
		if (BossUI != null) BossUI.SetActive(false);
		yield return new WaitForSeconds(2.5f);
		if (DeathUI != null) DeathUI.SetActive(true);
		if (furneralArea != null) furneralArea.SetActive(true);
		yield return new WaitForSeconds(2.5f);
		yield return StartCoroutine(DemoEnding(false));
		playingCutscene = false;
	}

	public void BossHurt(int damage = 1)
	{
		if (dal != null) dal.isHit = true;
		int mult = Mathf.Clamp(combo >= 1 ? combo : 1, 1, 100);
		daldiHits++;
		BossHealth -= mult * damage;
		if (damage > 0)
		{
			AddCombo();
		}
		else
		{
			comboTime = 16f;
		}
		BossHealth = Mathf.Clamp(BossHealth, 0, 30);
		nextSkySpin += 0.35f;
		if (daldiHits == 1)
		{
			DeleteAllProjectiles();
			if (titleCard != null)
			{
				for (int i = 0; i < titleCard.Length; i++)
				{
					if (titleCard[i] != null) titleCard[i].SetActive(false);
				}
			}
			if (source != null)
			{
				source.Stop();
				if (prime_transition != null) source.PlayOneShot(prime_transition);
			}
			StartCoroutine(AfterBossStart());
		}
		else if (BossHealth <= 15)
		{
			if (primeParticles != null) primeParticles.SetActive(true);
			if (gc != null) gc.god = false;
		}
		if (BossHealth <= 0)
		{
			DeleteAllProjectiles();
			StartCoroutine(endingCutscene());
		}
	}

	public IEnumerator ShowInfo(string name, string desc)
	{
		if (ItemInfoName != null) ItemInfoName.text = name;
		if (ItemInfoDesc != null) ItemInfoDesc.text = desc;
		if (ItemInfoGroup != null)
		{
			ItemInfoGroup.alpha = 0f;
			float t = 0f;
			while (t < 0.35f)
			{
				t += Time.unscaledDeltaTime;
				ItemInfoGroup.alpha = Mathf.Clamp01(t / 0.35f);
				yield return null;
			}
			ItemInfoGroup.alpha = 1f;
			yield return new WaitForSecondsRealtime(3f);
			t = 0f;
			while (t < 0.35f)
			{
				t += Time.unscaledDeltaTime;
				ItemInfoGroup.alpha = 1f - Mathf.Clamp01(t / 0.35f);
				yield return null;
			}
			ItemInfoGroup.alpha = 0f;
		}
		else
		{
			yield return new WaitForSecondsRealtime(3f);
		}
	}

	private IEnumerator DemoEnding(bool beatBefore)
	{
		SaveLoadSystem sls = FindObjectOfType<SaveLoadSystem>();
		if (sls != null && sls.Data != null)
		{
			sls.Data.daldiPrimeUnlocked = true;
			sls.Save();
		}
		if (titleCard != null)
		{
			for (int i = 0; i < titleCard.Length; i++)
			{
				if (titleCard[i] != null)
				{
					titleCard[i].SetActive(true);
					yield return new WaitForSeconds(0.5f);
				}
			}
		}
		if (maskVerseMeme != null)
		{
			maskVerseMeme.Play();
			yield return new WaitForSeconds(3f);
		}
		yield return new WaitForSeconds(1.5f);
		if (gc != null && gc.player != null) gc.player.locked = false;
		SceneManager.LoadScene("MainMenu");
		yield return null;
	}
}

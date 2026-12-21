using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.AI;

public class SwagTime : MonoBehaviour
{
	[CompilerGenerated]
	private sealed class _003CGETREADY_003Ed__27 : IEnumerator<object>, IEnumerator, IDisposable
	{
		private int _003C_003E1__state;

		private object _003C_003E2__current;

		public SwagTime _003C_003E4__this;

		object IEnumerator<object>.Current
		{
			[DebuggerHidden]
			get
			{
				return _003C_003E2__current;
			}
		}

		object IEnumerator.Current
		{
			[DebuggerHidden]
			get
			{
				return _003C_003E2__current;
			}
		}

		[DebuggerHidden]
		public _003CGETREADY_003Ed__27(int _003C_003E1__state)
		{
			this._003C_003E1__state = _003C_003E1__state;
		}

		[DebuggerHidden]
		void IDisposable.Dispose()
		{
		}

		private bool MoveNext()
		{
			int num = _003C_003E1__state;
			SwagTime swagTime = _003C_003E4__this;
			if (num != 0)
			{
				if (num != 1)
				{
					return false;
				}
				_003C_003E1__state = -1;
				if (swagTime == null)
				{
					return false;
				}
				swagTime.Reloading = false;
				swagTime.IsShooting = true;
				swagTime.Music.Stop();
				swagTime.Music.PlayOneShot(swagTime.Mus_Finished);
				swagTime.StartCoroutine(swagTime.SniperShoot());
				return false;
			}
			_003C_003E1__state = -1;
			if (swagTime == null)
			{
				return false;
			}
			swagTime.Music.clip = swagTime.Mus_Startin;
			swagTime.Music.loop = true;
			swagTime.Music.Play();
			_003C_003E2__current = new WaitForSeconds(swagTime.Mus_Startin.length);
			_003C_003E1__state = 1;
			return true;
		}

		bool IEnumerator.MoveNext()
		{
			//ILSpy generated this explicit interface implementation from .override directive in MoveNext
			return this.MoveNext();
		}

		[DebuggerHidden]
		void IEnumerator.Reset()
		{
			throw new NotSupportedException();
		}
	}

	[CompilerGenerated]
	private sealed class _003CSniperShoot_003Ed__26 : IEnumerator<object>, IEnumerator, IDisposable
	{
		private int _003C_003E1__state;

		private object _003C_003E2__current;

		public SwagTime _003C_003E4__this;

		object IEnumerator<object>.Current
		{
			[DebuggerHidden]
			get
			{
				return _003C_003E2__current;
			}
		}

		object IEnumerator.Current
		{
			[DebuggerHidden]
			get
			{
				return _003C_003E2__current;
			}
		}

		[DebuggerHidden]
		public _003CSniperShoot_003Ed__26(int _003C_003E1__state)
		{
			this._003C_003E1__state = _003C_003E1__state;
		}

		[DebuggerHidden]
		void IDisposable.Dispose()
		{
		}

		private bool MoveNext()
		{
			int num = _003C_003E1__state;
			SwagTime swagTime = _003C_003E4__this;
			if (num != 0)
			{
				if (num != 1)
				{
					return false;
				}
				_003C_003E1__state = -1;
				if (swagTime == null || swagTime.player == null)
				{
					return false;
				}
				Vector3 direction = swagTime.player.position - swagTime.transform.position;
				string[] layerNames = new string[3] { "Default", "Window", "Player" };
				if (Physics.Raycast(swagTime.transform.position + Vector3.up * 2f, direction, out RaycastHit hit, 150f, LayerMask.GetMask(layerNames)) && hit.transform != null && hit.transform.CompareTag("Player") && swagTime.coolDown <= 0f && swagTime.ps != null)
				{
					swagTime.ps.hurt(1);
				}
				swagTime.Sounds.PlayOneShot(swagTime.Shooting_Sniper);
				swagTime.coolDown = swagTime.Mus_Finished.length - 0.1f;
				swagTime.IsShooting = false;
				return false;
			}
			_003C_003E1__state = -1;
			if (swagTime == null)
			{
				return false;
			}
			swagTime.SwagTimeAnimator.SetTrigger("Shoot");
			_003C_003E2__current = new WaitForSeconds(0.8f);
			_003C_003E1__state = 1;
			return true;
		}

		bool IEnumerator.MoveNext()
		{
			//ILSpy generated this explicit interface implementation from .override directive in MoveNext
			return this.MoveNext();
		}

		[DebuggerHidden]
		void IEnumerator.Reset()
		{
			throw new NotSupportedException();
		}
	}

	public GameControllerScript gc;

	[Space]
	[Header("AI")]
	private NavMeshAgent agent;

	public AILocationSelectorScript wanderer;

	public Animator SwagTimeAnimator;

	public float coolDown;

	private bool IsNear;

	private float NearCooldown;

	private bool Kicked;

	private bool SeesPlayer;

	private bool Reloading;

	private bool IsShooting;

	[Space]
	public Transform player;

	private PlayerScript ps;

	[Header("Audio")]
	public AudioSource Sounds;

	public AudioSource Music;

	[Space]
	public AudioClip Reloading_Sniper;

	public AudioClip Shooting_Sniper;

	public AudioClip Punch_Away;

	[Space]
	public AudioClip Mus_Neutral;

	public AudioClip Mus_Startin;

	public AudioClip Mus_Finished;

	private float maxDistance;

	private float minDistance;

	private void Start()
	{
		Music.clip = Mus_Neutral;
		Music.loop = true;
		Music.Play();
		ps = player.GetComponent<PlayerScript>();
		agent = GetComponent<NavMeshAgent>();
	}

	private void Update()
	{
		agent.isStopped = Reloading || IsShooting;
		if (IsNear)
		{
			if (NearCooldown > 0f)
			{
				NearCooldown -= Time.deltaTime * 1.5f;
			}
			else if (!Kicked)
			{
				gc.player.Knock(250f, 0.5f);
				Kicked = true;
				Music.PlayOneShot(Punch_Away);
				SwagTimeAnimator.SetTrigger("punch");
			}
		}
		if (player != null)
		{
			float num = (Vector3.Distance(player.position, base.transform.position) - minDistance) / (maxDistance - minDistance);
			float num2 = 1f - num;
			num2 = ((num2 < 0f) ? 0f : num2);
			num2 = ((num2 > 1f) ? 1f : num2);
			Music.volume = (SeesPlayer ? 1f : num2);
		}
		if (coolDown <= 0f)
		{
			if (Music.clip != Mus_Neutral && !Reloading && !SeesPlayer)
			{
				setMusic(Mus_Neutral);
			}
		}
		else
		{
			coolDown -= Time.deltaTime;
		}
	}

	private void FixedUpdate()
	{
		if (!(player != null))
		{
			return;
		}
		Vector3 direction = player.position - base.transform.position;
		string[] layerNames = new string[3] { "Default", "Window", "Player" };
		if (Physics.Raycast(base.transform.position + Vector3.up * 2f, direction, out RaycastHit hit, 150f, LayerMask.GetMask(layerNames)) && hit.transform != null && hit.transform.CompareTag("Player") && coolDown <= 0f)
		{
			SeesPlayer = true;
			if (!Reloading && !IsShooting)
			{
				Reloading = true;
				StartCoroutine(GETREADY());
			}
			return;
		}
		if (IsShooting)
		{
			return;
		}
		SeesPlayer = false;
		if (!Music.isPlaying)
		{
			Music.clip = Mus_Neutral;
			Music.loop = true;
			Music.Play();
		}
		if (agent != null && agent.velocity.magnitude <= 1f)
		{
			Wander();
		}
	}

	[IteratorStateMachine(typeof(_003CSniperShoot_003Ed__26))]
	private IEnumerator SniperShoot()
	{
		return new _003CSniperShoot_003Ed__26(0)
		{
			_003C_003E4__this = this
		};
	}

	[IteratorStateMachine(typeof(_003CGETREADY_003Ed__27))]
	private IEnumerator GETREADY()
	{
		return new _003CGETREADY_003Ed__27(0)
		{
			_003C_003E4__this = this
		};
	}

	private void Wander()
	{
		wanderer.GetNewTarget();
		agent.SetDestination(wanderer.gameObject.transform.position);
	}

	public void setMusic(AudioClip mus)
	{
		Music.clip = mus;
		Music.loop = true;
		Music.Play();
	}

	private void OnTriggerEnter(Collider other)
	{
		if (other.CompareTag("Player"))
		{
			Kicked = false;
			NearCooldown = 3f;
			IsNear = true;
		}
	}

	private void OnTriggerExit(Collider other)
	{
		if (other.CompareTag("Player"))
		{
			IsNear = false;
			NearCooldown = 3f;
			Kicked = false;
		}
	}
}

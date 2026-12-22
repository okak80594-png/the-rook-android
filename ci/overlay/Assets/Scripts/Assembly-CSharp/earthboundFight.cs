using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using DaldisHouseUD.DialogueSystem;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class earthboundFight : MonoBehaviour
{
	[CompilerGenerated]
	private sealed class _003CdeathProcess_003Ed__24 : IEnumerator<object>, IEnumerator, IDisposable
	{
		private int _003C_003E1__state;

		private object _003C_003E2__current;

		public earthboundFight _003C_003E4__this;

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
		public _003CdeathProcess_003Ed__24(int _003C_003E1__state)
		{
			this._003C_003E1__state = _003C_003E1__state;
		}

		[DebuggerHidden]
		void IDisposable.Dispose()
		{
		}

		private bool MoveNext()
		{
			switch (_003C_003E1__state)
			{
			default:
				return false;
			case 0:
				_003C_003E1__state = -1;
				_003C_003E4__this.aud.PlayOneShot(_003C_003E4__this.fuckingDie);
				_003C_003E4__this.daldin.color = Color.white;
				_003C_003E4__this.daldin.color = new Color(0f, 0f, 0f, 1f); // DOTweenModuleUI stripped from export
				_003C_003E2__current = new WaitForSecondsRealtime(0.5f);
				_003C_003E1__state = 1;
				return true;
			case 1:
				_003C_003E1__state = -1;
				_003C_003E4__this.daldin.gameObject.SetActive(false);
				_003C_003E2__current = new WaitForSecondsRealtime(2f);
				_003C_003E1__state = 2;
				return true;
			case 2:
				_003C_003E1__state = -1;
				_003C_003E4__this.Music.Stop();
				_003C_003E4__this.Music.PlayOneShot(_003C_003E4__this.mus_win);
				_003C_003E4__this.winPopup.SetActive(true);
				_003C_003E2__current = new WaitForSecondsRealtime(5f);
				_003C_003E1__state = 3;
				return true;
			case 3:
				_003C_003E1__state = -1;
				_003C_003E4__this.aud.Stop();
				{
					UnityEvent unityEvent = new UnityEvent();
					unityEvent.AddListener(delegate
					{
						_003C_003E4__this.gameObject.SetActive(false);
					});
					unityEvent.AddListener(delegate
					{
						_003C_003E4__this.gc.learningActive = false;
					});
					_003C_003E4__this.StartCoroutine(_003C_003E4__this.ts.screenFade(unityEvent));
				}
				_003C_003E4__this.gc.primeAmbience.UnPause();
				return false;
			}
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
	private sealed class _003CstartDeath_003Ed__23 : IEnumerator<object>, IEnumerator, IDisposable
	{
		private int _003C_003E1__state;

		private object _003C_003E2__current;

		public earthboundFight _003C_003E4__this;

		private Color _003Ctrans_003E5__2;

		private Color _003CNOTtrans_003E5__3;

		private int _003Ci_003E5__4;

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
		public _003CstartDeath_003Ed__23(int _003C_003E1__state)
		{
			this._003C_003E1__state = _003C_003E1__state;
		}

		[DebuggerHidden]
		void IDisposable.Dispose()
		{
		}

		private bool MoveNext()
		{
			switch (_003C_003E1__state)
			{
			default:
				return false;
			case 0:
				_003C_003E1__state = -1;
				_003C_003E4__this.Music.Stop();
				_003Ctrans_003E5__2 = new Color(1f, 1f, 1f, 0f);
				_003CNOTtrans_003E5__3 = new Color(1f, 1f, 1f, 1f);
				_003C_003E4__this.aud.PlayOneShot(_003C_003E4__this.fuckingDie);
				_003Ci_003E5__4 = 0;
				goto IL_loop;
			case 1:
				_003C_003E1__state = -1;
				_003C_003E4__this.daldin.color = _003Ctrans_003E5__2;
				_003C_003E2__current = new WaitForSecondsRealtime(0.1f);
				_003C_003E1__state = 2;
				return true;
			case 2:
				_003C_003E1__state = -1;
				_003C_003E4__this.daldin.color = _003CNOTtrans_003E5__3;
				_003Ci_003E5__4++;
				goto IL_loop;
			case 3:
				_003C_003E1__state = -1;
				{
					UnityEvent unityEvent = new UnityEvent();
					unityEvent.AddListener(delegate
					{
						_003C_003E4__this.StartCoroutine(_003C_003E4__this.deathProcess());
					});
					unityEvent.AddListener(delegate
					{
						_003C_003E4__this.textin.gameObject.SetActive(false);
					});
					_003C_003E4__this.textin.gameObject.SetActive(true);
					_003C_003E4__this.StartCoroutine(Dialogue.WriteText(_003C_003E4__this.deathText, _003C_003E4__this.textin, unityEvent));
				}
				_003C_003E4__this.daldiDiesChapter1 = true;
				return false;
			}
			IL_loop:
			if (_003Ci_003E5__4 < 4)
			{
				_003C_003E2__current = new WaitForSecondsRealtime(0.1f);
				_003C_003E1__state = 1;
				return true;
			}
			_003C_003E2__current = new WaitForSecondsRealtime(1f);
			_003C_003E1__state = 3;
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

	[Header("gameobjects")]
	public GameObject buttins;

	public GameObject winPopup;

	[Header("audio")]
	public AudioSource aud;

	public AudioSource Music;

	public AudioClip fuckingDie;

	public AudioClip getHurd;

	public AudioClip mus_win;

	[Header("dialogue")]
	public TMP_Text textin;

	public Sentence startText;

	public Sentence deathText;

	[Header("ui")]
	public Image daldin;

	public Sprite normalDaldi;

	public Sprite hurtDaldi;

	[Header("other")]
	public transitionScript ts;

	public GameControllerScript gc;

	public Image background;

	private bool daldiDiesChapter1;

	private bool startt;

	private bool done;

	private bool dead;
	private int buttonsFrame = -1;

	private void Start()
	{
		if (gc != null && gc.primeAmbience != null)
		{
			gc.primeAmbience.Pause();
		}
		if (daldin != null)
		{
			daldin.sprite = normalDaldi;
		}
		UnityEvent unityEvent = new UnityEvent();
		unityEvent.AddListener(delegate
		{
			if (textin != null)
			{
				textin.gameObject.SetActive(false);
			}
		});
		unityEvent.AddListener(delegate
		{
			if (buttins != null)
			{
				buttins.SetActive(true);
			}
		});
		unityEvent.AddListener(delegate
		{
			buttonsFrame = Time.frameCount;
		});
		StartCoroutine(Dialogue.WriteText(startText, textin, unityEvent));
	}

	private void Update()
	{
		if (background != null && background.material != null)
		{
			background.material.SetFloat("_UnScaledTime", Time.unscaledTime);
		}
		if (!dead && buttins != null && buttins.activeSelf && buttonsFrame >= 0 && Time.frameCount > buttonsFrame && DaldiMobileInput.ConfirmDown())
		{
			kill();
		}
	}

	public void kill()
	{
		if (dead)
		{
			return;
		}
		dead = true;
		if (buttins != null)
		{
			buttins.SetActive(false);
		}
		StartCoroutine(startDeath());
	}

	[IteratorStateMachine(typeof(_003CstartDeath_003Ed__23))]
	public IEnumerator startDeath()
	{
		return new _003CstartDeath_003Ed__23(0)
		{
			_003C_003E4__this = this
		};
	}

	[IteratorStateMachine(typeof(_003CdeathProcess_003Ed__24))]
	public IEnumerator deathProcess()
	{
		return new _003CdeathProcess_003Ed__24(0)
		{
			_003C_003E4__this = this
		};
	}
}

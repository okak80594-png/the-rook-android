using UnityEngine;

public abstract class Singleton<T> : MonoBehaviour where T : Component
{
	private static T _instance;

	public static T Instance
	{
		get
		{
			if (_instance == null)
			{
				_instance = Object.FindObjectOfType<T>();
				if (_instance == null)
				{
					GameObject go = new GameObject(typeof(T).Name);
					_instance = go.AddComponent<T>();
				}
			}
			return _instance;
		}
	}

	protected virtual void Awake()
	{
		if (_instance == null)
		{
			_instance = this as T;
		}
	}

	protected virtual void OnDestroy()
	{
		if (ReferenceEquals(_instance, this))
		{
			_instance = null;
		}
	}
}

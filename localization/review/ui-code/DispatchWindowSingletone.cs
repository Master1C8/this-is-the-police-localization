public class DispatchWindowSingletone<T> : DispatchWindow where T : DispatchWindowSingletone<T>
{
	private static T instance;

	private static WindowLoadable<T> loadable;

	public static T Instance
	{
		get
		{
			if (instance == null)
			{
				if (loadable == null)
				{
					loadable = new WindowLoadable<T>();
				}
				instance = loadable.Instance;
				loadable = null;
			}
			return instance;
		}
	}

	public static void PreloadWindow()
	{
		if (!(instance != null))
		{
			if (loadable == null)
			{
				loadable = new WindowLoadable<T>();
			}
			loadable.Preload();
		}
	}

	protected override void Awake()
	{
		base.Awake();
		instance = this as T;
	}

	private void OnDestroy()
	{
		instance = (T)null;
		loadable = null;
	}
}

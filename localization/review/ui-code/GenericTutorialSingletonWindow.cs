public class GenericTutorialSingletonWindow : GenericTutorialWindow
{
	private static GenericTutorialSingletonWindow instance;

	private static WindowLoadable<GenericTutorialSingletonWindow> loadable;

	public static GenericTutorialSingletonWindow Instance
	{
		get
		{
			if (instance == null)
			{
				if (loadable == null)
				{
					loadable = new WindowLoadable<GenericTutorialSingletonWindow>();
				}
				instance = loadable.Instance;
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
				loadable = new WindowLoadable<GenericTutorialSingletonWindow>();
			}
			loadable.Preload();
		}
	}

	protected override void Awake()
	{
		base.Awake();
		instance = this;
	}

	private void OnDestroy()
	{
		instance = null;
		loadable = null;
	}
}

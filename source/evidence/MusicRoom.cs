using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MusicRoom : BaseWindow
{
	[SerializeField]
	private Canvas MainCanvas;

	[SerializeField]
	private Canvas WindowsCanvas;

	[SerializeField]
	private Animator CameraBlur;

	[SerializeField]
	private CoverWindow CoverWindow;

	[SerializeField]
	private CatalogWindow CatalogWindow;

	[SerializeField]
	private Button GoToMapButton;

	[SerializeField]
	private CatalogButton CatalogButton;

	[SerializeField]
	private Transform ObjectSetRoot;

	private bool closing;

	private MusicRoomObjectSet currentObjects;

	private AsyncOperation preloadOperation;

	private bool mapLoaded;

	public static MusicRoom Instance { get; private set; }

	public override void Open()
	{
		GoToMapButton.interactable = true;
		MainCanvas.enabled = true;
		base.Open();
	}

	public void OnWindowOpened()
	{
		if (!closing)
		{
			if (GameSettings.Current.FXQuality >= 1)
			{
				CameraBlur.SetBool("IsBlurred", value: true);
			}
			GoToMapButton.interactable = false;
			CatalogButton.Hide();
		}
	}

	public void OnWindowClosed()
	{
		if (!closing)
		{
			CameraBlur.SetBool("IsBlurred", value: false);
			GoToMapButton.interactable = true;
			CatalogButton.Show();
			currentObjects.Shelf.IsEnabled = true;
		}
	}

	public void GoToMap()
	{
		if (!closing)
		{
			closing = true;
			GoToMapInternal();
		}
	}

	public void CloseAll()
	{
		Close();
		CatalogWindow.Close();
		CoverWindow.Close();
	}

	public BaseCoverWindowItem GetICovertemTemplate()
	{
		return currentObjects.CoverWindowItemTemplate;
	}

	public void PrepareForVinylSelection()
	{
		closing = true;
		CameraBlur.SetBool("IsBlurred", value: false);
		GoToMapButton.interactable = false;
		CatalogButton.Hide();
		currentObjects.Shelf.IsEnabled = false;
	}

	public void PutVinylOn(Vinyl vinyl, Action flyInCallback)
	{
		currentObjects.MusicPlayer.PutOn(vinyl, flyInCallback, delegate
		{
			GoToMapButton.interactable = false;
			CatalogButton.Hide();
			StartCoroutine(OnVinylSelectedCoroutine(vinyl));
		});
	}

	public void AddNewVinyl(Vinyl vinyl)
	{
		currentObjects.Shelf.AddNewVinyl(vinyl);
	}

	protected override void Awake()
	{
		if (Instance != null && Instance != this)
		{
			UnityEngine.Object.Destroy(Instance.transform.root.gameObject);
		}
		SelectCurrentObjectSet();
		base.Awake();
		Instance = this;
		UnityEngine.Object.DontDestroyOnLoad(base.transform.root.gameObject);
	}

	protected override void OnOpen()
	{
		base.OnOpen();
		currentObjects.Shelf.IsEnabled = true;
	}

	protected override void OnClose()
	{
		base.OnClose();
		if (closing)
		{
			closing = false;
			MainCanvas.enabled = false;
			WindowsCanvas.enabled = false;
			if (preloadOperation != null)
			{
				preloadOperation.allowSceneActivation = true;
				preloadOperation = null;
			}
			else
			{
				ScreenFade.FadeIn();
			}
		}
	}

	private void SelectCurrentObjectSet()
	{
		switch (GameManager.State.Jack.CurrentPlayer)
		{
		case MusicPlayers.Vinyl:
			currentObjects = CreateObjectSet("Prefabs/MusicRoom/Vinyl");
			break;
		case MusicPlayers.Cassette:
			currentObjects = CreateObjectSet("Prefabs/MusicRoom/Cassette");
			break;
		case MusicPlayers.CD:
			currentObjects = CreateObjectSet("Prefabs/MusicRoom/CD");
			break;
		default:
			throw new ApplicationException("Invalid music player: " + GameManager.State.Jack.CurrentPlayer);
		}
	}

	private MusicRoomObjectSet CreateObjectSet(string path)
	{
		MusicRoomObjectSet original = Resources.Load<MusicRoomObjectSet>(path);
		MusicRoomObjectSet musicRoomObjectSet = UnityEngine.Object.Instantiate(original);
		musicRoomObjectSet.transform.SetParent(ObjectSetRoot);
		musicRoomObjectSet.transform.localScale = Vector3.one;
		musicRoomObjectSet.transform.localPosition = Vector3.zero;
		musicRoomObjectSet.gameObject.SetActive(value: true);
		return musicRoomObjectSet;
	}

	private void OnEnable()
	{
		GoToMapButton.interactable = true;
		MainCanvas.enabled = true;
	}

	private void Start()
	{
		WindowsCanvas.enabled = true;
	}

	protected override void Update()
	{
		base.Update();
		WindowsCanvas.enabled = true;
	}

	private IEnumerator OnVinylSelectedCoroutine(Vinyl selectedVinyl)
	{
		yield return new WaitForSeconds(1f);
		MusicManager.Instance.PlayMusic(selectedVinyl);
		yield return new WaitForSeconds(1f);
		ScreenFade.FadeOut(delegate
		{
			currentObjects.Shelf.PutBack();
			GoToMapInternal();
		});
	}

	private void GoToMapInternal()
	{
		CoverWindow.Close();
		CatalogWindow.Close();
		ScreenFade.FadeOut(delegate
		{
			currentObjects.Shelf.PutBack();
			Close();
			if (!mapLoaded)
			{
				mapLoaded = true;
				preloadOperation = SceneManager.LoadSceneAsync("Map");
				preloadOperation.allowSceneActivation = false;
				preloadOperation.priority = 1;
			}
		});
	}
}

using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class MainMenu : MonoBehaviour
{
	[SerializeField]
	private Button ContinueButton;

	[SerializeField]
	private Button LoadButton;

	[SerializeField]
	private Button SandboxButton;

	[SerializeField]
	private Button SandboxContinueButton;

	[SerializeField]
	private Button CreditsButton;

	[SerializeField]
	private Button ComicsButton;

	[SerializeField]
	private AudioSource MusicSource;

	[SerializeField]
	private AudioClip Act1Music;

	[SerializeField]
	private AudioClip Act2Music;

	[SerializeField]
	private AudioClip Act3Music;

	[SerializeField]
	private PerformanceTestWindow PerformanceTestWindow;

	[SerializeField]
	private UIGroupNavigation MainGroup;

	[SerializeField]
	private MainMenuMessageWindow MessageWindow;

	private bool startingNewGame;

	private bool isContinuing;

	private bool startingNewSandbox;

	private bool continuingSandbox;

	private bool loadingCredits;

	private bool loadingComics;

	private bool exiting;

	private bool showingLeaderboards;

	private MainMenuGroupManager groupManager;

	private static MainMenu instance;

	private bool saveFileWasCorrupted;

	public static bool Initialized { get; private set; }

	public void NewGame()
	{
		if (startingNewGame)
		{
			return;
		}
		startingNewGame = true;
		if (GameManager.CanLoadCampaign || saveFileWasCorrupted)
		{
			string id = ((!saveFileWasCorrupted) ? "NewGameConfirmation" : "NewGameOverCorruptSaveFile");
			BaseWindowSingleton<ConfirmationWindow>.Instance.Show(TextDatabase.GetLocalizedText(id), delegate(bool accepted)
			{
				if (startingNewGame)
				{
					if (accepted)
					{
						StartNewGame();
					}
					else
					{
						startingNewGame = false;
					}
				}
			});
		}
		else
		{
			StartNewGame();
		}
	}

	private void StartNewGame()
	{
		GameLevelManager.LoadLevel("DayStart", checkpoint: false, delegate
		{
			GameManager.NewGame();
		});
	}

	public void Continue()
	{
		if (!isContinuing)
		{
			isContinuing = true;
			GameLevelManager.LoadDay(0);
		}
	}

	public void NewSandbox()
	{
		if (startingNewSandbox)
		{
			return;
		}
		startingNewSandbox = true;
		if (GameManager.CanLoadSandbox)
		{
			BaseWindowSingleton<ConfirmationWindow>.Instance.Show(TextDatabase.GetLocalizedText("NewSandboxConfirmation"), delegate(bool accept)
			{
				if (startingNewSandbox)
				{
					if (accept)
					{
						StartNewSandbox();
					}
					else
					{
						startingNewSandbox = false;
					}
				}
			});
		}
		else
		{
			StartNewSandbox();
		}
	}

	private void StartNewSandbox()
	{
		GameLevelManager.LoadLevel("SandboxStart", checkpoint: false, delegate
		{
			GameManager.NewSandbox();
		});
	}

	public void ContinueSandbox()
	{
		if (!continuingSandbox)
		{
			continuingSandbox = true;
			GameLevelManager.LoadLevel("DayStart", checkpoint: false, delegate
			{
				GameManager.ContinueSandbox();
			});
		}
	}

	public void LoadCredits()
	{
		if (!loadingCredits)
		{
			loadingCredits = true;
			GameLevelManager.LoadLevel("Credits", checkpoint: false);
		}
	}

	public void LoadComics()
	{
		if (!loadingComics)
		{
			loadingComics = true;
			GameLevelManager.LoadLevel("Jackass", checkpoint: false);
		}
	}

	public void ExitGame()
	{
		if (!exiting)
		{
			exiting = true;
			ScreenFade.FadeOut(delegate
			{
				Application.Quit();
			});
		}
	}

	public static void Initialize()
	{
		if (!(instance == null))
		{
			instance.StartCoroutine(instance.InitializeCoroutine());
		}
	}

	public static void ShowLoadingMessage()
	{
		if (!(instance == null))
		{
			BaseWindowSingleton<LoadGameWindow>.Instance.Close();
			BaseWindowSingleton<ConfirmationWindow>.Instance.Close();
			instance.startingNewGame = false;
			instance.startingNewSandbox = false;
			if (!instance.MessageWindow.IsOpen)
			{
				instance.MessageWindow.Open();
			}
		}
	}

	public void ShowLeaderboards()
	{
		if (!showingLeaderboards)
		{
			showingLeaderboards = true;
			GameLevelManager.LoadLevel("SandboxLeaderboards", checkpoint: false);
		}
	}

	private void Awake()
	{
		instance = this;
		Initialized = false;
		groupManager = GetComponentInChildren<MainMenuGroupManager>();
		groupManager.HideAllGroups();
	}

	private void OnDestroy()
	{
		instance = null;
	}

	private void Start()
	{
		StartCoroutine(InitializeCoroutine());
	}

	private IEnumerator InitializeCoroutine()
	{
		groupManager.HideAllGroups();
		if (GameSettings.Current == null)
		{
			Debug.LogError("Settings is not initialized yet");
			yield break;
		}
		Initialized = true;
		yield return StartCoroutine(LoadDataCoroutine());
		CreditsButton.gameObject.SetActive(GameSettings.Current.CreditsEnabled);
		ContinueButton.gameObject.SetActive(GameManager.CanLoadCampaign);
		LoadButton.gameObject.SetActive(GameManager.CanLoadCampaign);
		LoadButton.GetComponentInParent<UIGroupNavigation>().Deactivate();
		LoadButton.GetComponentInParent<UIGroupNavigation>().Activate(autoActivate: true);
		if (BuildInfo.Instance.SandboxMode && !GameSettings.Current.SandboxEnabled && (GameSettings.Current.CreditsEnabled || GameManager.CanLoadSandbox))
		{
			GameSettings.Current.SandboxEnabled = true;
			GameSettings.Current.Save();
		}
		SandboxButton.gameObject.SetActive(BuildInfo.Instance.SandboxMode && GameSettings.Current.SandboxEnabled);
		SandboxContinueButton.gameObject.SetActive(GameManager.CanLoadSandbox);
		Application.targetFrameRate = 60;
		if (Application.platform == RuntimePlatform.WindowsPlayer || Application.platform == RuntimePlatform.OSXPlayer || Application.platform == RuntimePlatform.LinuxPlayer)
		{
			bool waitingForPerformance = false;
			if (!GameSettings.Current.DonePerformaceTest)
			{
				waitingForPerformance = true;
				PerformanceTestWindow.Show(delegate
				{
					waitingForPerformance = false;
				});
			}
			yield return new WaitWhile(() => waitingForPerformance);
		}
		int lastDay = 0;
		if (GameManager.CanLoadCampaign)
		{
			lastDay = GameManager.GameSave.LastDay.Day + 1;
		}
		if (lastDay >= GameParametersDatabase.Instance.SecondBlackoutEndDay)
		{
			MusicSource.clip = Act3Music;
		}
		else if (lastDay >= GameParametersDatabase.Instance.ComaEndDay)
		{
			MusicSource.clip = Act2Music;
		}
		else
		{
			MusicSource.clip = Act1Music;
		}
		if (GameSettings.Current.CreditsEnabled && !GameSettings.Current.ComicsEnabled)
		{
			GameSettings.Current.ComicsEnabled = true;
			GameSettings.Current.Save();
		}
		ComicsButton.gameObject.SetActive(GameSettings.Current.ComicsEnabled);
		if (MainGroup != null)
		{
			MainGroup.Deactivate();
			MainGroup.Activate(autoActivate: true);
		}
		groupManager.ShowInitialGroup();
		MusicSource.Play();
	}

	private IEnumerator LoadDataCoroutine()
	{
		bool waitingForStorage = true;
		LoadData(delegate
		{
			waitingForStorage = false;
		});
		yield return new WaitWhile(() => waitingForStorage);
		ScreenFade.FadeIn();
		GameSettings.Current.ApplyAudioOptions();
		GameSettings.Current.ApplyOtherOptions();
	}

	private void LoadData(Action callback)
	{
		saveFileWasCorrupted = false;
		GameManager.TryLoadingProgress(delegate(StorageResults result)
		{
			string localizedText;
			switch (result)
			{
			case StorageResults.Success:
			case StorageResults.FileNotFound:
				callback();
				return;
			case StorageResults.FileCorrupted:
				localizedText = TextDatabase.GetLocalizedText("LoadErrorMessageCorrupt");
				break;
			default:
				localizedText = TextDatabase.GetLocalizedText("LoadErrorMessage");
				break;
			}
			string message = localizedText;
			ScreenFade.ShowFullScreenMessage(message, TextDatabase.GetLocalizedText("Retry"), TextDatabase.GetLocalizedText("Continue"), delegate(int choice)
			{
				ScreenFade.HideFullScreenMessage(delegate
				{
					if (choice == 1)
					{
						LoadData(callback);
					}
					else
					{
						saveFileWasCorrupted = true;
						callback();
					}
				});
			});
		});
	}
}

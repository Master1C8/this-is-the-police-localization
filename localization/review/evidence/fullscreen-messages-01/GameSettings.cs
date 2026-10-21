using System;
using System.Collections;
using System.IO;
using System.Text;
using System.Xml.Serialization;
using UnityEngine;

public class GameSettings
{
	private float sfxVolume = 1f;

	private float musicVolume = 1f;

	private float cutscenesVolume = 1f;

	private SystemLanguage language = TextDatabase.Instance.DefaultLanguage;

	private static Action reloadCallback;

	private static XmlSerializer serializer = new XmlSerializer(typeof(GameSettings));

	public static GameSettings Current { get; private set; }

	public static bool Loaded { get; private set; }

	public int Width { get; set; }

	public int Height { get; set; }

	public bool IsFullScreen { get; set; }

	public bool VSync { get; set; }

	public int AntiAliasing { get; set; }

	public int TextureLOD { get; set; }

	public int FXQuality { get; set; }

	public bool AberrationEffect { get; set; }

	public float SFXVolume
	{
		get
		{
			return sfxVolume;
		}
		set
		{
			sfxVolume = Mathf.Clamp01(value);
		}
	}

	public float MusicVolume
	{
		get
		{
			return musicVolume;
		}
		set
		{
			musicVolume = Mathf.Clamp01(value);
		}
	}

	public float CutscenesVolume
	{
		get
		{
			return cutscenesVolume;
		}
		set
		{
			cutscenesVolume = Mathf.Clamp01(value);
		}
	}

	public SystemLanguage Language
	{
		get
		{
			return language;
		}
		set
		{
			language = value;
		}
	}

	public bool GamepadInput { get; set; }

	public bool Vibration { get; set; }

	public bool GamepadSound { get; set; }

	public bool UseCustomCursor { get; set; }

	public TutorialSettings Tutorial { get; set; }

	public bool CreditsEnabled { get; set; }

	public bool ComicsEnabled { get; set; }

	public bool SandboxEnabled { get; set; }

	public bool DonePerformaceTest { get; set; }

	public float SafeArea { get; set; }

	public GameSettings()
	{
		Width = Screen.width;
		Height = Screen.height;
		IsFullScreen = true;
		VSync = true;
		if (Width > 1920)
		{
			TextureLOD = 0;
		}
		else
		{
			TextureLOD = 1;
		}
		FXQuality = 2;
		if (Application.platform == RuntimePlatform.Android || Application.platform == RuntimePlatform.IPhonePlayer)
		{
			FXQuality = 0;
		}
		AberrationEffect = true;
		if (Application.platform == RuntimePlatform.PS4 || Application.platform == RuntimePlatform.Android || Application.platform == RuntimePlatform.IPhonePlayer)
		{
			AberrationEffect = false;
		}
		MusicVolume = 1f;
		SFXVolume = 1f;
		CutscenesVolume = 1f;
		GamepadInput = !ShouldDisableGamepad();
		Vibration = true;
		GamepadSound = true;
		UseCustomCursor = true;
		Language = TextDatabase.Instance.GetPossibleLanguage(Application.systemLanguage);
		SafeArea = 1f;
		Tutorial = new TutorialSettings();
	}

	public static void Load(Action callback)
	{
		reloadCallback = callback;
		Current = null;
		Loaded = false;
		Initialize();
	}

	private static void Initialize()
	{
		if (Current != null)
		{
			if (ShouldDisableGamepad())
			{
				Current.GamepadInput = false;
			}
		}
		else
		{
			if (Loaded)
			{
				return;
			}
			Debug.Log("Trying to load settings...");
			Load(delegate(GameSettings settings, StorageResults result)
			{
				if (settings != null)
				{
					Debug.Log("Loaded Settings from file. Language: " + settings.language);
					Current = settings;
				}
				else
				{
					Debug.Log("Creating new settings object.");
					Current = new GameSettings();
				}
				if (ShouldDisableGamepad())
				{
					Current.GamepadInput = false;
				}
				Current.ApplyGraphicsOptions();
				Current.ApplyAudioOptions();
				Current.ApplyOtherOptions();
				Loaded = true;
				if (reloadCallback != null)
				{
					Action action = reloadCallback;
					reloadCallback = null;
					action();
				}
			});
		}
	}

	public void ApplyGraphicsOptions()
	{
		if (Application.isEditor)
		{
			QualitySettings.vSyncCount = 0;
		}
		else
		{
			QualitySettings.vSyncCount = (VSync ? 1 : 0);
		}
		QualitySettings.antiAliasing = AntiAliasing;
		if ((Screen.width != Width || Screen.height != Height || Screen.fullScreen != IsFullScreen) && (Application.platform == RuntimePlatform.WindowsPlayer || Application.platform == RuntimePlatform.OSXPlayer || Application.platform == RuntimePlatform.LinuxPlayer))
		{
			CoroutineScheduler.RunCoroutine(SetResolution());
		}
		ScreenFade.PostEffectsQuality = FXQuality;
		ScreenFade.AberrationEffectEnabled = AberrationEffect;
	}

	private IEnumerator SetResolution()
	{
		Screen.SetResolution(Width, Height, IsFullScreen);
		Canvas.ForceUpdateCanvases();
		yield return 0;
	}

	public void ApplyAudioOptions()
	{
		AudioManager.ApplySettings(sfxVolume, musicVolume, cutscenesVolume);
	}

	public void ApplyOtherOptions()
	{
		TextDatabase.Instance.ApplyLanguageChange(Language);
		if (GamepadInput)
		{
			InputManager.EnableGamepadControls();
		}
		else
		{
			InputManager.DisabledGamepadControl();
		}
		InputManager.VibrationEnabled = Vibration;
		CustomCursor.SetCustomCursor(UseCustomCursor);
	}

	public void Save(Action<StorageResults> callback = null)
	{
		SaveInternal(isRetry: false, callback);
	}

	private void SaveInternal(bool isRetry, Action<StorageResults> callback)
	{
		Save(isRetry, delegate(StorageResults result)
		{
			if (result != StorageResults.Success)
			{
				string id = ((Application.platform != RuntimePlatform.PS4 || result != StorageResults.FileCorrupted) ? "SaveErrorMessage" : "SaveErrorMessagePS4");
				ScreenFade.ShowFullScreenMessage(TextDatabase.GetLocalizedText(id), TextDatabase.GetLocalizedText("Retry"), TextDatabase.GetLocalizedText("ContinueWithoutSave"), delegate(int choice)
				{
					ScreenFade.HideFullScreenMessage(delegate
					{
						if (choice == 1)
						{
							SaveInternal(isRetry: true, callback);
						}
						else
						{
							ScreenFade.FadeIn();
							if (callback != null)
							{
								callback(result);
							}
						}
					});
				});
			}
			else
			{
				ScreenFade.FadeIn();
				if (callback != null)
				{
					callback(result);
				}
			}
		});
	}

	private void Save(bool isRetry, Action<StorageResults> callback = null)
	{
		try
		{
			MemoryStream memoryStream = new MemoryStream();
			StreamWriter textWriter = new StreamWriter(memoryStream, Encoding.Unicode);
			serializer.Serialize(textWriter, this);
			byte[] bytes = memoryStream.ToArray();
			GameStorageManager.SaveSettings(bytes, isRetry, callback);
		}
		catch (Exception ex)
		{
			Debug.Log("Error while saving the settings: " + ex.Message);
		}
	}

	private static void Load(Action<GameSettings, StorageResults> callback)
	{
		GameStorageManager.LoadSettings(delegate(byte[] bytes, StorageResults result)
		{
			Debug.Log("Error while loading the settings: " + result);
			if (bytes == null)
			{
				if (result == StorageResults.FileNotFound)
				{
					callback(null, result);
				}
				else
				{
					string message = ((result != StorageResults.FileCorrupted) ? TextDatabase.GetLocalizedText("LoadErrorMessage") : TextDatabase.GetLocalizedText("LoadErrorMessageCorrupt"));
					ScreenFade.ShowFullScreenMessage(message, TextDatabase.GetLocalizedText("Retry"), TextDatabase.GetLocalizedText("Continue"), delegate(int choice)
					{
						ScreenFade.HideFullScreenMessage(delegate
						{
							if (choice == 1)
							{
								Load(callback);
							}
							else
							{
								callback(null, result);
							}
						});
					});
				}
				return;
			}
			try
			{
				using StreamReader textReader = new StreamReader(new MemoryStream(bytes), Encoding.Unicode);
				GameSettings arg = serializer.Deserialize(textReader) as GameSettings;
				callback(arg, StorageResults.Success);
			}
			catch (Exception ex)
			{
				Debug.Log("Error while loading the settings: " + ex.Message);
				callback(null, StorageResults.OtherError);
			}
		});
	}

	private static bool ShouldDisableGamepad()
	{
		string[] commandLineArgs = Environment.GetCommandLineArgs();
		foreach (string text in commandLineArgs)
		{
			if (text.ToUpper() == "-DISABLEGAMEPAD")
			{
				Debug.Log("Disabling gamepad input from commandline");
				return true;
			}
		}
		return false;
	}
}

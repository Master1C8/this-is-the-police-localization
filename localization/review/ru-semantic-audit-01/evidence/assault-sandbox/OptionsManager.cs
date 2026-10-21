using UnityEngine;

public class OptionsManager : MonoBehaviour
{
	[SerializeField]
	private ScreenModeSelector ScreenMode;

	[SerializeField]
	private ResolutionSelector Resolution;

	[SerializeField]
	private OptionsList VSync;

	[SerializeField]
	private OptionsList AntiAliasing;

	[SerializeField]
	private OptionsList TextureQuality;

	[SerializeField]
	private OptionsList EffectsQuality;

	[SerializeField]
	private OptionsList AberrationEffect;

	[SerializeField]
	private OptionsList SFXVolume;

	[SerializeField]
	private OptionsList MusicVolume;

	[SerializeField]
	private OptionsList CutsceneVolume;

	[SerializeField]
	private OptionsList Language;

	[SerializeField]
	private OptionsList Gamepad;

	[SerializeField]
	private OptionsList Vibration;

	[SerializeField]
	private OptionsList Cursor;

	[SerializeField]
	private OptionsList GamepadSound;

	[SerializeField]
	private OptionsList SafeArea;

	public void ApplyGraphicsOptions()
	{
		if (!Application.isEditor && (Application.platform == RuntimePlatform.WindowsPlayer || Application.platform == RuntimePlatform.OSXPlayer || Application.platform == RuntimePlatform.LinuxPlayer))
		{
			GameSettings.Current.Width = Resolution.SelectedResolution.width;
			GameSettings.Current.Height = Resolution.SelectedResolution.height;
			GameSettings.Current.IsFullScreen = ScreenMode.SelectedFullScreenMode;
		}
		GameSettings.Current.VSync = VSync.CurrentIndex == 1;
		GameSettings.Current.AntiAliasing = GetAntialiasingValue(AntiAliasing.CurrentIndex);
		if (TextureQuality != null)
		{
			GameSettings.Current.TextureLOD = 1 - TextureQuality.CurrentIndex;
		}
		GameSettings.Current.FXQuality = EffectsQuality.CurrentIndex;
		GameSettings.Current.AberrationEffect = AberrationEffect.CurrentIndex == 1;
		GameSettings.Current.ApplyGraphicsOptions();
		SaveSettings();
	}

	public void ApplyAudioOptions()
	{
		GameSettings.Current.SFXVolume = (float)SFXVolume.CurrentIndex / 10f;
		GameSettings.Current.MusicVolume = (float)MusicVolume.CurrentIndex / 10f;
		GameSettings.Current.CutscenesVolume = (float)CutsceneVolume.CurrentIndex / 10f;
		GameSettings.Current.GamepadSound = GamepadSound.CurrentIndex == 1;
		GameSettings.Current.ApplyAudioOptions();
	}

	public void ApplyOtherOptions()
	{
		GameSettings.Current.Language = TextDatabase.Instance.Languages[Language.CurrentIndex];
		GameSettings.Current.Vibration = Vibration.CurrentIndex == 1;
		if (Gamepad != null)
		{
			GameSettings.Current.GamepadInput = Gamepad.CurrentIndex == 1;
		}
		if (Cursor != null)
		{
			GameSettings.Current.UseCustomCursor = Cursor.CurrentIndex == 1;
		}
		GameSettings.Current.SafeArea = (float)(SafeArea.CurrentIndex + 90) / 100f;
		GameSettings.Current.ApplyOtherOptions();
	}

	public void SaveSettings()
	{
		GameSettings.Current.Save();
	}

	public void InitializeSettings()
	{
		if (Application.platform == RuntimePlatform.WindowsPlayer || Application.platform == RuntimePlatform.OSXPlayer || Application.platform == RuntimePlatform.LinuxPlayer)
		{
			Resolution.InitializeResolutions();
			Resolution.SetResolution(GameSettings.Current.Width, GameSettings.Current.Height);
		}
		VSync.CurrentIndex = (GameSettings.Current.VSync ? 1 : 0);
		AntiAliasing.CurrentIndex = GetAntialiasingIndex(GameSettings.Current.AntiAliasing);
		if (TextureQuality != null)
		{
			TextureQuality.CurrentIndex = 1 - GameSettings.Current.TextureLOD;
		}
		EffectsQuality.CurrentIndex = GameSettings.Current.FXQuality;
		AberrationEffect.CurrentIndex = (GameSettings.Current.AberrationEffect ? 1 : 0);
		SFXVolume.CurrentIndex = (int)(GameSettings.Current.SFXVolume * 10f);
		MusicVolume.CurrentIndex = (int)(GameSettings.Current.MusicVolume * 10f);
		CutsceneVolume.CurrentIndex = (int)(GameSettings.Current.CutscenesVolume * 10f);
		Language.Clear();
		for (int i = 0; i < TextDatabase.Instance.Languages.Length; i++)
		{
			SystemLanguage language = TextDatabase.Instance.Languages[i];
			string localizedLanguageName = TextDatabase.GetLocalizedLanguageName(language);
			Language.AddItem(localizedLanguageName);
		}
		Language.CurrentIndex = TextDatabase.Instance.GetLanguageIndex(GameSettings.Current.Language);
		if (Gamepad != null)
		{
			Gamepad.CurrentIndex = (GameSettings.Current.GamepadInput ? 1 : 0);
		}
		if (Cursor != null)
		{
			Cursor.CurrentIndex = (GameSettings.Current.UseCustomCursor ? 1 : 0);
		}
		Vibration.CurrentIndex = (GameSettings.Current.Vibration ? 1 : 0);
		GamepadSound.CurrentIndex = (GameSettings.Current.GamepadSound ? 1 : 0);
		SafeArea.CurrentIndex = (int)(GameSettings.Current.SafeArea * 100f) - 90;
	}

	private int GetAntialiasingValue(int index)
	{
		return index switch
		{
			0 => 0, 
			1 => 2, 
			2 => 4, 
			3 => 8, 
			_ => 0, 
		};
	}

	private int GetAntialiasingIndex(int value)
	{
		return value switch
		{
			0 => 0, 
			2 => 1, 
			4 => 2, 
			8 => 3, 
			_ => 0, 
		};
	}
}

using System;
using SVGImporter;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameLevelManager
{
	public static void LoadLevel(string levelName, bool checkpoint, Action beforeLoadCallback = null)
	{
		if (checkpoint)
		{
			ScreenFade.FadeOut(delegate
			{
				if (MusicRoom.Instance != null)
				{
					MusicRoom.Instance.CloseAll();
				}
				SaveGame(isRetry: false, delegate
				{
					if (!GameManager.State.IsSandbox)
					{
						AchievementsManager.SetGameProgress((float)(GameManager.State.Day * 100) / 180f);
					}
					SVGAtlas.ClearAll();
					if (beforeLoadCallback != null)
					{
						beforeLoadCallback();
					}
					SceneManager.LoadScene(levelName);
					CustomCursor.FadeIn();
				});
			});
			return;
		}
		AsyncOperation async = SceneManager.LoadSceneAsync(levelName);
		async.allowSceneActivation = false;
		async.priority = 1;
		ScreenFade.FadeOut(delegate
		{
			if (MusicRoom.Instance != null)
			{
				MusicRoom.Instance.CloseAll();
			}
			if (beforeLoadCallback != null)
			{
				beforeLoadCallback();
			}
			async.allowSceneActivation = true;
			CustomCursor.FadeIn();
		});
	}

	private static void SaveGame(bool isRetry, Action callback)
	{
		ScreenFade.ShowSaveMessage();
		GameManager.SaveGame(isRetry, delegate(StorageResults result)
		{
			ScreenFade.HideSaveMessage();
			if (result == StorageResults.Success)
			{
				callback();
			}
			else
			{
				string id = ((Application.platform != RuntimePlatform.PS4) ? "SaveErrorMessage" : "SaveErrorMessagePS4");
				ScreenFade.ShowFullScreenMessage(TextDatabase.GetLocalizedText(id), TextDatabase.GetLocalizedText("Retry"), TextDatabase.GetLocalizedText("ContinueWithoutSave"), delegate(int choice)
				{
					ScreenFade.HideFullScreenMessage(delegate
					{
						if (choice == 1)
						{
							SaveGame(isRetry: true, callback);
						}
						else
						{
							callback();
						}
					});
				});
			}
		});
	}

	public static void LoadDay(int day)
	{
		if (day == 0 && GameManager.CanLoadCampaign)
		{
			day = GameManager.GameSave.LastDay.Day;
		}
		string levelName = "DayStart";
		if (day >= GameParametersDatabase.Instance.ComaStartDay && day < GameParametersDatabase.Instance.ComaEndDay - 1)
		{
			levelName = "WildCorruptionist";
		}
		if (day >= GameParametersDatabase.Instance.SecondBlackoutStartDay && day < GameParametersDatabase.Instance.SecondBlackoutEndDay - 1)
		{
			levelName = "DrBoyd";
		}
		LoadLevel(levelName, checkpoint: false, delegate
		{
			if (day < 0)
			{
				GameManager.NewGame();
			}
			else
			{
				GameManager.LoadGame(day);
			}
		});
	}
}

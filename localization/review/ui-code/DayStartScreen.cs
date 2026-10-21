using System;
using System.Collections;
using System.Collections.Generic;
using SVGImporter;
using TMPro;
using UnityEngine;

public class DayStartScreen : MonoBehaviour
{
	[SerializeField]
	private Transform OverlayCanvas;

	[SerializeField]
	private Animator CameraBlur;

	[SerializeField]
	private GameObject DayCounterRoot;

	[SerializeField]
	private TextMeshProUGUI DayCounterText;

	[SerializeField]
	private TextMeshProUGUI DayCounterDateText;

	[SerializeField]
	private NewspaperScreen NewspapersPrefab;

	[SerializeField]
	private GameObject BuyingGlassesPrefab;

	[SerializeField]
	private StartCarAnimation[] CarAnimationPrefabs;

	[SerializeField]
	private EndingVideo EndingVideoPrefab;

	[SerializeField]
	private GameOverWindow GameOverWindowPrefab;

	private static DayStartScreen instance;

	private NewspaperScreen newspapers;

	private static int IsBlurredHash = Animator.StringToHash("IsBlurred");

	private void Awake()
	{
		instance = this;
		GameManager.InitializeNewDay();
		CustomCursor.FadeOut();
		DayCounterRoot.SetActive(value: true);
		DayCounterText.text = TextDatabase.GetLocalizedText("Day") + " " + GameManager.State.Day;
		DayCounterDateText.text = GameUtilities.DateToStringLong(GameManager.State.Date);
	}

	private IEnumerator Start()
	{
		yield return new WaitForSeconds(2f);
		ScreenFade.FadeOut(delegate
		{
			if (GameManager.State.IsSandbox)
			{
				GoToWorkInternal();
			}
			else
			{
				CustomCursor.FadeIn();
				DayCounterRoot.SetActive(value: false);
				if (!PlaySceneAfterDayCounter())
				{
					ScreenFade.FadeIn();
					if (GameManager.State.Day == GameParametersDatabase.Instance.ShoppingDay)
					{
						InitializeBuyingGlasses();
					}
					else
					{
						InitializeNewspapers();
					}
				}
			}
		});
	}

	private void InitializeNewspapers()
	{
		newspapers = UnityEngine.Object.Instantiate(NewspapersPrefab);
		PutOnMainCanvas(newspapers.transform);
	}

	private void InitializeBuyingGlasses()
	{
		GameObject gameObject = UnityEngine.Object.Instantiate(BuyingGlassesPrefab);
		PutOnMainCanvas(gameObject.transform);
	}

	private void OnDestroy()
	{
		instance = null;
	}

	private void PutOnMainCanvas(Transform obj)
	{
		obj.gameObject.SetActive(value: true);
		obj.SetParent(base.transform);
		obj.SetAsFirstSibling();
		obj.localScale = Vector3.one;
		obj.GetComponent<RectTransform>().sizeDelta = Vector3.zero;
	}

	public static void SetBlur(bool isBlurred)
	{
		if (instance == null)
		{
			Debug.LogError("DayStartScreen not initialized yet.");
		}
		else if (isBlurred)
		{
			instance.CameraBlur.SetBool(IsBlurredHash, GameSettings.Current.FXQuality >= 1);
		}
		else
		{
			instance.CameraBlur.SetBool(IsBlurredHash, value: false);
		}
	}

	public static void PutOnOverlayCanvas(Transform obj, bool fitToScreen)
	{
		if (instance == null)
		{
			Debug.LogError("DayStartScreen not initialized yet.");
			return;
		}
		obj.SetParent(instance.OverlayCanvas);
		obj.localScale = Vector3.one;
		obj.localPosition = Vector3.zero;
		if (fitToScreen)
		{
			obj.GetComponent<RectTransform>().sizeDelta = Vector2.zero;
		}
	}

	public static void GoToWork()
	{
		if (instance == null)
		{
			Debug.LogError("DayStartScreen not initialized yet.");
		}
		else
		{
			instance.GoToWorkInternal();
		}
	}

	private void GoToWorkInternal()
	{
		if (!GameManager.State.Mafia.IsEliminated && GameManager.State.Mafia.MafiaWantsToKillJack)
		{
			string sceneId;
			if (GameManager.State.Mafia.IsNewMafia)
			{
				sceneId = ((GameManager.State.Day >= GameParametersDatabase.Instance.ComaEndDay) ? "SVARGASNEW" : "SVARGAS");
			}
			else
			{
				sceneId = ((GameManager.State.Day >= GameParametersDatabase.Instance.ComaEndDay) ? "SSANDSNEW" : "SSANDS");
			}
			ScreenFade.FadeOut(delegate
			{
				if (newspapers != null)
				{
					newspapers.gameObject.SetActive(value: false);
				}
				StoryScenePlayer.PlayScene(sceneId, delegate
				{
					GameOverWindow gameOverWindow = UnityEngine.Object.Instantiate(GameOverWindowPrefab);
					PutOnOverlayCanvas(gameOverWindow.transform, fitToScreen: true);
					gameOverWindow.Show(TextDatabase.GetLocalizedText("GameOverDeathMessage"), string.Empty);
				});
			});
			MyAnalytics.CustomEvent("JackDied", new Dictionary<string, object>
			{
				{ "count", 1 },
				{
					"vargas",
					GameManager.State.Mafia.IsNewMafia
				}
			});
		}
		else
		{
			PlaySceneBeforeCarVideo(PlayCarVideoAndGoToWork);
		}
	}

	public static void ShowEnding()
	{
		if (instance == null)
		{
			Debug.LogError("DayStartScreen not initialized yet.");
			return;
		}
		ScreenFade.FadeOut(delegate
		{
			if (instance.newspapers != null)
			{
				instance.newspapers.gameObject.SetActive(value: false);
			}
		});
		StoryScenePlayer.PlayScene("S45", delegate
		{
			EndingVideo endingVideo = UnityEngine.Object.Instantiate(instance.EndingVideoPrefab);
			endingVideo.transform.SetParent(instance.transform.root);
			endingVideo.transform.localScale = Vector3.one;
			ScreenFade.FadeIn();
			endingVideo.Play(delegate
			{
				GameLevelManager.LoadLevel("MainMenu", checkpoint: false);
			});
		});
	}

	private void PlayCarVideoAndGoToWork()
	{
		SVGAtlas.ClearCache();
		if (newspapers != null)
		{
			newspapers.gameObject.SetActive(value: false);
		}
		StartCarAnimation original = CarAnimationPrefabs[0];
		if (GameManager.State.IsSandbox)
		{
			original = CarAnimationPrefabs[1];
		}
		else
		{
			if (GameManager.State.Day >= GameParametersDatabase.Instance.ComaEndDay)
			{
				original = CarAnimationPrefabs[1];
			}
			if (GameManager.State.IsSnowing)
			{
				original = CarAnimationPrefabs[2];
			}
			if (GameManager.State.Day == GameParametersDatabase.Instance.SecondBlackoutEndDay + 2)
			{
				original = CarAnimationPrefabs[3];
			}
		}
		StartCarAnimation startCarAnimation = UnityEngine.Object.Instantiate(original);
		startCarAnimation.transform.SetParent(base.transform);
		ScreenFade.FadeIn();
		CustomCursor.FadeOut();
		startCarAnimation.Play(delegate
		{
			PlaySceneAfterCarVideo(LoadLevel);
		});
	}

	private bool PlaySceneAfterDayCounter()
	{
		if (GameManager.State.Day == GameParametersDatabase.Instance.ComaEndDay)
		{
			StoryScenePlayer.PlayScene("S16", delegate
			{
				GameLevelManager.LoadLevel("DayStart", checkpoint: true);
			});
			return true;
		}
		if (GameManager.State.Day == GameParametersDatabase.Instance.ComaEndDay + 1)
		{
			StoryScenePlayer.PlayScene("S17", delegate
			{
				GameLevelManager.LoadLevel("DayStart", checkpoint: true);
			});
			return true;
		}
		if (GameManager.State.Day == GameParametersDatabase.Instance.ShoppingDay + 1)
		{
			StoryScenePlayer.PlayScene("S18", delegate
			{
				LoadLevel();
			});
			return true;
		}
		if (GameManager.State.Day == GameParametersDatabase.Instance.SerialKillerStartDay)
		{
			StoryScenePlayer.PlayScene("S23", delegate
			{
				LoadLevel();
			});
			return true;
		}
		if (GameManager.State.Day == GameParametersDatabase.Instance.SecondBlackoutEndDay)
		{
			StoryScenePlayer.PlayScene("S37", delegate
			{
				GameLevelManager.LoadLevel("DayStart", checkpoint: true);
			});
			return true;
		}
		if (GameManager.State.Day == GameParametersDatabase.Instance.SecondBlackoutEndDay + 1)
		{
			StoryScenePlayer.PlayScene("S38", delegate
			{
				AchievementsManager.UnlockAchievement(Achievements.WhaleboatOnWater);
				GameLevelManager.LoadLevel("DayStart", checkpoint: true);
			});
			return true;
		}
		return false;
	}

	private void PlaySceneBeforeCarVideo(Action callback)
	{
		if (GameManager.State.IsSandbox)
		{
			callback();
		}
		else if (GameManager.State.Day == 4)
		{
			StoryScenePlayer.PlayScene("S04", delegate
			{
				callback();
			});
		}
		else if (GameManager.State.Day == 5)
		{
			StoryScenePlayer.PlayScene("S05", delegate(int result)
			{
				if (result == 1)
				{
					StoryScenePlayer.PlayScene("S05-1", delegate
					{
						GameManager.State.Mafia.OnJackAcceptedToWorkForMafia(accept: true);
						callback();
					});
				}
				else
				{
					StoryScenePlayer.PlayScene("S05-2", delegate
					{
						GameManager.State.Mafia.OnJackAcceptedToWorkForMafia(accept: false);
						callback();
					});
				}
			});
		}
		else if (GameManager.State.Day == 70)
		{
			StoryScenePlayer.PlayScene("S27", delegate
			{
				callback();
			});
		}
		else if (GameManager.State.Day == GameParametersDatabase.Instance.MafiaWarsStartDay - 1)
		{
			StoryScenePlayer.PlayScene("S10", delegate(int result)
			{
				if (result == 1)
				{
					GameManager.State.Mafia.Wars.SupportingNewMafia = true;
				}
				else
				{
					GameManager.State.Mafia.Wars.SupportingNewMafia = false;
				}
				StoryScenePlayer.PlayScene("S10E", delegate
				{
					LoadLevel();
				});
			});
		}
		else
		{
			callback();
		}
	}

	private void PlaySceneAfterCarVideo(Action callback)
	{
		if (GameManager.State.IsSandbox)
		{
			callback();
		}
		else if (GameManager.State.Day == 1)
		{
			StoryScenePlayer.PlayScene("S01", delegate
			{
				callback();
			});
		}
		else if (GameManager.State.Day == 7)
		{
			StoryScenePlayer.PlayScene("S08", delegate
			{
				callback();
			});
		}
		else if (GameManager.State.Day == 81)
		{
			StoryScenePlayer.PlayScene("S30", delegate
			{
				callback();
			});
		}
		else if (GameManager.State.Day == 179)
		{
			StoryScenePlayer.PlayScene("S44", delegate
			{
				callback();
			});
		}
		else
		{
			callback();
		}
	}

	private static void LoadLevel()
	{
		string levelName = "ShiftStart";
		if (GameManager.State.Day == GameParametersDatabase.Instance.PsychoTestDay && !GameManager.State.IsSandbox)
		{
			levelName = "PsychoTest";
		}
		else if (GameManager.State.PressConference.HasPressConference && !GameManager.State.IsSandbox)
		{
			levelName = "PressConference";
		}
		else if (GameManager.State.SpecialEvents.HasHearing)
		{
			levelName = "Hearing";
		}
		else if (GameManager.State.Day == GameParametersDatabase.Instance.NumDays - 1 && !GameManager.State.IsSandbox)
		{
			levelName = "MapLastDay";
		}
		GameLevelManager.LoadLevel(levelName, checkpoint: false);
	}
}

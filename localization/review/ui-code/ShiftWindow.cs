using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ShiftWindow : BaseWindow
{
	[SerializeField]
	private bool IsShiftStart;

	[SerializeField]
	private TextMeshProUGUI Title;

	[SerializeField]
	private EmployeeCard CardTemplate;

	[SerializeField]
	private GameObject EmptyCellTemplate;

	[SerializeField]
	private Transform GridRoot;

	[SerializeField]
	private int NumCellsInARow = 8;

	[SerializeField]
	private Button StartButton;

	[SerializeField]
	private GenericTutorialWindow GenericTutorialWindow;

	[SerializeField]
	private GenericTutorialWindow PromotionTutorial;

	[SerializeField]
	private BaseWindow NewDeputyWindow;

	private bool startingTheDay;

	private bool endingTheDay;

	private Dictionary<string, EmployeeCard> cards = new Dictionary<string, EmployeeCard>();

	public void StartTheDay()
	{
		if (startingTheDay)
		{
			return;
		}
		startingTheDay = true;
		Close();
		DoStorySceneBeforeStartingTheDay(delegate
		{
			string empty = string.Empty;
			if (GameManager.State.Day <= 2 || GameManager.State.IsSandbox)
			{
				empty = "Map";
				Vinyl vinyl = ((!GameManager.State.IsSandbox) ? GameManager.State.Jack.UnlockedVinyls[UnityEngine.Random.Range(0, GameManager.State.Jack.UnlockedVinyls.Count)] : new Vinyl(VinylDatabase.Instance.Items[UnityEngine.Random.Range(0, VinylDatabase.Instance.Items.Length)]));
				MusicManager.Instance.PlayMusic(vinyl);
			}
			else
			{
				empty = "MusicRoom";
			}
			GameLevelManager.LoadLevel(empty, checkpoint: false);
		});
	}

	public void EndTheDay()
	{
		if (endingTheDay)
		{
			return;
		}
		endingTheDay = true;
		Close();
		MusicManager.Instance.StopMusic(3f);
		DoStorySceneAfterDismiss(delegate
		{
			if (GameManager.State.LabourUnion.IsPokerNight)
			{
				GameLevelManager.LoadLevel("Poker", checkpoint: false);
			}
			else if (GameManager.State.IsSandbox && GameManager.State.Sandbox.IsShootingNight)
			{
				GameLevelManager.LoadLevel("ShootingRange", checkpoint: false);
			}
			else
			{
				GameLevelManager.LoadLevel("DayStart", checkpoint: true);
			}
		});
	}

	private void Start()
	{
		StartButton.interactable = false;
		DoStartupStoryScene(delegate
		{
			StartCoroutine(DoShift());
		});
	}

	private IEnumerator DoShift()
	{
		yield return 0;
		Title.text = GameManager.State.Shift.GetText();
		if (!IsShiftStart)
		{
			GameManager.EndTheDay();
		}
		FillTheList();
		yield return new WaitForSeconds(1f);
		yield return new WaitUntil(() => WindowManager.TopMostWindow == this);
		DoTutorials(delegate
		{
			if (IsShiftStart)
			{
				if (GameManager.State.Day == GameParametersDatabase.Instance.NewDeputyStartingDay)
				{
					ShowNewDeputyMessage(delegate
					{
						DoShiftStart();
					});
				}
				else
				{
					DoShiftStart();
				}
			}
			else
			{
				DoShiftEnd();
			}
		});
	}

	private void ShowNewDeputyMessage(Action callback)
	{
		if (GameManager.State.IsSandbox)
		{
			callback();
			return;
		}
		NewDeputyWindow.Open();
		NewDeputyWindow.OnCloseEvent += delegate
		{
			callback();
		};
	}

	private void DoShiftStart()
	{
		ShowAbsentEmployeeMessage(GameManager.State.Employees.AbsentEmployees, 0, delegate
		{
			GameManager.State.InYourFaceMissions.ShowShiftMessage(delegate
			{
				List<Employee> list = GameManager.State.Employees.CurrentShift.FindAll((Employee e) => e.Energy <= GameParametersDatabase.Instance.EmployeeTiredExcuseEnergyLevel || e.IsDrunk || e.FamilyProblemSeverity > 0);
				ShowComplaintWindow(list, 0, delegate
				{
					DoLateTutorials(delegate
					{
						StartButton.interactable = true;
						if (GameManager.State.Day > 2 || GameManager.State.IsSandbox)
						{
							BadgesWindow.Show();
						}
					});
				});
			});
		});
	}

	private void DoShiftEnd()
	{
		List<Employee> list = GameManager.State.Employees.Employees.FindAll((Employee e) => e.IsDead && !e.IsFired && !e.IsUnderInvestigation && !e.IsDeclaredDead && e.DayDied == GameManager.State.Day);
		ShowDeadSoulMessages(list, 0, delegate
		{
			DoResignations(delegate
			{
				DoAtticusResignation(delegate
				{
					StartButton.interactable = true;
				});
			});
		});
	}

	private void DoStartupStoryScene(Action callback)
	{
		if (GameManager.State.IsSandbox)
		{
			callback();
		}
		else if (GameManager.State.Day == 2 && IsShiftStart)
		{
			StoryScenePlayer.PlayScene("S03-1", delegate
			{
				ScreenFade.FadeIn();
				callback();
			});
		}
		else if (GameManager.State.Day == 6 && IsShiftStart)
		{
			string sceneId = "S06";
			if (!GameManager.State.Mafia.JackAcceptedToWorkForMafia)
			{
				sceneId = "S07";
			}
			StoryScenePlayer.PlayScene(sceneId, delegate
			{
				ScreenFade.FadeIn();
				AchievementsManager.UnlockAchievement(Achievements.SeveredLeg);
				callback();
			});
		}
		else if (GameManager.State.Day == 62 && IsShiftStart)
		{
			StoryScenePlayer.PlayScene("S21", delegate
			{
				ScreenFade.FadeIn();
				callback();
			});
		}
		else if (GameManager.State.Day == 64 && IsShiftStart)
		{
			StoryScenePlayer.PlayScene("S22", delegate
			{
				ScreenFade.FadeIn();
				callback();
			});
		}
		else if (GameManager.State.Day == 84 && IsShiftStart)
		{
			StoryScenePlayer.PlayScene("S31", delegate
			{
				ScreenFade.FadeIn();
				callback();
			});
		}
		else if (GameManager.State.Day == GameParametersDatabase.Instance.SecondBlackoutEndDay + 2 && IsShiftStart)
		{
			StoryScenePlayer.PlayScene("S39", delegate
			{
				ScreenFade.FadeIn();
				callback();
			});
		}
		else if (GameManager.State.Day == 170 && IsShiftStart)
		{
			StoryScenePlayer.PlayScene("S43", delegate
			{
				ScreenFade.FadeIn();
				callback();
			});
		}
		else
		{
			callback();
		}
	}

	private void DoStorySceneBeforeStartingTheDay(Action callback)
	{
		if (GameManager.State.IsSandbox)
		{
			callback();
		}
		else if (GameManager.State.Day == 20)
		{
			StoryScenePlayer.PlayScene("S11", delegate
			{
				callback();
			});
		}
		else if (GameManager.State.Day == 29)
		{
			string sceneId = ((!GameManager.State.Mafia.Wars.NewMafiaWon) ? "S12" : "S13");
			StoryScenePlayer.PlayScene(sceneId, delegate
			{
				callback();
			});
		}
		else
		{
			callback();
		}
	}

	public static void DoStorySceneAfterDismiss(Action callback)
	{
		if (GameManager.State.IsSandbox)
		{
			callback();
		}
		else if (GameManager.State.Day == 2)
		{
			StoryScenePlayer.PlayScene("S03-2", delegate
			{
				callback();
			});
		}
		else if (GameManager.State.Day == 11)
		{
			StoryScenePlayer.PlayScene("S09", delegate
			{
				callback();
			});
		}
		else if (GameManager.State.Day == 29)
		{
			StoryScenePlayer.PlayScene("S14", delegate
			{
				callback();
			});
		}
		else if (GameManager.State.Day == GameParametersDatabase.Instance.ComaStartDay)
		{
			StoryScenePlayer.PlayScene("S15", delegate
			{
				GameLevelManager.LoadLevel("WildCorruptionist", checkpoint: true);
			});
		}
		else if (GameManager.State.Day == 59)
		{
			StoryScenePlayer.PlayScene("S19", delegate
			{
				callback();
			});
		}
		else if (GameManager.State.Day == 60)
		{
			StoryScenePlayer.PlayScene("S20", delegate
			{
				callback();
			});
		}
		else if (GameManager.State.Day == GameParametersDatabase.Instance.SerialKillerStartDay)
		{
			StoryScenePlayer.PlayScene("S24", delegate
			{
				callback();
			});
		}
		else if (GameManager.State.Day == 67)
		{
			StoryScenePlayer.PlayScene("S25", delegate
			{
				callback();
			});
		}
		else if (GameManager.State.Day == 68)
		{
			string sceneId = ((!GameManager.State.Mafia.IsNewMafia) ? "S26-1" : "S26-2");
			StoryScenePlayer.PlayScene(sceneId, delegate
			{
				callback();
			});
		}
		else if (GameManager.State.Day == 70)
		{
			StoryScenePlayer.PlayScene("S28", delegate
			{
				callback();
			});
		}
		else if (GameManager.State.Day == GameParametersDatabase.Instance.SerialKillerDeadline)
		{
			string sceneId2 = ((!GameManager.State.SerialKiller.IsCollaboaratingWithFeds && GameManager.State.SerialKiller.SuspectFound) ? "S29-1" : "S29-2");
			StoryScenePlayer.PlayScene(sceneId2, delegate
			{
				callback();
			});
		}
		else if (GameManager.State.Day == 89)
		{
			StoryScenePlayer.PlayScene("S32", delegate
			{
				callback();
			});
		}
		else if (GameManager.State.Day == 94)
		{
			StoryScenePlayer.PlayScene("S33", delegate
			{
				callback();
			});
		}
		else if (GameManager.State.Day == 99)
		{
			StoryScenePlayer.PlayScene("S34", delegate
			{
				callback();
			});
		}
		else if (GameManager.State.Day == GameParametersDatabase.Instance.SecondBlackoutStartDay)
		{
			StoryScenePlayer.PlayScene("S35-36", delegate
			{
				GameLevelManager.LoadLevel("DrBoyd", checkpoint: true);
			});
		}
		else if (GameManager.State.Day == 158)
		{
			if (GameManager.State.Mafia.IsEliminated)
			{
				StoryScenePlayer.PlayScene("S40-2", delegate
				{
					callback();
				});
				return;
			}
			StoryScenePlayer.PlayScene("S40-1", delegate
			{
				callback();
			});
			GameManager.State.Mafia.Eliminate();
		}
		else if (GameManager.State.Day == 163)
		{
			StoryScenePlayer.PlayScene("S41", delegate
			{
				callback();
			});
		}
		else if (GameManager.State.Day == 164)
		{
			StoryScenePlayer.PlayScene("S42", delegate(int result)
			{
				GameManager.State.Climax.ChooseSides(result == 1);
				callback();
			});
		}
		else
		{
			callback();
		}
	}

	private void DoTutorials(Action callback)
	{
		if (GameManager.State.IsSandbox)
		{
			callback();
			return;
		}
		if (GameManager.State.Day == 2 && IsShiftStart)
		{
			BaseWindowSingleton<TutorialStartWindow>.Instance.Show(callback);
			return;
		}
		if (!GameSettings.Current.Tutorial.IsEnabled)
		{
			callback();
			return;
		}
		if (GameManager.State.Day == 2 && !IsShiftStart)
		{
			ShowTutorialMessage("OvertimeTutorial", 1, callback);
			return;
		}
		if (GameManager.State.Day == 3 && IsShiftStart)
		{
			ShowTutorialMessage("DayOffTutorial", 1, callback);
			return;
		}
		if (GameManager.State.Day >= GameParametersDatabase.Instance.DeadSoulIntroductionDay && !IsShiftStart && !GameSettings.Current.Tutorial.ShownDeadSoul)
		{
			List<Employee> list = GameManager.State.Employees.Employees.FindAll((Employee e) => e.IsDead && !e.IsFired && !e.IsUnderInvestigation && !e.IsDeclaredDead && e.DayDied == GameManager.State.Day);
			if (list.Count > 0)
			{
				GameSettings.Current.Tutorial.ShownDeadSoul = true;
				GameSettings.Current.Save();
				ShowTutorialMessage("DeadSoulsTutorial", 1, callback);
				return;
			}
		}
		callback();
	}

	private void DoLateTutorials(Action callback)
	{
		if (GameManager.State.IsSandbox)
		{
			callback();
		}
		else if (!GameSettings.Current.Tutorial.IsEnabled)
		{
			callback();
		}
		else if (GameManager.State.Day == 3 && IsShiftStart)
		{
			PromotionTutorial.Show(callback);
		}
		else
		{
			callback();
		}
	}

	private void ShowAbsentEmployeeMessage(List<Employee> list, int index, Action callback)
	{
		if (GameManager.State.Day <= 2 || list.Count <= index)
		{
			callback();
			return;
		}
		Employee employee = list[index];
		BaseWindowSingleton<AbsentEmployeeWindow>.Instance.Show(employee, string.Format(TextDatabase.GetLocalizedText("EmployeeAbsentMessage"), employee.Surname), delegate
		{
			ShowAbsentEmployeeMessage(list, ++index, callback);
		});
	}

	private void ShowDeadSoulMessages(List<Employee> list, int index, Action callback)
	{
		if (list.Count <= index)
		{
			callback();
			return;
		}
		Employee cop = list[index];
		BaseWindowSingleton<DeadSoulMessageWindow>.Instance.Show(cop, delegate(bool declaredDead)
		{
			EmployeeCard value = null;
			if (cards.TryGetValue(cop.Id, out value))
			{
				if (declaredDead)
				{
					cards[cop.Id].GetComponent<Selectable>().interactable = false;
				}
				else
				{
					cards[cop.Id].ForceShowDeadSoul();
				}
			}
		}, delegate
		{
			ShowDeadSoulMessages(list, ++index, callback);
		});
	}

	private void ShowComplaintWindow(List<Employee> list, int index, Action callback)
	{
		if (GameManager.State.Day <= 2 || list.Count <= index)
		{
			callback();
			return;
		}
		Employee employee = list[index];
		BaseWindowSingleton<ComplaintWindow>.Instance.Show(employee, delegate(int result)
		{
			switch (result)
			{
			case 0:
				cards[employee.Id].GetComponent<ShiftEmployeeCard>().DisableCard();
				GameManager.State.Employees.SendHome(employee, comeToWorkTomorrow: false);
				break;
			case 1:
				cards[employee.Id].GetComponent<ShiftEmployeeCard>().DisableCard();
				GameManager.State.Employees.SendHome(employee, comeToWorkTomorrow: true);
				break;
			case 2:
				employee.DenyGoingHome();
				break;
			}
			ShowComplaintWindow(list, ++index, callback);
		});
	}

	public void FillTheList()
	{
		int num = 0;
		cards.Clear();
		for (int num2 = GameManager.State.Employees.CurrentShift.Count - 1; num2 >= 0; num2--)
		{
			Employee employee = GameManager.State.Employees.CurrentShift[num2];
			EmployeeCard component = UnityEngine.Object.Instantiate(CardTemplate.gameObject).GetComponent<EmployeeCard>();
			component.Initialize(employee);
			component.transform.SetParent(GridRoot);
			component.transform.localScale = Vector3.one;
			cards[employee.Id] = component;
			num++;
		}
		int num3 = 0;
		if (num % NumCellsInARow != 0)
		{
			num3 = NumCellsInARow - num % NumCellsInARow;
		}
		if (num + num <= NumCellsInARow * 2)
		{
			num3 = NumCellsInARow * 2 - num;
		}
		for (int i = 0; i < num3; i++)
		{
			GameObject gameObject = UnityEngine.Object.Instantiate(EmptyCellTemplate);
			gameObject.transform.SetParent(GridRoot);
			gameObject.transform.localScale = Vector3.one;
		}
	}

	private void DoResignations(Action callback)
	{
		if (GameManager.State.IsSandbox || GameManager.State.Day != GameParametersDatabase.Instance.PsychoTestResultDay || !GameManager.State.Jack.PsychoTestPassed)
		{
			callback();
			return;
		}
		Employee employee = null;
		employee = ((!GameManager.State.Jack.HasPsychoVinyl) ? GetBestMaleCop() : GetWorstFemaleCop());
		if (employee == null)
		{
			callback();
			return;
		}
		GameManager.State.Employees.FireLegally(employee);
		EmployeeCard value = null;
		if (cards.TryGetValue(employee.Id, out value))
		{
			value.GetComponent<Button>().interactable = false;
		}
		BaseWindowSingleton<AbsentEmployeeWindow>.Instance.Show(employee, TextDatabase.GetLocalizedText("PsychoTestResignationMessage"), callback);
	}

	private void DoAtticusResignation(Action callback)
	{
		if (GameManager.State.Atticus.FiredEmployees.Count == 0)
		{
			callback();
			return;
		}
		Employee employee = GameManager.State.Atticus.FiredEmployees[0];
		GameManager.State.Atticus.FiredEmployees.RemoveAt(0);
		GameManager.State.Employees.FireLegally(employee);
		EmployeeCard value = null;
		if (cards.TryGetValue(employee.Id, out value))
		{
			value.GetComponent<Button>().interactable = false;
		}
		BaseWindowSingleton<AbsentEmployeeWindow>.Instance.Show(employee, TextDatabase.GetLocalizedText("AtticusResignationMessage"), delegate
		{
			DoAtticusResignation(callback);
		});
	}

	private Employee GetWorstFemaleCop()
	{
		Employee employee = null;
		foreach (Employee employee2 in GameManager.State.Employees.Employees)
		{
			if (!employee2.IsDead && !employee2.IsFired && employee2.EverStartedTheDay && employee2.Gender != GenderTypes.Male && (employee == null || employee2.Professionalism < employee.Professionalism))
			{
				employee = employee2;
			}
		}
		return employee;
	}

	private Employee GetBestMaleCop()
	{
		Employee employee = null;
		foreach (Employee employee2 in GameManager.State.Employees.Employees)
		{
			if (!employee2.IsDead && !employee2.IsFired && employee2.EverStartedTheDay && employee2.Gender != GenderTypes.Female && (employee == null || employee2.Professionalism > employee.Professionalism))
			{
				employee = employee2;
			}
		}
		return employee;
	}

	private void ShowTutorialMessage(string prefix, int index, Action callback)
	{
		string localizedText = TextDatabase.GetLocalizedText(prefix + index + "Title");
		string localizedText2 = TextDatabase.GetLocalizedText(prefix + index);
		string localizedText3 = TextDatabase.GetLocalizedText("Proceed");
		GenericTutorialWindow.Show(localizedText, localizedText2, localizedText3, callback);
	}
}

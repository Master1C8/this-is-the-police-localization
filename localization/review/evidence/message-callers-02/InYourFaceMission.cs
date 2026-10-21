using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class InYourFaceMission
{
	private InYourFaceData data;

	private bool detectivesFuckedUp;

	private List<Employee> chosenCops;

	public string Id { get; set; }

	public string Title => TextDatabase.GetLocalizedText(Id + "_TITLE");

	public string Sender
	{
		get
		{
			if (Id == "INFACE007")
			{
				if (CopIds == null || CopIds.Count == 0)
				{
					return string.Empty;
				}
				return GameManager.State.Employees[CopIds[0]].FullName;
			}
			return TextDatabase.GetLocalizedText(Id + "_SENDER");
		}
	}

	public string Text => TextDatabase.GetLocalizedText(Id + "_TEXT");

	public string Result => TextDatabase.GetLocalizedText(Id + "_RESULT");

	public bool IsAccepted { get; set; }

	public int DayAccepted { get; set; }

	public Shifts ShiftAccepted => ShiftsExtension.GetShift(DayAccepted);

	public int BacklogMessageId { get; set; }

	public bool IsDone { get; set; }

	public List<string> CopIds { get; set; }

	public int MessageDay { get; set; }

	public List<string> ChosenCopIds { get; set; }

	public bool Initialize(InYourFaceData data)
	{
		Id = data.Id;
		this.data = data;
		if (Id == "INFACE007")
		{
			List<Employee> list = GameManager.State.Employees.FiredEmployees.FindAll((Employee e) => !e.IsDead);
			if (list.Count <= 0)
			{
				return false;
			}
			Employee randomItem = list.GetRandomItem();
			CopIds = new List<string>();
			CopIds.Add(randomItem.Id);
		}
		return true;
	}

	public void OnDeserialization()
	{
		data = InYourFaceDatabase.Instance[Id];
	}

	public void Show(Action acceptCallback)
	{
		if (data.HasOption)
		{
			string localizedText = TextDatabase.GetLocalizedText(Id + "_Yes");
			string localizedText2 = TextDatabase.GetLocalizedText(Id + "_No");
			BaseWindowSingleton<ConfirmationWithImageWindow>.Instance.Show(Title, Sender, Text, InYourFaceDatabase.GetImagePath(Id), data.Money, localizedText, localizedText2, delegate(bool accepted)
			{
				if (accepted)
				{
					Accept();
					acceptCallback();
				}
				else
				{
					Refuse();
				}
			});
		}
		else
		{
			BacklogMessageId = BaseWindowSingleton<GenericMessageWindow>.Instance.Show(Title, Sender, Text, InYourFaceDatabase.GetImagePath(Id), string.Empty, saveTobacklog: true, delegate
			{
				GameManager.State.Backlog.SetMessageProgress(BacklogMessageId, BacklogItemProgress.InProgress);
				Accept();
				acceptCallback();
			});
		}
	}

	public void InitialzieNewDay()
	{
		if (!IsAccepted || IsDone)
		{
			return;
		}
		if (CopIds != null && CopIds.Count > 0)
		{
			List<Employee> list = new List<Employee>();
			foreach (string copId in CopIds)
			{
				Employee employee = GameManager.State.Employees[copId];
				if (!employee.IsDead && !employee.IsFired && !employee.IsUnderInvestigation)
				{
					list.Add(employee);
				}
			}
			if (GameManager.State.Shift == ShiftAccepted)
			{
				DoCops(list);
				return;
			}
			List<Employee> list2 = list.FindAll((Employee c) => !c.IsWorkingToday && !c.WorksExtra);
			if (list2.Count < 2)
			{
				DoCops(list);
			}
			return;
		}
		if (ChosenCopIds != null && ChosenCopIds.Count > 0)
		{
			if (GameManager.State.Day < MessageDay + 5)
			{
				foreach (string chosenCopId in ChosenCopIds)
				{
					Employee employee2 = GameManager.State.Employees[chosenCopId];
					if (employee2.IsWorkingToday)
					{
						GameManager.State.Employees.SendHome(employee2, comeToWorkTomorrow: false);
					}
				}
			}
			else
			{
				IsDone = true;
			}
		}
		if (Id == "INFACE006")
		{
			if (GameManager.State.Day == DayAccepted + 2)
			{
				detectivesFuckedUp = UnityEngine.Random.Range(0, 100) < 50;
				RemoveDetectives();
			}
			if (GameManager.State.Day == DayAccepted + 7)
			{
				RemoveDetectives();
				IsDone = true;
			}
		}
	}

	private void RemoveDetectives()
	{
		GameManager.State.Employees.FireInstantly(GameParametersDatabase.Instance.InYourFaceDetectiveId1);
		GameManager.State.Employees.FireInstantly(GameParametersDatabase.Instance.InYourFaceDetectiveId2);
	}

	public void StartTheDay()
	{
		if (!IsAccepted || IsDone)
		{
			return;
		}
		if (Id == "INFACE003")
		{
			List<Employee> list = GameManager.State.Employees.DeadEmployees.FindAll((Employee c) => c.DayDied >= DayAccepted && c.DayDied <= DayAccepted + 2);
			List<Employee> list2 = list.FindAll((Employee c) => c.Gender == GenderTypes.Male);
			List<Employee> list3 = list.FindAll((Employee c) => c.Gender == GenderTypes.Female);
			if (list2.Count >= 2 || list3.Count >= 2)
			{
				IsDone = true;
				MessageList.Instance.AddNewMessage(Title, Sender, GiveReward);
				GameManager.State.Backlog.SetMessageProgress(BacklogMessageId, BacklogItemProgress.Success);
			}
			else if (GameManager.State.Day >= DayAccepted + 3)
			{
				GameManager.State.Backlog.SetMessageProgress(BacklogMessageId, BacklogItemProgress.Fail);
				IsDone = true;
			}
		}
		if (Id == "INFACE004")
		{
			IsDone = true;
			DayManager.Instance.ScheduleAction(GameUtilities.DataTimeToGameTime(12f), delegate
			{
				GameManager.State.BadGasoline = true;
				BaseWindowSingleton<GenericMessageWindow>.Instance.Show(Title, string.Empty, Result, "Messages/Bad Gasoline", string.Empty, saveTobacklog: true, null);
			});
		}
		if (Id == "INFACE006" && detectivesFuckedUp)
		{
			IsDone = true;
			string from = TextDatabase.GetLocalizedText("DeputyName");
			string id = ((UnityEngine.Random.Range(0, 100) >= 50) ? GameParametersDatabase.Instance.InYourFaceDetectiveId2 : GameParametersDatabase.Instance.InYourFaceDetectiveId1);
			Employee employee = GameManager.State.Employees[id];
			string message = string.Format(Result, employee.FullName);
			DayManager.Instance.DoActionWhenStartingDay(delegate(Action callback)
			{
				BaseWindowSingleton<GenericMessageWindow>.Instance.Show(Title, from, message, "InYourFace/INFACE006_FAIL", string.Empty, saveTobacklog: true, callback);
			});
		}
		if (!(Id == "INFACE008"))
		{
			return;
		}
		string message2 = TextDatabase.GetLocalizedText("INFACE008_CopSelect");
		string customYes = TextDatabase.GetLocalizedText("INFACE008_CopSelect_Yes");
		string customNo = TextDatabase.GetLocalizedText("INFACE008_CopSelect_No");
		DayManager.Instance.DoActionWhenStartingDay(delegate
		{
			BaseWindowSingleton<ConfirmationWithImageWindow>.Instance.Show(Title, Sender, Text, InYourFaceDatabase.GetImagePath(Id), data.Money, customYes, customNo, delegate(bool accepted)
			{
				IsDone = true;
				if (accepted)
				{
					BaseWindowSingleton<CopSelectionWindow>.Instance.Show(Title, message2, 3, currentShift: true, (Employee e) => e.TravelTimer == 0f && !e.IsFired && !e.IsDead, delegate(List<Employee> list4)
					{
						if (list4.Count > 0)
						{
							List<string> list5 = new List<string>();
							foreach (Employee item in list4)
							{
								list5.Add(item.Id);
							}
							if (UnityEngine.Random.Range(0, 100) < 50)
							{
								foreach (Employee item2 in list4)
								{
									item2.Professionalism *= 3;
								}
								BaseWindowSingleton<GenericMessageWindow>.Instance.Show(Title, string.Empty, Result, list5, InYourFaceDatabase.GetImagePath(Id), string.Empty, saveTobacklog: false, null);
							}
							else
							{
								foreach (Employee item3 in list4)
								{
									item3.Professionalism = 5;
								}
								string localizedText = TextDatabase.GetLocalizedText("INFACE008_Failure");
								BaseWindowSingleton<GenericMessageWindow>.Instance.Show(Title, string.Empty, localizedText, list5, InYourFaceDatabase.GetImagePath(Id), string.Empty, saveTobacklog: false, null);
							}
							MapCardList.Instance.SortCards();
						}
					});
				}
			});
		});
	}

	public void ShowShiftMessage(Action callback)
	{
		if (chosenCops == null)
		{
			callback();
			return;
		}
		string message = string.Format(Result, "<b>" + chosenCops[0].Surname + "</b>", "<b>" + chosenCops[1].Surname + "</b>");
		BaseWindowSingleton<AbsentEmployeeWindow>.Instance.Show(chosenCops, message, callback);
		chosenCops = null;
		MessageDay = GameManager.State.Day;
	}

	private void Accept()
	{
		IsAccepted = true;
		DayAccepted = GameManager.State.Day;
		if (data.Money > 0)
		{
			GameManager.State.Jack.Spend(data.Money);
		}
		switch (Id)
		{
		case "INFACE001":
			GetCurrentShiftCops();
			break;
		case "INFACE002":
			GetCurrentShiftCops();
			GameManager.State.Employees.TeamLoyalty = GameParametersDatabase.Instance.MaxTL;
			break;
		case "INFACE003":
			break;
		case "INFACE004":
			GiveReward();
			break;
		case "INFACE005":
			GameManager.State.Employees.CopSlots += 3;
			GameManager.State.Employees.HireInstantly(GameParametersDatabase.Instance.InYourFaceCopId);
			IsDone = true;
			break;
		case "INFACE006":
			GameManager.State.Employees.DetectivesSlots += 2;
			GameManager.State.Employees.HireInstantly(GameParametersDatabase.Instance.InYourFaceDetectiveId1);
			GameManager.State.Employees.HireInstantly(GameParametersDatabase.Instance.InYourFaceDetectiveId2);
			break;
		case "INFACE007":
			BaseWindowSingleton<GenericMessageWindow>.Instance.Show(Title, Sender, Result, InYourFaceDatabase.GetImagePath(Id), string.Empty, saveTobacklog: false, delegate
			{
				Employee employee = GameManager.State.Employees.HireInstantly(CopIds[0]);
				employee.Professionalism = 5;
				employee.Alcoholism = 50f;
				employee.AlcoholismTendency = 50f;
				employee.CannotBeFiredOrKilled = true;
				IsDone = true;
			});
			break;
		}
	}

	private void Refuse()
	{
		switch (Id)
		{
		case "INFACE007":
		{
			string localizedText = TextDatabase.GetLocalizedText("INFACE007_Refuse");
			BaseWindowSingleton<GenericMessageWindow>.Instance.Show(Title, Sender, localizedText, InYourFaceDatabase.GetImagePath(Id), string.Empty, saveTobacklog: false, null);
			break;
		}
		}
	}

	private void GiveReward()
	{
		GameManager.State.Jack.Earn(data.Reward);
		string localizedText = TextDatabase.GetLocalizedText("SideQuestMoneyMessage");
		BaseWindowSingleton<MoneyRecievedWindow>.Instance.Show(Title, Sender, localizedText, InYourFaceDatabase.GetImagePath(Id), data.Reward, "Sounds/Illegal Money");
	}

	private void GetCurrentShiftCops()
	{
		CopIds = new List<string>();
		foreach (Employee item in GameManager.State.Employees.CurrentShift)
		{
			CopIds.Add(item.Id);
		}
	}

	private void DoCops(List<Employee> cops)
	{
		CopIds = null;
		chosenCops = cops.GetRandomItems(2);
		if (chosenCops.Count < 2)
		{
			foreach (Employee employee in GameManager.State.Employees.Employees)
			{
				if (!employee.IsDead && !employee.IsFired && !employee.IsUnderInvestigation && !chosenCops.Contains(employee))
				{
					chosenCops.Add(employee);
					if (chosenCops.Count == 2)
					{
						break;
					}
				}
			}
		}
		if (chosenCops.Count >= 2)
		{
			if (Id == "INFACE001")
			{
				GameManager.State.Employees.RageQuit(chosenCops[0]);
				GameManager.State.Employees.RageQuit(chosenCops[1]);
				IsDone = true;
			}
			else if (Id == "INFACE002")
			{
				ChosenCopIds = new List<string>();
				ChosenCopIds.Add(chosenCops[0].Id);
				ChosenCopIds.Add(chosenCops[1].Id);
				GameManager.State.Employees.SendHome(chosenCops[0], comeToWorkTomorrow: false);
				GameManager.State.Employees.SendHome(chosenCops[1], comeToWorkTomorrow: false);
			}
		}
	}
}

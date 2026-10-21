using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class LabourUnion
{
	public bool IsAvailable { get; set; }

	public bool RefusedQuest { get; set; }

	public bool PoliticalViewServiceBought { get; set; }

	public bool NoMunicipalServiceBought { get; set; }

	public bool FireIllegallyServiceBought { get; set; }

	public bool FiledAComplaint { get; set; }

	public bool IsComplaintSerious { get; set; }

	public int ComplaintDay { get; set; }

	public int ComplaintStep { get; set; }

	public bool IsInterrogationScheduled => ComplaintStep == 2;

	public int InterrogationDay { get; set; }

	public int HearingMessageBacklogId { get; set; }

	public bool KnowTheNames { get; set; }

	public List<string> WitnessIds { get; set; }

	public int LastIllegalActivityDay { get; set; }

	public bool HadRecentIllegalActivity => LastIllegalActivityDay > 0 && LastIllegalActivityDay > GameManager.State.Day - 15;

	public bool ProsecutorsThreatened { get; set; }

	public bool CanThreatenProsecutor => FiledAComplaint && IsInterrogationScheduled && !ProsecutorsThreatened;

	public bool SilenceBought { get; set; }

	public bool IsPokerNight { get; set; }

	public int PokerLimit { get; set; }

	public int NumIllegalActivities { get; set; }

	public LabourUnion()
	{
		WitnessIds = new List<string>();
	}

	public void StartTheDay()
	{
		ProcessMissions();
		ProcessComplaints();
		CheckForPoker();
	}

	public void ReportIllegalActivity()
	{
		LastIllegalActivityDay = GameManager.State.Day;
		NumIllegalActivities++;
	}

	public void FileAComplaint(bool isSerious)
	{
		ClearComplaints();
		FiledAComplaint = true;
		IsComplaintSerious = isSerious;
		ComplaintDay = GameManager.State.Day;
		InterrogationDay = ComplaintDay + 4;
		if (IsAvailable)
		{
			DayManager.Instance.DoActionWhenStartingDay(delegate(Action callback)
			{
				string localizedText = TextDatabase.GetLocalizedText("UnionComplaintTitle");
				string localizedText2 = TextDatabase.GetLocalizedText("LabourUnionChiefName");
				string localizedText3 = TextDatabase.GetLocalizedText("BlockComplaintMessage");
				BaseWindowSingleton<ConfirmationWithImageWindow>.Instance.Show(localizedText, localizedText2, localizedText3, "LabourUnion/Block Complaint", GameParametersDatabase.Instance.BlockComplaintPrice, null, null, delegate(bool result)
				{
					if (result)
					{
						GameManager.State.Jack.Spend(GameParametersDatabase.Instance.BlockComplaintPrice);
						ClearComplaints();
					}
					else
					{
						ShowComplaintMessage();
					}
					callback();
				});
			});
		}
		else
		{
			ShowComplaintMessage();
		}
	}

	public void ThreatenProsecutor()
	{
		ProsecutorsThreatened = true;
	}

	public void BuyWitnessSilence()
	{
		SilenceBought = true;
	}

	public bool ShouldGoToInterrogation(Employee employee)
	{
		return IsInterrogationScheduled && InterrogationDay == GameManager.State.Day && WitnessIds.Contains(employee.Id);
	}

	public bool CanBuySerive(LabourUnionServices service)
	{
		if (GameManager.State.Jack.Money < service.GetPrice())
		{
			return false;
		}
		return service switch
		{
			LabourUnionServices.PoliticalViews => !PoliticalViewServiceBought && GameManager.State.PoliticalStruggle, 
			LabourUnionServices.NoMunicipal => !NoMunicipalServiceBought, 
			LabourUnionServices.FireIllegally => !FireIllegallyServiceBought, 
			LabourUnionServices.HireSnitch => GameManager.State.Employees.Snitch.CanHireNewSnitch, 
			_ => throw new ApplicationException("Invalid service: " + service), 
		};
	}

	public void BuyService(LabourUnionServices service)
	{
		GameManager.State.Jack.Spend(service.GetPrice());
		switch (service)
		{
		case LabourUnionServices.PoliticalViews:
			PoliticalViewServiceBought = true;
			break;
		case LabourUnionServices.NoMunicipal:
			NoMunicipalServiceBought = true;
			break;
		case LabourUnionServices.FireIllegally:
			FireIllegallyServiceBought = true;
			break;
		default:
			throw new ApplicationException("Invalid service: " + service);
		}
	}

	public void HireAsSnitch(Employee employee)
	{
		GameManager.State.Jack.Spend(LabourUnionServices.HireSnitch.GetPrice());
		GameManager.State.Employees.Snitch.HireAsSnitch(employee);
	}

	public void ClearComplaints()
	{
		FiledAComplaint = false;
		IsComplaintSerious = false;
		ComplaintDay = 0;
		InterrogationDay = 0;
		WitnessIds.Clear();
		KnowTheNames = false;
		ComplaintStep = 0;
		ProsecutorsThreatened = false;
		SilenceBought = false;
	}

	private void ProcessMissions()
	{
		if (GameManager.State.IsSandbox || RefusedQuest || GameManager.State.Day < GameParametersDatabase.Instance.LabourUnionTriggerDayStart)
		{
			return;
		}
		if (!IsAvailable && !RefusedQuest)
		{
			if (GameManager.State.Day > GameParametersDatabase.Instance.LabourUnionTriggerDayEnd)
			{
				RefusedQuest = true;
				return;
			}
			LabourUnionMission assignment = new LabourUnionMission(LabourUnionDatabase.Instance.Items[0], triggerMission: true);
			DayManager.Instance.AddAssignmentInstanly(assignment);
			DispatchWindowSingletone<LabourUnionMissionDispatchWindow>.PreloadWindow();
		}
		else
		{
			if (!IsAvailable)
			{
				return;
			}
			List<LabourUnionData> itemsForDay = LabourUnionDatabase.Instance.GetItemsForDay(GameManager.State.Day, GameManager.State.TimeOfDay.Hour);
			foreach (LabourUnionData item in itemsForDay)
			{
				LabourUnionMission assignment2 = new LabourUnionMission(item, triggerMission: false);
				DayManager.Instance.ScheduleAssignment(assignment2);
			}
			if (itemsForDay.Count > 0)
			{
				DispatchWindowSingletone<LabourUnionMissionDispatchWindow>.PreloadWindow();
			}
		}
	}

	private void ShowComplaintMessage()
	{
		string title = TextDatabase.GetLocalizedText("UnionComplaintTitle");
		string sender = TextDatabase.GetLocalizedText("LabourUnion");
		MessageList.Instance.AddNewMessage(title, sender, delegate
		{
			BaseWindowSingleton<GenericMessageWindow>.Instance.Show(title, sender, TextDatabase.GetLocalizedText("UnionComplaintMessage1"), "Messages/UnionComplaint1", null, saveTobacklog: false, null);
		});
	}

	private void ProcessComplaints()
	{
		if (!FiledAComplaint)
		{
			return;
		}
		string localizedText = TextDatabase.GetLocalizedText("UnionComplaintTitle");
		if (ComplaintStep == 0 && GameManager.State.Day >= ComplaintDay + 1)
		{
			ComplaintStep = 1;
			string sender = TextDatabase.GetLocalizedText("LabourUnion");
			MessageList.Instance.AddNewMessage(localizedText, sender, delegate
			{
				BaseWindowSingleton<GenericMessageWindow>.Instance.Show(TextDatabase.GetLocalizedText("UnionComplaintTitle"), sender, TextDatabase.GetLocalizedText("UnionComplaintMessage2"), "Messages/UnionComplaint2", null, saveTobacklog: false, null);
			});
		}
		if (ComplaintStep == 1 && GameManager.State.Day >= ComplaintDay + 2)
		{
			ComplaintStep = 2;
			SelectWitnesses();
			string sender2 = TextDatabase.GetLocalizedText("ProsecutorOffice");
			string message = string.Format(TextDatabase.GetLocalizedText("UnionComplaintMessage3"), GetInterrogationDate());
			if (GameManager.State.Employees.Snitch.HaveSnitch)
			{
				message = message + "\n\n" + GetSnitchMessage();
			}
			MessageList.Instance.AddNewMessage(localizedText, sender2, delegate
			{
				HearingMessageBacklogId = BaseWindowSingleton<GenericMessageWindow>.Instance.Show(TextDatabase.GetLocalizedText("UnionComplaintTitle"), sender2, message, "Messages/SpecialEvents/HearingReminder", "Sounds/Court Order", saveTobacklog: true, null);
				GameManager.State.Backlog.SetMessageProgress(HearingMessageBacklogId, BacklogItemProgress.InProgress);
			});
		}
		if (ComplaintStep == 2 && GameManager.State.Day >= InterrogationDay)
		{
			DoInterrogation();
		}
	}

	private void DoInterrogation()
	{
		if (ProsecutorsThreatened || SilenceBought || GotRidOfWitnesses())
		{
			GameManager.State.Backlog.SetMessageProgress(HearingMessageBacklogId, BacklogItemProgress.Success);
			ClearComplaints();
			return;
		}
		float time = 0f;
		if (GameManager.State.Day == InterrogationDay)
		{
			time = 15f;
		}
		ClearComplaints();
		MessageList.Instance.ScheduleNewMessage(TextDatabase.GetLocalizedText("UnionComplaintTitle"), TextDatabase.GetLocalizedText("ProsecutorOffice"), delegate
		{
			GameManager.State.Backlog.SetMessageProgress(HearingMessageBacklogId, BacklogItemProgress.Fail);
			GameManager.State.Jack.GiveWarning();
		}, null, time);
	}

	private bool GotRidOfWitnesses()
	{
		Employee employee = GameManager.State.Employees[WitnessIds[0]];
		Employee employee2 = GameManager.State.Employees[WitnessIds[1]];
		return employee.IsDead && employee2.IsDead;
	}

	private string GetInterrogationDate()
	{
		DateTime date = GameParametersDatabase.Instance.StartingDate.AddDays(InterrogationDay - 1);
		return GameUtilities.DateToStringShort(date);
	}

	private void SelectWitnesses()
	{
		Employee employee = null;
		Employee employee2 = null;
		for (int i = 0; i < GameManager.State.Employees.Count; i++)
		{
			Employee employee3 = GameManager.State.Employees[i];
			if (employee3.IsSnitch || employee3.IsDead || employee3.IsFired)
			{
				continue;
			}
			if (employee == null || employee3.CompareTo(employee) > 0)
			{
				if (employee != null && (employee2 == null || UnityEngine.Random.Range(0, GameManager.State.Employees.Count) <= 1))
				{
					employee2 = employee;
				}
				employee = employee3;
			}
			else if (employee2 == null || UnityEngine.Random.Range(0, GameManager.State.Employees.Count) <= 1)
			{
				employee2 = employee3;
			}
		}
		WitnessIds.Add(employee.Id);
		WitnessIds.Add(employee2.Id);
		KnowTheNames = GameManager.State.Employees.Snitch.HaveSnitch;
	}

	private string GetSnitchMessage()
	{
		string text = "<#2d4aa4>" + TextDatabase.GetLocalizedText("UnionComplaintSnitchMessage") + "</color>";
		string text2 = text;
		return text2 + "[" + WitnessIds[0] + "][" + WitnessIds[1] + "]";
	}

	private void CheckForPoker()
	{
		IsPokerNight = false;
		if (IsAvailable && !GameManager.State.IsSandbox && GameManager.State.Date.DayOfWeek == DayOfWeek.Saturday)
		{
			string localizedText = TextDatabase.GetLocalizedText("PokerMessageTitle");
			string localizedText2 = TextDatabase.GetLocalizedText("LabourUnionChiefName");
			MessageList.Instance.ScheduleNewMessage(localizedText, localizedText2, BaseWindowSingleton<PokerInvitationWindow>.Instance.Open, null, 15f);
		}
	}
}

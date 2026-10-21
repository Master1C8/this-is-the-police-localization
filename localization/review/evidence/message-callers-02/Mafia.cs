using System;
using System.Collections.Generic;
using System.Xml.Serialization;
using UnityEngine;

[Serializable]
public class Mafia
{
	private int loyalty = -1;

	public bool IsNewMafia => Wars.NewMafiaWon;

	public string OldMafiaFamilyName => TextDatabase.GetLocalizedText("OldMafiaFamilyName");

	public string OldMafiaBossName => TextDatabase.GetLocalizedText("OldMafiaBossName");

	public string NewMafiaFamilyName => TextDatabase.GetLocalizedText("NewMafiaFamilyName");

	public string NewMafiaBossName => TextDatabase.GetLocalizedText("NewMafiaBossName");

	public string BossName => (!IsNewMafia) ? OldMafiaBossName : NewMafiaBossName;

	public string FamilyName => (!IsNewMafia) ? OldMafiaFamilyName : NewMafiaFamilyName;

	public bool IsEliminated { get; set; }

	public int DayEliminated { get; set; }

	public int Loyalty
	{
		get
		{
			return loyalty;
		}
		set
		{
			if (loyalty == -1 || !GameManager.GameInitialized || GameManager.State.Day <= 1 || GameManager.State.Day >= GameParametersDatabase.Instance.LoyaltyChangeStartingDay)
			{
				loyalty = Mathf.Clamp(value, 0, GameParametersDatabase.Instance.MaxMafiaLoyalty);
			}
		}
	}

	public List<Loot> Loots { get; set; }

	public int LastDayOfLootSale { get; set; }

	public List<MafiaBoughtService> BoughtServices { get; set; }

	public List<MafiaAssignment> Assignments { get; set; }

	public bool MafiaIsDissatisfied { get; set; }

	public MafiaWars Wars { get; set; }

	[XmlIgnore]
	public bool MafiaWantsToKillJack { get; private set; }

	public bool GaveLastWarning { get; set; }

	public bool IsIntroduced => GameManager.State.IsSandbox || GameManager.State.Day >= GameParametersDatabase.Instance.MafiaIntroductionDay;

	public bool JackAcceptedToWorkForMafia { get; set; }

	public bool JackIsInvestigatingMafia
	{
		get
		{
			Gang gang = null;
			gang = ((!IsNewMafia) ? GameManager.State.Gangs[GangDatabase.Instance.SandsGangId] : GameManager.State.Gangs[GangDatabase.Instance.VargasGangId]);
			if (gang != null && !gang.IsFailed)
			{
				return true;
			}
			return false;
		}
	}

	public int InvestigationKillChance { get; set; }

	public bool ShownInvestigationWarning { get; set; }

	public int AssignmentsCompleted { get; set; }

	public Mafia()
	{
		Loyalty = GameParametersDatabase.Instance.InitialMafiaLoyalty;
		Loots = new List<Loot>();
		BoughtServices = new List<MafiaBoughtService>(3);
		Assignments = new List<MafiaAssignment>();
		Wars = new MafiaWars();
	}

	public void OnJackAcceptedToWorkForMafia(bool accept)
	{
		JackAcceptedToWorkForMafia = accept;
		if (!accept)
		{
			Loyalty = GameParametersDatabase.Instance.MafiaLoyaltyIfRefuse;
		}
	}

	public void GiveLootToSell(Loot loot)
	{
		Loots.Add(loot);
		Loyalty += GameParametersDatabase.Instance.MafiaLootSaleLoyaltyBonus;
		LastDayOfLootSale = GameManager.State.Day;
		GameManager.State.LabourUnion.ReportIllegalActivity();
	}

	public void OnDeserialization()
	{
		foreach (Loot loot in Loots)
		{
			loot.OnDeserialization();
		}
		foreach (MafiaAssignment assignment in Assignments)
		{
			assignment.OnDeserialization();
		}
	}

	public void InitializeNewDay()
	{
		if (IsEliminated)
		{
			return;
		}
		MafiaWantsToKillJack = false;
		if (Loyalty == 0)
		{
			if (IsNewMafia || GaveLastWarning)
			{
				MafiaWantsToKillJack = true;
			}
			else
			{
				GaveLastWarning = true;
				MafiaIsDissatisfied = false;
				Loyalty = GameParametersDatabase.Instance.MafiaDissatisfactionThreshold - 1;
			}
		}
		if (!GameManager.State.IsSandbox && Wars.WarsOngoing && Wars.ConsecutiveDaysLowerPointsForOldMafia >= 3)
		{
			MafiaWantsToKillJack = true;
		}
		if (Loyalty < GameParametersDatabase.Instance.MafiaSuspicionThreshold && JackIsInvestigatingMafia)
		{
			InvestigationKillChance += GameParametersDatabase.Instance.MafiaSuspicionKillChanceEachDay;
			if (UnityEngine.Random.Range(0, 100) <= InvestigationKillChance)
			{
				MafiaWantsToKillJack = true;
			}
		}
		Assignments.RemoveAll((MafiaAssignment ass) => ass.IsFromNewMafia != IsNewMafia);
	}

	public void StartTheDay()
	{
		if (IsEliminated)
		{
			return;
		}
		if (!GameManager.State.IsSandbox)
		{
			Wars.StartTheDay();
		}
		for (int i = 0; i < Loots.Count; i++)
		{
			Loot loot = Loots[i];
			if (GameManager.State.Day >= loot.DayFound + GameParametersDatabase.Instance.LootSaleDelayInDays)
			{
				MessageList.Instance.AddNewMessage(TextDatabase.GetLocalizedText("LootSoldMessageTitle"), TextDatabase.GetLocalizedText("LootSoldMessageText"), delegate
				{
					BaseWindowSingleton<LootSoldWindow>.Instance.Show(loot);
				});
				Loots.RemoveAt(i);
			}
		}
		if (LastDayOfLootSale > 0 && GameManager.State.Day >= LastDayOfLootSale + GameParametersDatabase.Instance.MafiaLootNoSaleCountDown)
		{
			Loyalty += GameParametersDatabase.Instance.MafiaLootNoSaleLoyaltyPenalty;
		}
		bool mafiaIsDissatisfied = MafiaIsDissatisfied;
		MafiaIsDissatisfied = Loyalty < GameParametersDatabase.Instance.MafiaDissatisfactionThreshold;
		if (!mafiaIsDissatisfied && MafiaIsDissatisfied)
		{
			ShowDissatisfactionMessage();
		}
		AddCrimeTraps();
		AddCrimeAssignments();
	}

	public void EndTheDay()
	{
		if (!GameManager.State.IsSandbox)
		{
			Wars.EndTheDay();
		}
	}

	public void Update(float deltaTime)
	{
		if (Assignments.Count == 0 || IsEliminated)
		{
			return;
		}
		for (int i = 0; i < Assignments.Count; i++)
		{
			MafiaAssignment mafiaAssignment = Assignments[i];
			if (mafiaAssignment.IsCrimeAssignment)
			{
				break;
			}
			if (mafiaAssignment.HasPastDealine())
			{
				FailAssignment(mafiaAssignment);
				break;
			}
		}
	}

	public bool CanBuyService(MafiaServices service)
	{
		if (GameManager.State.Jack.Money < service.GetPrice())
		{
			return false;
		}
		if (HasBoughtService(service))
		{
			return false;
		}
		if (service == MafiaServices.Threaten)
		{
			return GameManager.State.SpecialEvents.CanThreatenProsecutor || GameManager.State.LabourUnion.CanThreatenProsecutor;
		}
		return true;
	}

	public MafiaBoughtService BuyService(MafiaServices service)
	{
		GameManager.State.Jack.Spend(service.GetPrice());
		MafiaBoughtService mafiaBoughtService = new MafiaBoughtService(service);
		if (service == MafiaServices.Threaten)
		{
			if (GameManager.State.SpecialEvents.CanThreatenProsecutor)
			{
				GameManager.State.SpecialEvents.ThreatenProsecutor();
			}
			if (GameManager.State.LabourUnion.CanThreatenProsecutor)
			{
				GameManager.State.LabourUnion.ThreatenProsecutor();
			}
		}
		else
		{
			BoughtServices.Add(mafiaBoughtService);
		}
		return mafiaBoughtService;
	}

	public bool HasBoughtService(MafiaServices service)
	{
		if (IsEliminated)
		{
			return false;
		}
		for (int i = 0; i < BoughtServices.Count; i++)
		{
			if (BoughtServices[i].Service == service)
			{
				return true;
			}
		}
		return false;
	}

	public void OnCrimeFailedBecauseNoCopsArrived(Crime crime)
	{
		if (IsEliminated)
		{
			return;
		}
		for (int i = 0; i < Assignments.Count; i++)
		{
			MafiaAssignment mafiaAssignment = Assignments[i];
			if (mafiaAssignment.CrimeId == crime.Id)
			{
				SucceedAssignment(mafiaAssignment);
				break;
			}
		}
	}

	public void OnOfficersArrived(Crime crime)
	{
		if (IsEliminated)
		{
			return;
		}
		for (int i = 0; i < Assignments.Count; i++)
		{
			MafiaAssignment mafiaAssignment = Assignments[i];
			if (mafiaAssignment.CrimeId == crime.Id)
			{
				FailAssignment(mafiaAssignment);
				break;
			}
		}
	}

	public void OnInvestigationStarted(Investigation investigation)
	{
		if (!IsEliminated)
		{
			MafiaAssignment investigationAssignment = GetInvestigationAssignment(investigation, createIfNotFound: true);
			if (investigationAssignment != null)
			{
				AddInvestigationAssignment(investigationAssignment, investigation);
			}
		}
	}

	public void OnInvestigationArchived(Investigation investigation)
	{
		if (!IsEliminated)
		{
			MafiaAssignment investigationAssignment = GetInvestigationAssignment(investigation, createIfNotFound: false);
			if (investigationAssignment != null)
			{
				SucceedAssignment(investigationAssignment);
			}
		}
	}

	public void OnInvestigationFailed(Investigation investigation)
	{
		if (!IsEliminated)
		{
			MafiaAssignment investigationAssignment = GetInvestigationAssignment(investigation, createIfNotFound: false);
			if (investigationAssignment != null)
			{
				SucceedAssignment(investigationAssignment);
			}
		}
	}

	public void OnInvestigationCompleted(Investigation investigation)
	{
		if (!IsEliminated)
		{
			MafiaAssignment investigationAssignment = GetInvestigationAssignment(investigation, createIfNotFound: false);
			if (investigationAssignment != null)
			{
				FailAssignment(investigationAssignment);
			}
		}
	}

	public void OnInvestigationReopened(Investigation investigation)
	{
		MafiaAssignment investigationAssignment = GetInvestigationAssignment(investigation, createIfNotFound: false);
		if (investigationAssignment != null)
		{
			FailAssignment(investigationAssignment);
		}
	}

	public void Eliminate()
	{
		IsEliminated = true;
		DayEliminated = GameManager.State.Day;
		if (ClickableBuildingSingleton<MafiaBuildingOnMap>.Instance != null)
		{
			ClickableBuildingSingleton<MafiaBuildingOnMap>.Instance.Disable();
		}
	}

	private void AddCrimeTraps()
	{
		foreach (MafiaBoughtService boughtService in BoughtServices)
		{
			boughtService.Process();
		}
		BoughtServices.Clear();
	}

	private void AddCrimeAssignments()
	{
		if (GameManager.State.IsSandbox)
		{
			return;
		}
		foreach (MafiaAssignmentData item in MafiaAssignmentDatabase.Instance.GetItemsForDay(GameManager.State.Day))
		{
			if (IsAssignmentFromCurrentMafiaFamily(item))
			{
				MafiaAssignment mafiaAssignment = new MafiaAssignment();
				mafiaAssignment.Initialize(item, 0f);
				AddCrimeAssignment(mafiaAssignment);
			}
		}
	}

	private MafiaAssignment GetInvestigationAssignment(Investigation investigation, bool createIfNotFound)
	{
		foreach (MafiaAssignment assignment in Assignments)
		{
			if (assignment.InvestigationId == investigation.Id)
			{
				return assignment;
			}
		}
		if (createIfNotFound && !GameManager.State.IsSandbox)
		{
			MafiaAssignmentData investigationAssignment = MafiaAssignmentDatabase.Instance.GetInvestigationAssignment(investigation.Id);
			if (investigationAssignment != null && IsAssignmentFromCurrentMafiaFamily(investigationAssignment))
			{
				MafiaAssignment mafiaAssignment = new MafiaAssignment();
				mafiaAssignment.Initialize(investigationAssignment, 0f);
				return mafiaAssignment;
			}
		}
		return null;
	}

	public void AddCrimeAssignment(MafiaAssignment assignment)
	{
		if (assignment.ShouldShowUp)
		{
			MessageList.Instance.ScheduleNewMessage(TextDatabase.GetLocalizedText("MafiaAssignmentMessageTitle"), assignment.From, delegate
			{
				string localizedText = TextDatabase.GetLocalizedText("MafiaAssignmentTitle");
				string text = assignment.From;
				string imagePath = "Messages/MafiAssignment";
				string message = string.Format(TextDatabase.GetLocalizedText("MafiaCrimeAssignmentText"), "<b>" + assignment.LocationName + "</b>", "<b>" + assignment.CrimeTime + "</b>", "<b>" + TextFormatter.Money(assignment.Reward) + "</b>");
				int backlogMessageId = BaseWindowSingleton<GenericMessageWindow>.Instance.Show(localizedText, text, message, imagePath, null, saveTobacklog: true, null);
				assignment.SetBacklogMessageId(backlogMessageId);
			}, delegate
			{
				Assignments.Add(assignment);
			}, assignment.Time);
		}
	}

	public void AddInvestigationAssignment(MafiaAssignment assignment, Investigation investigation)
	{
		if (assignment.ShouldShowUp)
		{
			string timeString = GameManager.State.TimeOfDay.ToString("HH:mm");
			assignment.DeadlineDay = GameManager.State.Day + 1;
			assignment.DeadlineTime = GameManager.State.HoursPassed;
			Debug.Log(">>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>> Mafia assignment!!!");
			MessageList.Instance.AddNewMessage(TextDatabase.GetLocalizedText("MafiaAssignmentMessageTitle"), assignment.From, delegate
			{
				string localizedText = TextDatabase.GetLocalizedText("MafiaAssignmentTitle");
				string text = assignment.From;
				string imagePath = "Messages/MafiAssignment";
				string message = string.Format(TextDatabase.GetLocalizedText("MafiaInvestigationAssignmentText"), "<b>" + investigation.Title + "</b>", "<b>" + TextFormatter.Money(assignment.Reward) + "</b>", "<b>" + timeString + "</b>");
				int backlogMessageId = BaseWindowSingleton<GenericMessageWindow>.Instance.Show(localizedText, text, message, imagePath, null, saveTobacklog: true, null);
				Debug.Log(">>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>> Mafia assignment added!!!");
				Assignments.Add(assignment);
				assignment.SetBacklogMessageId(backlogMessageId);
			});
		}
	}

	private void SucceedAssignment(MafiaAssignment assignment)
	{
		AssignmentsCompleted++;
		assignment.Succeed();
		if (assignment.IsCrimeAssignment)
		{
			Assignments.Remove(assignment);
		}
		MessageList.Instance.AddNewMessage(TextDatabase.GetLocalizedText("MafiaAssignmentSuccessMessageTitle"), assignment.From, delegate
		{
			BaseWindowSingleton<MoneyRecievedWindow>.Instance.ShowAssignmentReward(assignment);
		});
	}

	private void FailAssignment(MafiaAssignment assignment)
	{
		assignment.Fail();
		Assignments.Remove(assignment);
		ShowAssignmentFailMessage(assignment);
	}

	private static void ShowAssignmentFailMessage(MafiaAssignment assignment)
	{
		MessageList.Instance.AddNewMessage(TextDatabase.GetLocalizedText("MafiaAssignmentFailedMessageTitle"), assignment.From, delegate
		{
			string localizedText = TextDatabase.GetLocalizedText("MafiaAssignmentFailedTitle");
			string text = assignment.From;
			string imagePath = "Messages/MafiaAssignmentFailed";
			string message = ((!assignment.IsCrimeAssignment) ? TextDatabase.GetLocalizedText("MafiaInvestigationAssignmentFailedText") : TextDatabase.GetLocalizedText("MafiaCrimeAssignmentFailedText"));
			BaseWindowSingleton<GenericMessageWindow>.Instance.Show(localizedText, text, message, imagePath, null, saveTobacklog: false, null);
		});
	}

	private void ShowDissatisfactionMessage()
	{
		string title = TextDatabase.GetLocalizedText("MafiaDissatisfiedTitle");
		MessageList.Instance.AddNewMessage(title, TextDatabase.GetLocalizedText("MafiaDissatisfiedMessage"), delegate
		{
			string imagePath = "Messages/MafiaDissatisfied";
			string localizedText = TextDatabase.GetLocalizedText("MafiaDissatisfiedText");
			BaseWindowSingleton<GenericMessageWindow>.Instance.Show(title, null, localizedText, imagePath, null, saveTobacklog: true, null);
		});
	}

	private bool IsAssignmentFromCurrentMafiaFamily(MafiaAssignmentData data)
	{
		if (GameManager.State.Day >= GameParametersDatabase.Instance.ComaEndDay)
		{
			return true;
		}
		return IsNewMafia == data.NewMafia;
	}
}

using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class SandboxGame
{
	private Dictionary<string, NameOverride> nameDic = new Dictionary<string, NameOverride>();

	private Dictionary<string, ProfessionalismOverride> profDic = new Dictionary<string, ProfessionalismOverride>();

	private List<Assignment> assignments = new List<Assignment>();

	private MafiaAssignment mafiaAssignment;

	public List<NameOverride> NameOverrides { get; set; }

	public List<ProfessionalismOverride> ProfessionalismOverrides { get; set; }

	public SandboxCiPGenerator CiPMissions { get; set; }

	public int NumRGIsInCurrentPeriod { get; set; }

	public SandboxMissionGenerator AtticusMissions { get; set; }

	public SandboxMissionGenerator ChurchMissions { get; set; }

	public SandboxMissionGenerator LabourUnionMissions { get; set; }

	public SandboxMissionGenerator SideQuestMissions { get; set; }

	public SandboxMissionGenerator CityHallSendCopMissions { get; set; }

	public SandboxMissionGenerator MafiaSendCopMissions { get; set; }

	public SandboxMissionGenerator MafiaWarsMissions { get; set; }

	public SandboxMissionGenerator SpecialEvents { get; set; }

	public SandboxMafiaAssignments MafiaAssignments { get; set; }

	public bool StartedFirstMafiaGang { get; set; }

	public bool StartedSecondMafiaGang { get; set; }

	public SandboxIYFMissions IYFMissions { get; set; }

	public bool IsShootingNight { get; set; }

	public int ShootingRound { get; set; }

	public SandboxGame()
	{
		NameOverrides = new List<NameOverride>();
		ProfessionalismOverrides = new List<ProfessionalismOverride>();
		CiPMissions = new SandboxCiPGenerator();
		AtticusMissions = new SandboxMissionGenerator(7, 1, 0);
		ChurchMissions = new SandboxMissionGenerator(7, 1, 0);
		LabourUnionMissions = new SandboxMissionGenerator(7, 1, 0);
		SideQuestMissions = new SandboxMissionGenerator(7, 1, 1);
		CityHallSendCopMissions = new SandboxMissionGenerator(7, 2, 2);
		MafiaSendCopMissions = new SandboxMissionGenerator(7, 2, 2);
		MafiaWarsMissions = new SandboxMissionGenerator(7, 2, 2);
		SpecialEvents = new SandboxMissionGenerator(25, 1, 0);
		MafiaAssignments = new SandboxMafiaAssignments();
		IYFMissions = new SandboxIYFMissions();
	}

	public NameOverride GetNameOverride(string employeeId)
	{
		if (nameDic == null || nameDic.Count != NameOverrides.Count)
		{
			foreach (NameOverride nameOverride in NameOverrides)
			{
				nameDic[nameOverride.Id] = nameOverride;
			}
		}
		NameOverride value = null;
		nameDic.TryGetValue(employeeId, out value);
		return value;
	}

	public int GetProfessionalismOverride(string id)
	{
		if (profDic == null || profDic.Count != ProfessionalismOverrides.Count)
		{
			foreach (ProfessionalismOverride professionalismOverride in ProfessionalismOverrides)
			{
				profDic[professionalismOverride.Id] = professionalismOverride;
			}
		}
		ProfessionalismOverride value = null;
		profDic.TryGetValue(id, out value);
		return value?.Professionalism ?? 0;
	}

	public void OnCandidatesRefreshed()
	{
		ProfessionalismOverrides.Clear();
		profDic.Clear();
		foreach (string candidate in GameManager.State.Employees.Candidates)
		{
			ProfessionalismOverride professionalismOverride = new ProfessionalismOverride();
			professionalismOverride.Id = candidate;
			professionalismOverride.Professionalism = GetRandomProfessionalism();
			ProfessionalismOverrides.Add(professionalismOverride);
		}
	}

	public void InitilizeNewGame()
	{
		InitializeEmployees();
		InitializeGenerators();
		IYFMissions.Initialize();
		GameManager.State.CityHall.LastRequestDay += 3;
	}

	public void OnDeserialization()
	{
		CiPMissions.OnDeserialization();
		InitializeGenerators();
	}

	public void InitializeNewDay()
	{
		CiPMissions.InitializeNewDay();
	}

	public void StartTheDay()
	{
		if (GameManager.State.Employees.NumCops > GameManager.State.Employees.CopSlots)
		{
			int diff = GameManager.State.Employees.NumCops - GameManager.State.Employees.CopSlots;
			DayManager.Instance.ScheduleAction(0f, delegate
			{
				BaseWindowSingleton<EmployeeSlotPenaltyWindow>.Instance.Show(diff, delegate
				{
					GameManager.State.Employees.CopSlots += diff;
				});
			});
		}
		if (GameManager.State.Day % GameParametersDatabase.Instance.SandboxJPIncreaseDays == 0)
		{
			DayManager.Instance.ScheduleAction(0f, delegate
			{
				BaseWindowSingleton<GenericMessageWindow>.Instance.Show(TextDatabase.GetLocalizedText("SandboxDifficultyTitle"), null, TextDatabase.GetLocalizedText("SandboxDifficultyMessage"), "Messages/SandboxIncreasedDifficulty", null, saveTobacklog: false, null);
			});
		}
		CheckForShootingRange();
	}

	public List<Assignment> GetTodayMissions()
	{
		assignments.Clear();
		CiPMissions.AddCrimes(assignments);
		AddAtticusMission();
		AddChurchMission();
		AddLabourUnionMission();
		AddSandboxSideQuests();
		AddMafiaInvestigations();
		AddRGInvestigations();
		AddCityHallSendCop();
		AddMafiaMissions();
		AddSpecialEvents();
		IYFMissions.AddMission();
		return assignments;
	}

	public void OnInvestigationStarted(Investigation investigation)
	{
		if (mafiaAssignment != null && mafiaAssignment.InvestigationId == investigation.Id)
		{
			GameManager.State.Mafia.AddInvestigationAssignment(mafiaAssignment, investigation);
		}
	}

	private static void InitializeEmployees()
	{
		GameManager.State.Employees.CopSlots = GameParametersDatabase.Instance.SandboxInitialCopSlots;
		GameManager.State.Employees.DetectivesSlots = GameParametersDatabase.Instance.SandboxInitialDetectiveSlots;
		List<EmployeeData> list = new List<EmployeeData>(EmployeeDatabase.Instance.Items);
		List<EmployeeData> list2 = list.FindAll((EmployeeData e) => e.Type == ResourceTypes.Officer);
		list2.Sort((EmployeeData a, EmployeeData b) => a.Professionalism - b.Professionalism);
		List<EmployeeData> list3 = list.FindAll((EmployeeData e) => e.Type == ResourceTypes.Detective);
		int numToHire = GameParametersDatabase.Instance.SandboxInitialCopSlots / 2;
		int numToHire2 = GameParametersDatabase.Instance.SandboxInitialDetectiveSlots / 2;
		HireEmployeesWithBudget(list2, Shifts.A, GameParametersDatabase.Instance.SandboxInitialCopsJPEachShift, numToHire, cops: true);
		HireEmployeesWithBudget(list3, Shifts.A, GameParametersDatabase.Instance.SandboxInitialDetectivesJPEachShift, numToHire2, cops: false);
		HireEmployeesWithBudget(list2, Shifts.B, GameParametersDatabase.Instance.SandboxInitialCopsJPEachShift, numToHire, cops: true);
		HireEmployeesWithBudget(list3, Shifts.B, GameParametersDatabase.Instance.SandboxInitialDetectivesJPEachShift, numToHire2, cops: false);
	}

	private static void Hire(Shifts shift, EmployeeData data)
	{
		Employee employee = new Employee();
		employee.Shift = shift;
		employee.Initialize(data.Id);
		employee.HireDay = 1;
		GameManager.State.Employees.Employees.Add(employee);
	}

	private void InitializeGenerators()
	{
		AtticusMissions.Initialize(AtticusDatabase.Instance.Items, 1, 1, (AtticusData item) => item.Day != 0);
		ChurchMissions.Initialize(ChurchDatabase.Instance.Items, 1, 1, (ChurchData item) => item.Day != 0);
		LabourUnionMissions.Initialize(LabourUnionDatabase.Instance.Items, 1, 1, (LabourUnionData item) => item.Day != 0);
		SideQuestMissions.Initialize(SideQuestDatabase.Instance.Items, 1, 3, (SideQuestData item) => item.Day != 0 && item.Id != GameParametersDatabase.Instance.SweetWarQuestId && item.Id != GameParametersDatabase.Instance.PaddyWagonSideQuest);
		CityHallSendCopMissions.Initialize(SendCopAssignmentDatabase.Instance.Items, 0, 6, (SendCopAssignmentData item) => item.From == SendCopAssignmentGivers.CityHall);
		MafiaSendCopMissions.Initialize(SendCopAssignmentDatabase.Instance.Items, 0, 10, (SendCopAssignmentData item) => item.From != SendCopAssignmentGivers.CityHall);
		MafiaWarsMissions.Initialize(MafiaWarsDatabase.Instance.Items, 0, 10, (MafiaWarsData item) => item.NewMafia == GameManager.State.Mafia.IsNewMafia);
		SpecialEvents.Initialize(SpecialEventDatabase.Instance.Items, 4, 1, (SpecialEventData item) => true);
	}

	private void AddAtticusMission()
	{
		string aMissionId = AtticusMissions.GetAMissionId();
		if (!string.IsNullOrEmpty(aMissionId))
		{
			AddRandomMission(new AtticusMission(AtticusDatabase.Instance[aMissionId], triggerMission: false));
		}
	}

	private void AddChurchMission()
	{
		string aMissionId = ChurchMissions.GetAMissionId();
		if (!string.IsNullOrEmpty(aMissionId))
		{
			AddRandomMission(new ChurchMission(ChurchDatabase.Instance[aMissionId], triggerMission: false));
		}
	}

	private void AddLabourUnionMission()
	{
		string aMissionId = LabourUnionMissions.GetAMissionId();
		if (!string.IsNullOrEmpty(aMissionId))
		{
			AddRandomMission(new LabourUnionMission(LabourUnionDatabase.Instance[aMissionId], triggerMission: false));
		}
	}

	private void AddSandboxSideQuests()
	{
		string aMissionId = SideQuestMissions.GetAMissionId();
		if (!string.IsNullOrEmpty(aMissionId))
		{
			AddRandomMission(new SideQuest(SideQuestDatabase.Instance[aMissionId]));
		}
	}

	private void AddMafiaInvestigations()
	{
		string text = null;
		if (GameManager.State.Day >= 8 && !StartedFirstMafiaGang)
		{
			StartedFirstMafiaGang = true;
			text = ((!GameManager.State.Mafia.IsNewMafia) ? GameParametersDatabase.Instance.SandsInvestigation : GameParametersDatabase.Instance.VargasInvestigation);
		}
		else if (GameManager.State.Mafia.IsEliminated && GameManager.State.Day >= GameManager.State.Mafia.DayEliminated + 7 && !StartedSecondMafiaGang)
		{
			StartedSecondMafiaGang = true;
			text = ((!GameManager.State.Mafia.IsNewMafia) ? GameParametersDatabase.Instance.VargasInvestigation : GameParametersDatabase.Instance.SandsInvestigation);
		}
		if (!string.IsNullOrEmpty(text))
		{
			StaticInvestigation staticInvestigation = new StaticInvestigation();
			staticInvestigation.Initialize(InvestigationDatabase.Instance[text]);
			staticInvestigation.Time = UnityEngine.Random.Range(0f, GameManager.State.DayLengthInHours - 4f);
			assignments.Add(staticInvestigation);
		}
	}

	private void AddRGInvestigations()
	{
		int day = GameManager.State.Day;
		int num = 2;
		if (day >= 43 && day < 100)
		{
			num = 3;
		}
		else if (day >= 100)
		{
			num = 3 + day / 100;
		}
		if (day % 7 == 1)
		{
			NumRGIsInCurrentPeriod = 0;
		}
		if (NumRGIsInCurrentPeriod < num && !((double)UnityEngine.Random.Range(0, 100) > (double)num / 7.0 * 200.0))
		{
			RGInvestigation rGInvestigation = new RGInvestigation();
			int num2 = (day - 1) / 7;
			int sequenceLength = UnityEngine.Random.Range(Mathf.Min(3 + num2, 7), Mathf.Min(4 + num2, 8) + 1);
			bool detectiveCanDie = UnityEngine.Random.Range(0, 100) < Mathf.Min(10 * (num2 + 1), 50);
			int num3 = 1;
			if (num2 > 0)
			{
				num3 = UnityEngine.Random.Range(1, 3);
			}
			int numSuspects = 1;
			if (num2 > 0)
			{
				numSuspects = Mathf.Min(UnityEngine.Random.Range(1, 3), num3);
			}
			rGInvestigation.Generate(RGIDatabase.Instance.Items[UnityEngine.Random.Range(0, RGIDatabase.Instance.Items.Length)].Id, sequenceLength, num3, numSuspects, detectiveCanDie);
			rGInvestigation.Time = UnityEngine.Random.Range(0f, GameManager.State.DayLengthInHours - 6f);
			assignments.Add(rGInvestigation);
			NumRGIsInCurrentPeriod++;
		}
	}

	private void AddRandomMission(TimedAssignment mission)
	{
		mission.Time = UnityEngine.Random.Range(0f, GameManager.State.DayLengthInHours - 1f);
		mission.RemainingTime = GetRandomDuration();
		assignments.Add(mission);
	}

	private void AddCityHallSendCop()
	{
		if (!GameManager.State.LabourUnion.NoMunicipalServiceBought)
		{
			string aMissionId = CityHallSendCopMissions.GetAMissionId();
			if (!string.IsNullOrEmpty(aMissionId))
			{
				SendCopAssignment sendCopAssignment = new SendCopAssignment(SendCopAssignmentDatabase.Instance[aMissionId]);
				sendCopAssignment.Time = UnityEngine.Random.Range(0f, GameManager.State.DayLengthInHours - 1f);
				assignments.Add(sendCopAssignment);
			}
		}
	}

	private void AddMafiaMissions()
	{
		if (!GameManager.State.Mafia.IsEliminated)
		{
			string aMissionId = MafiaSendCopMissions.GetAMissionId();
			if (!string.IsNullOrEmpty(aMissionId))
			{
				SendCopAssignment sendCopAssignment = new SendCopAssignment(SendCopAssignmentDatabase.Instance[aMissionId]);
				sendCopAssignment.Time = UnityEngine.Random.Range(0f, GameManager.State.DayLengthInHours - 1f);
				assignments.Add(sendCopAssignment);
			}
			string aMissionId2 = MafiaWarsMissions.GetAMissionId();
			if (!string.IsNullOrEmpty(aMissionId2))
			{
				AddRandomMission(new MafiaWarsAssignment(MafiaWarsDatabase.Instance[aMissionId2]));
			}
			mafiaAssignment = MafiaAssignments.GetAssignment(assignments);
			if (mafiaAssignment != null && !string.IsNullOrEmpty(mafiaAssignment.CrimeId))
			{
				GameManager.State.Mafia.AddCrimeAssignment(mafiaAssignment);
			}
		}
	}

	private void AddSpecialEvents()
	{
		if (GameManager.State.SpecialEvents.ScheduledHearings.Count <= 0)
		{
			string aMissionId = SpecialEvents.GetAMissionId();
			if (!string.IsNullOrEmpty(aMissionId))
			{
				GameManager.State.SpecialEvents.AddEvent(SpecialEventDatabase.Instance[aMissionId], GameManager.State.Day + 4);
			}
		}
	}

	private static float GetRandomDuration()
	{
		float num = UnityEngine.Random.Range(GameParametersDatabase.Instance.SandboxCallMinDuration, GameParametersDatabase.Instance.SandboxCallMaxDuration);
		return Mathf.RoundToInt(num / 5f) * 5;
	}

	private static void HireEmployeesWithBudget(List<EmployeeData> list, Shifts shift, int jp, int numToHire, bool cops)
	{
		if (cops)
		{
			EmployeeData employeeData = list.PopRandomItem(Mathf.FloorToInt((float)list.Count * 0.85f), Mathf.FloorToInt((float)list.Count * 0.95f));
			jp -= employeeData.Professionalism;
			numToHire--;
			Hire(shift, employeeData);
			EmployeeData employeeData2 = list.PopRandomItem(0, Mathf.FloorToInt((float)list.Count * 0.04f));
			jp -= employeeData2.Professionalism;
			numToHire--;
			Hire(shift, employeeData2);
		}
		int num = 0;
		while (jp > 0 && numToHire > 0 && num < 100)
		{
			num++;
			int num2 = jp / numToHire;
			EmployeeData employeeData3 = list.PopRandomItem();
			if (Mathf.Abs(num2 - employeeData3.Professionalism) > 50)
			{
				list.Add(employeeData3);
				continue;
			}
			numToHire--;
			jp -= employeeData3.Professionalism;
			Hire(shift, employeeData3);
		}
	}

	private void CheckForShootingRange()
	{
		ShootingRound++;
		IsShootingNight = false;
		if (GameManager.State.Date.DayOfWeek == DayOfWeek.Saturday)
		{
			string localizedText = TextDatabase.GetLocalizedText("SandboxShootingTitle");
			string localizedText2 = TextDatabase.GetLocalizedText("SandboxShootingSender");
			MessageList.Instance.ScheduleNewMessage(localizedText, localizedText2, BaseWindowSingleton<ShootingRangeInvitationWindow>.Instance.Open, null, 15f);
		}
	}

	private int GetRandomProfessionalism()
	{
		int num = Mathf.Clamp(GameManager.State.Employees.Candidates.RefreshCount, 1, 8);
		int num2 = 0;
		switch (num)
		{
		case 1:
			num2 = ((UnityEngine.Random.Range(0, 100) <= 5) ? UnityEngine.Random.Range(300, 1000) : UnityEngine.Random.Range(50, 300));
			break;
		case 8:
			num2 = ((UnityEngine.Random.Range(0, 100) <= 5) ? UnityEngine.Random.Range(1000, 1500) : UnityEngine.Random.Range(100, 1000));
			break;
		default:
		{
			int num3 = 300 + (num - 1) * 100;
			num2 = ((UnityEngine.Random.Range(0, 100) <= 5) ? UnityEngine.Random.Range(num3, 1000) : UnityEngine.Random.Range(100, num3));
			break;
		}
		}
		num2 = num2 / 5 * 5;
		if (num2 < 5)
		{
			num2 = 5;
		}
		return num2;
	}
}

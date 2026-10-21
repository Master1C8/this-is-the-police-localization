using System;
using System.Collections.Generic;
using SVGImporter;
using UnityEngine;

[Serializable]
public class SpecialAssignment
{
	private bool isDone;

	private SpecialAssignmentData data;

	private Employee cop;

	private Gang gang;

	public string Id { get; set; }

	public string Title => TextDatabase.GetLocalizedText(Id + "_TITLE");

	public string Message
	{
		get
		{
			string localizedText = TextDatabase.GetLocalizedText(Id + "_MESSAGE");
			string text = GameUtilities.DateToStringShort(GameParametersDatabase.Instance.StartingDate.AddDays(DayStarted + data.Deadline - 1));
			switch (data.Assignment)
			{
			case SpecialAssignmentTypes.TakeCareOfCop:
				if (cop.Gender == GenderTypes.Female)
				{
					localizedText = TextDatabase.GetLocalizedText(Id + "_MESSAGE_FEMALE");
				}
				return string.Format(localizedText, cop.FullName, text) + "[" + CopId + "]";
			case SpecialAssignmentTypes.HireAsianCops:
				return string.Format(localizedText, text);
			default:
				return localizedText;
			}
		}
	}

	public string Warning => TextDatabase.GetLocalizedText(Id + "_WARNING");

	public SVGAsset VectorImage => SpecialAssignmentDatabase.GetAssignmentVectorImage(data.Id);

	public int DayStarted { get; set; }

	public bool IsOverdue => GameManager.State.Day >= DayStarted + data.Deadline;

	public bool IsOverdueSoon => GameManager.State.Day == DayStarted + data.Deadline - 1;

	public bool IsDone
	{
		get
		{
			if (isDone)
			{
				return isDone;
			}
			isDone = HasMetDoneCondition();
			return isDone;
		}
	}

	public bool IsFailed => data.Assignment switch
	{
		SpecialAssignmentTypes.TakeCareOfCop => cop.IsFired || cop.IsDead || cop.IsUnderInvestigation, 
		SpecialAssignmentTypes.EliminateRedMask => gang.IsFailed, 
		_ => false, 
	};

	public string CopId { get; set; }

	public List<string> DetectiveIds { get; set; }

	public int NumSentToAcademy { get; set; }

	public int BacklogMessageId { get; set; }

	public void Initialize(SpecialAssignmentData data)
	{
		Id = data.Id;
		this.data = data;
		DayStarted = GameManager.State.Day;
		if (data.Assignment == SpecialAssignmentTypes.TakeCareOfCop)
		{
			List<Employee> list = GameManager.State.Employees.Employees.FindAll((Employee c) => !c.IsFired && !c.IsUnderInvestigation && !c.IsDead);
			cop = list[UnityEngine.Random.Range(0, list.Count)];
			CopId = cop.Id;
		}
		switch (data.Assignment)
		{
		case SpecialAssignmentTypes.HireAsianCops:
			GameManager.State.Employees.Candidates.MakeCandidatesAvailable((Employee e) => e.Race == RaceGroups.Asian, (EmployeeData e) => e.Race == RaceGroups.Asian, 3);
			break;
		case SpecialAssignmentTypes.HireFemaleCops:
			GameManager.State.Employees.Candidates.MakeCandidatesAvailable((Employee e) => e.Gender == GenderTypes.Female, (EmployeeData e) => e.Gender == GenderTypes.Female, 3);
			break;
		case SpecialAssignmentTypes.EliminateRedMask:
			gang = GameManager.State.Gangs[GameParametersDatabase.Instance.SpecialAssignmentGangId];
			break;
		case SpecialAssignmentTypes.ReplaceDetectives:
			DetectiveIds = new List<string>();
			{
				foreach (Employee item in GameManager.State.Employees.Employees.FindAll((Employee e) => e.Type == ResourceTypes.Detective && !e.IsFired && !e.IsUnderInvestigation && (!e.IsDead || !e.IsDeclaredDead)))
				{
					DetectiveIds.Add(item.Id);
				}
				break;
			}
		case SpecialAssignmentTypes.Academy:
			break;
		}
	}

	public void OnDeserialization()
	{
		data = SpecialAssignmentDatabase.Instance[Id];
		if (!string.IsNullOrEmpty(CopId))
		{
			cop = GameManager.State.Employees[CopId];
		}
		if (data.Assignment == SpecialAssignmentTypes.EliminateRedMask)
		{
			gang = GameManager.State.Gangs[GameParametersDatabase.Instance.SpecialAssignmentGangId];
		}
	}

	public void SetBacklogMessageId(int messageId)
	{
		BacklogMessageId = messageId;
		if (IsDone)
		{
			GameManager.State.Backlog.SetMessageProgress(BacklogMessageId, BacklogItemProgress.Success);
		}
		else if (IsFailed || IsOverdue)
		{
			GameManager.State.Backlog.SetMessageProgress(BacklogMessageId, BacklogItemProgress.Fail);
		}
		else
		{
			GameManager.State.Backlog.SetMessageProgress(BacklogMessageId, BacklogItemProgress.InProgress);
		}
	}

	public void OnSentToAcademy(Employee cop)
	{
		if (data.Assignment == SpecialAssignmentTypes.Academy)
		{
			NumSentToAcademy++;
		}
	}

	private bool HasMetDoneCondition()
	{
		if (data.FinishesOnDeadline && !IsOverdue)
		{
			return false;
		}
		switch (data.Assignment)
		{
		case SpecialAssignmentTypes.FireAllBlacks:
			foreach (Employee employee in GameManager.State.Employees.Employees)
			{
				if (employee.IsDead || employee.IsFired || employee.IsUnderInvestigation || employee.Race != RaceGroups.African)
				{
					continue;
				}
				return false;
			}
			return true;
		case SpecialAssignmentTypes.TakeCareOfCop:
			if (cop.IsFired || cop.IsUnderInvestigation || cop.IsDead)
			{
				return false;
			}
			return true;
		case SpecialAssignmentTypes.FireAllOldCops:
			foreach (Employee employee2 in GameManager.State.Employees.Employees)
			{
				if (employee2.IsDead || employee2.IsFired || employee2.IsUnderInvestigation || employee2.Age != AgeGroups.Old)
				{
					continue;
				}
				return false;
			}
			return true;
		case SpecialAssignmentTypes.HireAsianCops:
		{
			int num3 = 0;
			foreach (Employee item in GameManager.State.Employees.CurrentShift)
			{
				if (!item.IsDead && !item.IsFired && !item.IsUnderInvestigation && item.Race == RaceGroups.Asian)
				{
					num3++;
				}
			}
			return num3 >= 3;
		}
		case SpecialAssignmentTypes.EliminateRedMask:
			return GameManager.State.Gangs["GANG0001"]?.IsEliminated ?? false;
		case SpecialAssignmentTypes.HireFemaleCops:
		{
			int num = 0;
			int num2 = 0;
			foreach (Employee employee3 in GameManager.State.Employees.Employees)
			{
				if (!employee3.IsDead && !employee3.IsFired && !employee3.IsUnderInvestigation)
				{
					num++;
					if (employee3.Gender == GenderTypes.Female)
					{
						num2++;
					}
				}
			}
			return num2 * 2 >= num;
		}
		case SpecialAssignmentTypes.ReplaceDetectives:
			foreach (Employee item2 in GameManager.State.Employees.Employees.FindAll((Employee e) => e.Type == ResourceTypes.Detective && !e.IsFired && !e.IsUnderInvestigation && (!e.IsDead || !e.IsDeclaredDead)))
			{
				if (DetectiveIds.Contains(item2.Id))
				{
					return false;
				}
			}
			return true;
		case SpecialAssignmentTypes.Academy:
			return NumSentToAcademy >= 4;
		default:
			throw new ApplicationException("Invalid spcial assignment: " + data.Assignment);
		}
	}

	public void ApplyLoyaltyChange()
	{
		GameManager.State.Backlog.SetMessageProgress(BacklogMessageId, (!IsDone) ? BacklogItemProgress.Fail : BacklogItemProgress.Success);
		if (IsDone)
		{
			GameManager.State.CityHall.Loyalty += data.Reward;
		}
		else
		{
			GameManager.State.CityHall.Loyalty += data.Penalty;
		}
		if (IsDone)
		{
			MyAnalytics.CustomEvent("CHAssignmentDone_" + Id);
		}
		else
		{
			MyAnalytics.CustomEvent("CHAssignmentFailed_" + Id);
		}
	}
}

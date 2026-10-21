using System;
using System.Collections.Generic;

[Serializable]
public class CityHallSideQuest22Assignment
{
	public int Deadline { get; set; }

	public List<string> CopIds { get; set; }

	public int BacklogId { get; set; }

	public CityHallSideQuest22Assignment()
	{
		CopIds = new List<string>();
	}

	public void Initailize(List<Employee> cops)
	{
		GameManager.State.CityHall.Loyalty -= 5;
		foreach (Employee cop in cops)
		{
			CopIds.Add(cop.Id);
		}
		Deadline = 0;
	}

	public void StartTheDay()
	{
		if (CopIds.Count == 0)
		{
			return;
		}
		if (Deadline == 0)
		{
			string title = TextDatabase.GetLocalizedText("SideQuest22CHTitle");
			string from = TextDatabase.GetLocalizedText("CityHall");
			MessageList.Instance.AddNewMessage(title, from, delegate
			{
				string localizedText = TextDatabase.GetLocalizedText("SIDE0022_SPECIAL");
				localizedText = localizedText.Replace("<RandomSurname1>", "<b>" + GameManager.State.Employees[CopIds[0]].Surname + "</b>");
				localizedText = localizedText.Replace("<RandomSurname2>", "<b>" + GameManager.State.Employees[CopIds[1]].Surname + "</b>");
				string imagePath = "Messages/SpecialEvents/MayorDisappointed";
				string audioPath = "Sounds/Phone Ring";
				BacklogId = BaseWindowSingleton<GenericMessageWindow>.Instance.Show(title, from, localizedText, CopIds, imagePath, audioPath, saveTobacklog: true, null);
				GameManager.State.Backlog.SetMessageProgress(BacklogId, BacklogItemProgress.InProgress);
			});
			Deadline = GameManager.State.Day + 1;
			return;
		}
		bool flag = true;
		foreach (string copId in CopIds)
		{
			Employee employee = GameManager.State.Employees[copId];
			if (employee != null && !employee.IsUnderInvestigation && !employee.IsDead && !employee.IsFired)
			{
				flag = false;
				break;
			}
		}
		if (flag)
		{
			GameManager.State.Backlog.SetMessageProgress(BacklogId, BacklogItemProgress.Success);
			CopIds.Clear();
		}
		else if (GameManager.State.Day >= Deadline)
		{
			GameManager.State.Backlog.SetMessageProgress(BacklogId, BacklogItemProgress.Fail);
			GameManager.State.CityHall.Loyalty -= 10;
			CopIds.Clear();
		}
	}
}

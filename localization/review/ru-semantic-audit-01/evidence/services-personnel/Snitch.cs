using System;
using UnityEngine;

[Serializable]
public class Snitch
{
	public Employee CurrentSnitch { get; private set; }

	public bool HaveSnitch => CurrentSnitch != null && !CurrentSnitch.IsDead && !CurrentSnitch.IsFired && CurrentSnitch.IsSnitch;

	public bool CanHireNewSnitch => !HaveSnitch;

	public bool IsPayDay => GameManager.State.Day % 7 == 1;

	public float KillChance { get; set; }

	public bool TLWasLow { get; set; }

	public bool TLIsLow => GameManager.State.Employees.TeamLoyalty < GameParametersDatabase.Instance.TLThresholdForSnitchWarning;

	public void StartTheDay()
	{
		CurrentSnitch = null;
		for (int i = 0; i < GameManager.State.Employees.Count; i++)
		{
			Employee employee = GameManager.State.Employees.Employees[i];
			if (employee.IsSnitch && !employee.IsDead && !employee.IsFired)
			{
				CurrentSnitch = employee;
				break;
			}
		}
		DoKill();
		DoPayDay();
		DoWarnings();
		DoPoliticalStruggleMessage();
	}

	public void TLChanged()
	{
		DoWarnings();
	}

	public void HireAsSnitch(Employee employee)
	{
		CurrentSnitch = employee;
		employee.IsSnitch = true;
		employee.SnitchHireDay = GameManager.State.Day;
		KillChance = 0f;
	}

	private void DoKill()
	{
		if (CanHireNewSnitch)
		{
			return;
		}
		KillChance += GameParametersDatabase.Instance.SnitchKillChanceIncreaseEachDay;
		if ((float)UnityEngine.Random.Range(0, 100) < KillChance)
		{
			CurrentSnitch.Kill();
			Employee employee = CurrentSnitch;
			string message = string.Format(TextDatabase.GetLocalizedText("SnitchKilledMessage"), CurrentSnitch.FullName);
			MessageList.Instance.AddNewMessage(TextDatabase.GetLocalizedText("SnitchKilledMessageShort"), TextDatabase.GetLocalizedText("SnitchMessageFrom"), delegate
			{
				BaseWindowSingleton<EmployeeDiedWindow>.Instance.Show(TextDatabase.GetLocalizedText("SnitchMessageTitle"), message, "Messages/Snitch/SnitchKilled", employee);
			});
		}
	}

	private void DoPayDay()
	{
		if (CanHireNewSnitch || !IsPayDay)
		{
			return;
		}
		if (GameManager.State.Jack.Money >= GameParametersDatabase.Instance.SnitchSalary)
		{
			GameManager.State.Jack.Spend(GameParametersDatabase.Instance.SnitchSalary);
			MessageList.Instance.AddNewMessage(TextDatabase.GetLocalizedText("SnitchPayDayMessageShort"), TextDatabase.GetLocalizedText("SnitchMessageFrom"), delegate
			{
				string message = string.Format(TextDatabase.GetLocalizedText("SnitchPayDayMessage"), TextFormatter.Money(GameParametersDatabase.Instance.SnitchSalary));
				BaseWindowSingleton<GenericMessageWindow>.Instance.Show(TextDatabase.GetLocalizedText("SnitchMessageTitle"), TextDatabase.GetLocalizedText("SnitchMessageFrom"), message, "Messages/Snitch/SnitchPayday", null, saveTobacklog: false, null);
			});
		}
		else
		{
			CurrentSnitch.IsSnitch = false;
			CurrentSnitch = null;
			MessageList.Instance.AddNewMessage(TextDatabase.GetLocalizedText("SnitchNotPaidMessageShort"), TextDatabase.GetLocalizedText("SnitchMessageFrom"), delegate
			{
				BaseWindowSingleton<GenericMessageWindow>.Instance.Show(TextDatabase.GetLocalizedText("SnitchMessageTitle"), TextDatabase.GetLocalizedText("SnitchMessageFrom"), TextDatabase.GetLocalizedText("SnitchNotPaidMessage"), "Messages/Snitch/SnitchNoMoney", null, saveTobacklog: false, null);
			});
		}
	}

	private void DoWarnings()
	{
		if (MessageList.Instance == null || CanHireNewSnitch || !GameManager.State.LabourUnion.HadRecentIllegalActivity)
		{
			return;
		}
		if (!TLWasLow && TLIsLow)
		{
			MessageList.Instance.AddNewMessage(TextDatabase.GetLocalizedText("SnitchStaffWarningMessageShort"), TextDatabase.GetLocalizedText("SnitchMessageFrom"), delegate
			{
				BaseWindowSingleton<GenericMessageWindow>.Instance.Show(TextDatabase.GetLocalizedText("SnitchMessageTitle"), TextDatabase.GetLocalizedText("SnitchMessageFrom"), TextDatabase.GetLocalizedText("SnitchStaffWarningMessage"), "Messages/Snitch/SnitchWarning", null, saveTobacklog: true, null);
			});
		}
		TLWasLow = TLIsLow;
	}

	private void DoPoliticalStruggleMessage()
	{
		if ((GameManager.State.IsSandbox && GameManager.State.Day == GameParametersDatabase.Instance.SandboxPoliticalStruggleStartDay) || (!GameManager.State.IsSandbox && GameManager.State.Day == GameParametersDatabase.Instance.PoliticalStruggleStartDay))
		{
			DayManager.Instance.DoActionWhenStartingDay(delegate(Action callback)
			{
				string localizedText = TextDatabase.GetLocalizedText("PoliticalStruggleTitle");
				string localizedText2 = TextDatabase.GetLocalizedText("PoliticalStruggleMessage");
				BaseWindowSingleton<GenericMessageWindow>.Instance.Show(localizedText, string.Empty, localizedText2, "Messages/Political Struggle", string.Empty, saveTobacklog: true, callback);
			});
		}
	}
}

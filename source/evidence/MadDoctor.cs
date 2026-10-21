using System;
using System.Collections.Generic;

[Serializable]
public class MadDoctor
{
	private const int numNeededMen = 2;

	private const int numNeededWomen = 1;

	public bool ShownFirstMessage { get; set; }

	public bool AskedForBodies { get; set; }

	public bool HaveTheBodies
	{
		get
		{
			List<Employee> list = GameManager.State.Employees.Employees.FindAll((Employee e) => e.IsDead && !e.IsDeclaredDead);
			int num = 0;
			int num2 = 0;
			foreach (Employee item in list)
			{
				if (item.Gender == GenderTypes.Male)
				{
					num++;
				}
				else
				{
					num2++;
				}
				if (num >= 2 && num2 >= 1)
				{
					return true;
				}
			}
			return false;
		}
	}

	public void StartTheDay()
	{
		if (GameManager.State.IsSandbox)
		{
			return;
		}
		int day = GameManager.State.Day;
		if (day >= GameParametersDatabase.Instance.MadDoctorStartDay && !ShownFirstMessage)
		{
			ShownFirstMessage = true;
			string title = TextDatabase.GetLocalizedText("MadDoctorMessageTitle1");
			string message = TextDatabase.GetLocalizedText("MadDoctorMessageText1");
			string from = TextDatabase.GetLocalizedText("MadDoctorName");
			MessageList.Instance.ScheduleNewMessage(from, title, delegate
			{
				BaseWindowSingleton<GenericMessageWindow>.Instance.Show(title, from, message, "Messages/MadDoctor", "Sounds/MadDoctor", saveTobacklog: true, null);
			}, null, 3f);
		}
		if (day >= GameParametersDatabase.Instance.MadDoctorEndDay && !AskedForBodies)
		{
			DayManager.Instance.ScheduleAction(15f, delegate
			{
				AskedForBodies = true;
				BaseWindowSingleton<MadDoctorMessageWindow>.Instance.Show(HaveTheBodies, TakeBodies);
			});
		}
	}

	public void TakeBodies()
	{
		List<Employee> list = GameManager.State.Employees.Employees.FindAll((Employee e) => e.IsDead && !e.IsDeclaredDead);
		int num = 0;
		int num2 = 0;
		foreach (Employee item in list)
		{
			if (item.Gender == GenderTypes.Male)
			{
				if (num < 2)
				{
					num++;
					item.DeclareDead();
				}
			}
			else if (num2 < 1)
			{
				num2++;
				item.DeclareDead();
			}
			if (num >= 2 && num2 >= 1)
			{
				break;
			}
		}
		int madDoctorReward = GameParametersDatabase.Instance.MadDoctorReward;
		GameManager.State.Jack.Earn(madDoctorReward);
		string localizedText = TextDatabase.GetLocalizedText("MadDoctorMoneyTitle");
		string localizedText2 = TextDatabase.GetLocalizedText("MadDoctorMoneyText");
		string localizedText3 = TextDatabase.GetLocalizedText("MadDoctorName");
		BaseWindowSingleton<MoneyRecievedWindow>.Instance.Show(localizedText, localizedText3, localizedText2, "Messages/IllegalMoney", madDoctorReward, "Sounds/Illegal Money");
	}
}

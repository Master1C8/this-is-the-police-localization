using System;
using System.Collections.Generic;
using System.Xml.Serialization;
using UnityEngine;

[Serializable]
public class Deputy
{
	private class AcademyResult
	{
		private Employee employee;

		private bool success;

		private int oldBadges;

		private int newBadges;

		private int oldP;

		private int newP;

		public AcademyResult(Employee cop)
		{
			employee = cop;
			DoGraduation();
		}

		private void DoGraduation()
		{
			success = UnityEngine.Random.Range(0f, 100f) <= (float)GameParametersDatabase.Instance.PoliceAcademySuccessChance;
			if (success)
			{
				GameManager.State.Employees.TeamLoyalty += GameParametersDatabase.Instance.PoliceAcademyTLBonus;
				oldBadges = employee.Badges;
				oldP = employee.Professionalism;
				if (employee.Badges < 3)
				{
					employee.Promote();
				}
				else
				{
					employee.Professionalism += GameParametersDatabase.Instance.PromotionProfessionalismBonusIf3Badges;
				}
				newBadges = employee.Badges;
				newP = employee.Professionalism;
			}
			else
			{
				GameManager.State.Employees.TeamLoyalty += GameParametersDatabase.Instance.PoliceAcademyTLPenalty;
			}
		}

		public void ShowGraduationMessage()
		{
			MessageList.Instance.AddNewMessage(TextDatabase.GetLocalizedText("Deputy"), TextDatabase.GetLocalizedText("PoliceAcademyTitle"), delegate
			{
				BaseWindowSingleton<PoliceAcademyReportWindow>.Instance.Show(employee, success, oldBadges, newBadges, oldP, newP);
			});
		}
	}

	private List<AcademyResult> academyResults = new List<AcademyResult>();

	public List<string> CopsSentToAcademy { get; set; }

	public List<string> CopsSentToBarbecue { get; set; }

	[XmlIgnore]
	public bool BoughtTheNames { get; private set; }

	public bool HiredConsultingDetective { get; set; }

	public Deputy()
	{
		CopsSentToAcademy = new List<string>();
		CopsSentToBarbecue = new List<string>();
	}

	public void InitializeNewDay()
	{
		BoughtTheNames = false;
		for (int num = CopsSentToBarbecue.Count - 1; num >= 0; num--)
		{
			Employee employee = GameManager.State.Employees[CopsSentToBarbecue[num]];
			if (employee == null || employee.IsDead || employee.IsFired)
			{
				CopsSentToBarbecue.RemoveAt(num);
			}
			else if (employee.BarbecueDay == GameManager.State.Day - 1)
			{
				employee.Energy = 5;
				GameManager.State.Employees.TeamLoyalty += GameParametersDatabase.Instance.BarbecueTLBonus;
				CopsSentToBarbecue.RemoveAt(num);
			}
		}
		if (!GameManager.State.PressConference.HasPressConference && !GameManager.State.SpecialEvents.HasHearing)
		{
			for (int num2 = CopsSentToAcademy.Count - 1; num2 >= 0; num2--)
			{
				Employee employee2 = GameManager.State.Employees[CopsSentToAcademy[num2]];
				if (employee2 == null || employee2.IsDead || employee2.IsFired)
				{
					CopsSentToAcademy.RemoveAt(num2);
				}
				else if (!employee2.IsGoingToAcademy)
				{
					academyResults.Add(new AcademyResult(employee2));
					CopsSentToAcademy.RemoveAt(num2);
				}
			}
		}
		if (GameManager.State.Day == GameParametersDatabase.Instance.BarWithFreeDrinksStartDay + 1)
		{
			List<Employee> list = GameManager.State.Employees.Employees.FindAll((Employee e) => !e.IsDead && !e.IsFired && !e.IsUnderInvestigation && e.Badges == 0);
			list = ListRandomizer.Randomize(list);
			for (int num3 = 0; num3 < 3 && num3 < list.Count; num3++)
			{
				list[num3].Alcoholism = 100f;
				Debug.Log(list[num3].FullName + " is now a drunk.");
			}
		}
	}

	public void StartTheDay()
	{
		foreach (AcademyResult academyResult in academyResults)
		{
			academyResult.ShowGraduationMessage();
		}
		academyResults.Clear();
		if (GameManager.State.Day == GameParametersDatabase.Instance.SmartAssStartingDay)
		{
			DayManager.Instance.DoActionWhenStartingDay(delegate(Action callback)
			{
				string localizedText = TextDatabase.GetLocalizedText("SmartAssDeputyMessageTitle");
				string localizedText2 = TextDatabase.GetLocalizedText("SmartAssDeputyMessageText");
				string localizedText3 = TextDatabase.GetLocalizedText("DeputyName");
				BaseWindowSingleton<GenericMessageWindow>.Instance.Show(localizedText, localizedText3, localizedText2, "Messages/SmartAssCops", null, saveTobacklog: true, callback);
			});
		}
		if (GameManager.State.Day == GameParametersDatabase.Instance.BarWithFreeDrinksStartDay)
		{
			DayManager.Instance.DoActionWhenStartingDay(delegate(Action callback)
			{
				string localizedText = TextDatabase.GetLocalizedText("BarWithFreeDrinksTitle");
				string localizedText2 = TextDatabase.GetLocalizedText("BarWithFreeDrinksMessage");
				string localizedText3 = TextDatabase.GetLocalizedText("DeputyName");
				BaseWindowSingleton<GenericMessageWindow>.Instance.Show(localizedText, localizedText3, localizedText2, "Messages/BarWithFreeDrinks", null, saveTobacklog: true, callback);
			});
		}
	}

	public bool CanBuyService(DeputyServices service)
	{
		if (GameManager.State.Jack.Money < service.GetPrice())
		{
			return false;
		}
		return service switch
		{
			DeputyServices.PoliceAcademy => true, 
			DeputyServices.Barbecue => true, 
			DeputyServices.HireSnitch => GameManager.State.Employees.Snitch.CanHireNewSnitch, 
			DeputyServices.BuyNames => GameManager.State.LabourUnion.FiledAComplaint && GameManager.State.LabourUnion.IsInterrogationScheduled && !GameManager.State.LabourUnion.KnowTheNames && !BoughtTheNames, 
			DeputyServices.BuySilence => GameManager.State.LabourUnion.FiledAComplaint && GameManager.State.LabourUnion.IsInterrogationScheduled && GameManager.State.LabourUnion.KnowTheNames && !GameManager.State.LabourUnion.SilenceBought, 
			DeputyServices.ConsultingDetective => !HiredConsultingDetective, 
			_ => throw new ApplicationException("Invalid deputy service: " + service), 
		};
	}

	public void BuyConsultingDetective()
	{
		PayForService(DeputyServices.ConsultingDetective);
		HiredConsultingDetective = true;
	}

	public void SendToAcademy(Employee cop, bool free = false, int numDays = 0)
	{
		if (!free)
		{
			PayForService(DeputyServices.PoliceAcademy);
		}
		if (numDays == 0)
		{
			numDays = GameParametersDatabase.Instance.PoliceAcademyDays;
		}
		int num = GameManager.State.Day + 1;
		cop.AcademyEndDay = num + numDays;
		CopsSentToAcademy.Add(cop.Id);
		GameManager.State.CityHall.OnSentToAcademy(cop);
	}

	public void SendToBarbecue(List<Employee> cops)
	{
		PayForService(DeputyServices.Barbecue);
		foreach (Employee cop in cops)
		{
			cop.BarbecueDay = GameManager.State.Day + 1;
			CopsSentToBarbecue.Add(cop.Id);
		}
	}

	public void HireAsSnitch(Employee employee)
	{
		PayForService(DeputyServices.Barbecue);
		GameManager.State.Employees.Snitch.HireAsSnitch(employee);
	}

	public void BuyNames()
	{
		PayForService(DeputyServices.BuyNames);
		BoughtTheNames = true;
		MessageList.Instance.ScheduleNewMessage(TextDatabase.GetLocalizedText("WitnessNamesTitle"), TextDatabase.GetLocalizedText("Deputy"), delegate
		{
			GameManager.State.LabourUnion.KnowTheNames = true;
			string localizedText = TextDatabase.GetLocalizedText("WitnessNamesMessage");
			BaseWindowSingleton<GenericMessageWindow>.Instance.Show(TextDatabase.GetLocalizedText("WitnessNamesTitle"), TextDatabase.GetLocalizedText("Deputy"), localizedText, GameManager.State.LabourUnion.WitnessIds, "Messages/WitnessNames", null, saveTobacklog: true, null);
		}, null, GameManager.State.HoursPassed + 1f);
	}

	public void BuySilence()
	{
		PayForService(DeputyServices.BuySilence);
		GameManager.State.LabourUnion.BuyWitnessSilence();
	}

	private void PayForService(DeputyServices service)
	{
		GameManager.State.Jack.Spend(service.GetPrice());
	}
}

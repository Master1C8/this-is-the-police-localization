using System;
using System.Collections.Generic;
using SVGImporter;
using UnityEngine;

public class SideQuest : TimedAssignment
{
	public class EmployeeChange
	{
		public Employee Cop;

		public int OriginalEnergy;

		public int NewEnergy;

		public int OriginalP;

		public int PChange;

		public bool GotDrunk;

		public bool Promoted;

		public bool SentToAcademy;

		public EmployeeChange(Employee cop)
		{
			Cop = cop;
			OriginalEnergy = (NewEnergy = cop.Energy);
			OriginalP = cop.Professionalism;
		}

		public void ApplyDrunk()
		{
			if (!Cop.IsDrunk)
			{
				Cop.GetDrunkOnSideQuest();
				GotDrunk = true;
			}
		}

		public void ApplyEnergyChange(int change)
		{
			Cop.Energy += change;
			NewEnergy = Cop.Energy;
		}

		public void ApplyProfessionalityChange(int change)
		{
			PChange = (change = Mathf.Clamp(change, GameParametersDatabase.Instance.MinProfessionalism - Cop.Professionalism, int.MaxValue));
			Cop.Professionalism += change;
		}

		public void Promote()
		{
			if (Cop.Badges < 3)
			{
				int professionalism = Cop.Professionalism;
				Cop.Promote();
				PChange += Cop.Professionalism - professionalism;
				Promoted = true;
			}
			else
			{
				Cop.Professionalism += GameParametersDatabase.Instance.PromotionProfessionalismBonusIf3Badges;
				PChange += GameParametersDatabase.Instance.PromotionProfessionalismBonusIf3Badges;
			}
		}

		public void SendToAcademy()
		{
			if (!Cop.IsGoingToAcademy)
			{
				GameManager.State.Deputy.SendToAcademy(Cop, free: true);
				SentToAcademy = true;
			}
		}
	}

	private SideQuestData data;

	private Action resultAction;

	private List<Employee> reportCops = new List<Employee>();

	public string Name => TextDatabase.GetLocalizedText(data.Id + "_NAME");

	public override string Title => Name + ": " + base.Location.Name;

	public override string Description => TextDatabase.GetLocalizedText(data.Id + "_TEXT");

	public override SVGAsset VectorImage => SideQuestDatabase.GetMainImage(data.Id);

	public Sprite Portrait => SideQuestDatabase.GetPortrait(data.Id);

	public int NumCops => data.NumCops;

	public int Money => data.Money;

	public string ResultText
	{
		get
		{
			string text = TextDatabase.GetLocalizedText(data.Id + "_RESULT");
			if (reportCops.Count > 0)
			{
				if (reportCops[0].Gender == GenderTypes.Female)
				{
					string localizedText = TextDatabase.GetLocalizedText(data.Id + "_RESULT_FEMALE");
					if (!string.IsNullOrEmpty(localizedText))
					{
						text = localizedText;
					}
				}
				if (reportCops.Count == 1)
				{
					text = text.Replace("<RandomSurname>", "<b>" + reportCops[0].Surname + "</b>");
				}
				else if (reportCops.Count == 2)
				{
					text = text.Replace("<RandomSurname1>", "<b>" + reportCops[0].Surname + "</b>");
					text = text.Replace("<RandomSurname2>", "<b>" + reportCops[1].Surname + "</b>");
				}
			}
			if (base.Id == "SIDE0029" && reportCops.Count > 0)
			{
				text = TextDatabase.GetLocalizedText(data.Id + "_SPECIAL");
				if (reportCops[0].Gender == GenderTypes.Female)
				{
					string localizedText2 = TextDatabase.GetLocalizedText(data.Id + "_SPECIAL_FEMALE");
					if (!string.IsNullOrEmpty(localizedText2))
					{
						text = localizedText2;
					}
				}
				text = text.Replace("<RandomAsianCop>", "<b>" + reportCops[0].Surname + "</b>");
			}
			return text;
		}
	}

	public string MoneyMessage
	{
		get
		{
			string localizedText = TextDatabase.GetLocalizedText(base.Id + "_MONEY");
			if (string.IsNullOrEmpty(localizedText))
			{
				localizedText = TextDatabase.GetLocalizedText("SideQuestMoneyMessage");
			}
			return localizedText;
		}
	}

	public Dictionary<string, EmployeeChange> Changes { get; private set; }

	public List<Employee> LeavingEmployees { get; private set; }

	public List<Employee> NoComebackEmployees { get; private set; }

	public List<Employee> DeadEmployees { get; private set; }

	public override Color Color => GameParametersDatabase.Instance.SideQuestColor;

	public override Color TextColor => Color.white;

	public override bool CanDieOnTheRoad => false;

	public SideQuest(SideQuestData data)
	{
		this.data = data;
		base.Id = data.Id;
		base.Location = new Location(LocationDatabase.Instance[data.LocationId]);
		base.RemainingTime = data.Duration;
		Time = GameUtilities.DataTimeToGameTime(data.Time);
		Changes = new Dictionary<string, EmployeeChange>();
		LeavingEmployees = new List<Employee>();
		NoComebackEmployees = new List<Employee>();
		DeadEmployees = new List<Employee>();
	}

	public override void SendOfficers(List<Resource> resources)
	{
		base.SendOfficers(resources);
		GameManager.State.LabourUnion.ReportIllegalActivity();
	}

	public void ResultsShown()
	{
		if (resultAction != null)
		{
			resultAction();
		}
	}

	protected override void OnOfficersArrived()
	{
		int num = data.NumLeave;
		List<Employee> sortedEmployeeList = GetSortedEmployeeList(onlyFromThisShift: true);
		while (sortedEmployeeList.Count > 0 && num > 0)
		{
			Employee employee = sortedEmployeeList[UnityEngine.Random.Range(0, sortedEmployeeList.Count)];
			sortedEmployeeList.Remove(employee);
			LeavingEmployees.Add(employee);
			reportCops.Add(employee);
			GameManager.State.Employees.LeaveForce(employee);
			num--;
		}
		for (int i = 0; i < sortedEmployeeList.Count; i++)
		{
			Employee employee2 = sortedEmployeeList[i];
			if (data.Drunk && !employee2.IsDrunk)
			{
				AddDrunk(employee2);
			}
			if (data.Energy != 0)
			{
				AddEnergy(employee2, data.Energy);
			}
			if (data.Professionalism != 0)
			{
				AddProfessionalism(employee2, data.Professionalism);
			}
		}
		if (data.Id == "SIDE0015")
		{
			Employee randomItem = sortedEmployeeList.GetRandomItem();
			randomItem.Alcoholism *= 2f;
			randomItem.Stay();
			reportCops.Add(randomItem);
		}
		if (data.Id == "SIDE0017")
		{
			Employee randomItem2 = sortedEmployeeList.GetRandomItem();
			randomItem2.Kill();
			reportCops.Add(randomItem2);
			DeadEmployees.Add(randomItem2);
			foreach (Employee item in sortedEmployeeList)
			{
				if (item != randomItem2)
				{
					int pChange = -(Mathf.RoundToInt((float)item.Professionalism * 0.666f) / 5) * 5;
					AddProfessionalism(item, pChange);
				}
			}
		}
		if (data.Id == "SIDE0020")
		{
			Employee randomItem3 = sortedEmployeeList.GetRandomItem();
			randomItem3.Kill();
			reportCops.Add(randomItem3);
			DeadEmployees.Add(randomItem3);
			foreach (Employee item2 in sortedEmployeeList)
			{
				if (item2 != randomItem3)
				{
					item2.Stay();
					NoComebackEmployees.Add(item2);
				}
			}
		}
		if (data.Id == "SIDE0022")
		{
			List<Employee> randomItems = sortedEmployeeList.GetRandomItems(2);
			GameManager.State.CityHall.AddSideQuest22Mission(randomItems);
		}
		if (data.Id == "SIDE0023")
		{
			List<Employee> list = sortedEmployeeList.FindAll((Employee c) => c.Gender == GenderTypes.Female);
			if (list.Count > 0)
			{
				list.Sort((Employee c1, Employee c2) => c2.Professionalism - c1.Professionalism);
				Employee quittinCop = list[0];
				resultAction = delegate
				{
					GameManager.State.Employees.LeaveForce(quittinCop);
					string localizedText = TextDatabase.GetLocalizedText(base.Id + "_SPECIAL");
					string[] ids = new string[1] { quittinCop.Id };
					BaseWindowSingleton<GenericMessageWindow>.Instance.Show(Title, quittinCop.FullName, localizedText, ids, "Messages/SideQuest23Quit", string.Empty, saveTobacklog: false, null);
				};
			}
		}
		if (data.Id == "SIDE0028")
		{
			GameManager.State.CityHall.OnSideQuest28Done();
		}
		if (data.Id == "SIDE0029")
		{
			List<Employee> list2 = sortedEmployeeList.FindAll((Employee c) => c.Race == RaceGroups.Asian);
			if (list2.Count > 0)
			{
				foreach (Employee item3 in list2)
				{
					AddProfessionalism(item3, 600);
					AddEnergy(item3, -item3.Energy);
					reportCops.Add(item3);
				}
			}
		}
		if (data.Id == "SIDE0030")
		{
			List<Employee> list3 = ListRandomizer.Randomize(sortedEmployeeList);
			for (int num2 = 0; num2 < 4; num2++)
			{
				Employee employee3 = list3[num2];
				if (num2 < 2)
				{
					PromoteCop(employee3);
					continue;
				}
				SendToAcademy(employee3);
				reportCops.Add(employee3);
			}
		}
		GameManager.State.Jack.Earn(Money);
		if (!CheckForSweetWar())
		{
			MessageList.Instance.AddNewMessage(Name, TextDatabase.GetLocalizedText("SideQuestReportMessage"), delegate
			{
				BaseWindowSingleton<SideQuestReportWindow>.Instance.Show(this);
			});
		}
		foreach (Employee leavingEmployee in LeavingEmployees)
		{
			leavingEmployee.Stay();
		}
		if (data.DontComeBack)
		{
			foreach (Employee item4 in sortedEmployeeList)
			{
				item4.Stay();
				if (!Changes.ContainsKey(item4.Id) && !LeavingEmployees.Contains(item4))
				{
					NoComebackEmployees.Add(item4);
				}
			}
		}
		FinishCall(successfullyArrived: true, goBackInstantly: false);
	}

	protected override void FailBecauseNoCopsArrived()
	{
		base.FailBecauseNoCopsArrived();
		if (base.Id == GameParametersDatabase.Instance.SweetWarQuestId)
		{
			GameManager.State.Atticus.WinSweetWar();
		}
	}

	private void AddDrunk(Employee cop)
	{
		EmployeeChange changeObject = GetChangeObject(cop);
		changeObject.ApplyDrunk();
	}

	private void AddProfessionalism(Employee cop, int pChange)
	{
		EmployeeChange changeObject = GetChangeObject(cop);
		changeObject.ApplyProfessionalityChange(pChange);
	}

	private void AddEnergy(Employee cop, int eChange)
	{
		EmployeeChange changeObject = GetChangeObject(cop);
		changeObject.ApplyEnergyChange(eChange);
	}

	private void SendToAcademy(Employee cop)
	{
		EmployeeChange changeObject = GetChangeObject(cop);
		changeObject.SendToAcademy();
	}

	private void PromoteCop(Employee cop)
	{
		EmployeeChange changeObject = GetChangeObject(cop);
		changeObject.Promote();
	}

	private EmployeeChange GetChangeObject(Employee cop)
	{
		EmployeeChange value = null;
		if (!Changes.TryGetValue(cop.Id, out value))
		{
			value = (Changes[cop.Id] = new EmployeeChange(cop));
		}
		return value;
	}

	private bool CheckForSweetWar()
	{
		if (base.Id != GameParametersDatabase.Instance.SweetWarQuestId)
		{
			return false;
		}
		GameManager.State.Atticus.Defeat();
		ClickableBuildingSingleton<AtticusCorpBuildingOnTheMap>.Instance.Disable();
		string title = TextDatabase.GetLocalizedText("SweetWarLadyMessageTitle");
		string from = Name;
		MessageList.Instance.AddNewMessage(from, title, delegate
		{
			string localizedText = TextDatabase.GetLocalizedText("SweetWarLadyMessageText");
			BaseWindowSingleton<GenericMessageWindow>.Instance.Show(title, from, localizedText, "Messages/SweetWar/CopsDefeatAtticus", null, saveTobacklog: true, null);
		});
		string title2 = TextDatabase.GetLocalizedText("SweetWarAtticusDefeatMessageTitle");
		string from2 = TextDatabase.GetLocalizedText("AtticusBoss");
		string message = TextDatabase.GetLocalizedText("SweetWarAtticusDefeatMessageText");
		MessageList.Instance.ScheduleNewMessage(from2, title2, delegate
		{
			BaseWindowSingleton<GenericMessageWindow>.Instance.Show(title2, from2, message, "Messages/SweetWar/AtticusDefeated", null, saveTobacklog: true, null);
		}, delegate
		{
		}, GameManager.State.HoursPassed + 0.5f);
		return true;
	}
}

using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class ComplaintWindow : BaseWindowSingleton<ComplaintWindow>
{
	[SerializeField]
	private EmployeeCard EmployeeCard;

	[SerializeField]
	private TextMeshProUGUI Message;

	[SerializeField]
	private GameObject ComeTomorrowButton;

	private Action<int> callback;

	private int result;

	public void Show(Employee employee, Action<int> callback)
	{
		this.callback = callback;
		result = 2;
		Open();
		EmployeeCard.Initialize(employee);
		Message.text = GetMessage(employee);
		ComeTomorrowButton.SetActive(!employee.IsFromOtherShift);
	}

	public void OnYes()
	{
		result = 0;
		Close();
	}

	public void OnYesButComeTomorrow()
	{
		result = 1;
		Close();
	}

	public void OnNo()
	{
		result = 2;
		Close();
	}

	protected override void OnClose()
	{
		Action<int> action = callback;
		if (action != null)
		{
			callback = null;
			action(result);
		}
	}

	private string GetMessage(Employee employee)
	{
		if (employee.Energy <= GameParametersDatabase.Instance.EmployeeTiredExcuseEnergyLevel)
		{
			return TextDatabase.GetLocalizedText("EmployeeTiredMessage");
		}
		if (employee.IsDrunk)
		{
			return TextDatabase.GetLocalizedText("EmployeeDrunkMessage");
		}
		if (employee.FamilyProblemSeverity > 0)
		{
			return GetFamilyProblemText(employee.FamilyProblemSeverity);
		}
		throw new ApplicationException("Why we opened complaint window for this employee?");
	}

	private static string GetFamilyProblemText(int severity)
	{
		List<string> list = new List<string>();
		DayOffReasonData[] items = DayOffReasonDatabase.Instance.Items;
		foreach (DayOffReasonData dayOffReasonData in items)
		{
			if (dayOffReasonData.Severity == severity)
			{
				list.Add(dayOffReasonData.Id);
			}
		}
		string text = list[UnityEngine.Random.Range(0, list.Count)];
		return TextDatabase.GetLocalizedText(text + "_TEXT");
	}
}

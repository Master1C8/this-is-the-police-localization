using System;
using TMPro;
using UnityEngine;

public class EmployeeInfoWindow : BaseWindowSingleton<EmployeeInfoWindow>
{
	[SerializeField]
	private EmployeeCard Card;

	[SerializeField]
	private TextMeshProUGUI Name;

	[SerializeField]
	private TextMeshProUGUI WorksSince;

	[SerializeField]
	private TextMeshProUGUI SuccessfulAssignments;

	[SerializeField]
	private TextMeshProUGUI FailedAssignments;

	[SerializeField]
	private GameObject SnitchObject;

	[SerializeField]
	private TextMeshProUGUI SnitchSince;

	[SerializeField]
	private TextMeshProUGUI PoliticalViews;

	[SerializeField]
	private GameObject AlcoholicProblemsObject;

	private Employee employee;

	public void Show(Employee employee)
	{
		this.employee = employee;
		Open();
		Initialize();
	}

	private void Initialize()
	{
		Card.Initialize(employee);
		Name.text = employee.FullName;
		if (employee.Type == ResourceTypes.Detective)
		{
			Name.color = EmployeeDatabase.Instance.DetectiveNameColor;
		}
		else
		{
			Name.color = EmployeeDatabase.Instance.CopNameColor;
		}
		DateTime date = GameParametersDatabase.Instance.StartingDate.AddDays(employee.HireDay - 1);
		WorksSince.text = string.Format(TextDatabase.GetLocalizedText("EmployeeWorksSince"), GameUtilities.DateToStringShort(date), GameManager.State.Day - employee.HireDay + 1);
		SuccessfulAssignments.text = employee.SuccessfulAssignments.ToString();
		FailedAssignments.text = employee.FailedAssignments.ToString();
		PoliticalViews.text = employee.GetKnownPoliticalView(isCandidate: false).GetText();
		SnitchObject.SetActive(employee.IsSnitch);
		if (employee.IsSnitch)
		{
			DateTime date2 = GameParametersDatabase.Instance.StartingDate.AddDays(employee.SnitchHireDay - 1);
			SnitchSince.text = string.Format(TextDatabase.GetLocalizedText("EmployeeSnitchSince"), GameUtilities.DateToStringShort(date2), TextFormatter.Money(GameParametersDatabase.Instance.SnitchSalary));
		}
		AlcoholicProblemsObject.SetActive(employee.IsDrunk || employee.Alcoholism > 20f);
	}
}

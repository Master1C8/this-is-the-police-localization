using TMPro;
using UnityEngine;

public class StatsTab : MonoBehaviour
{
	[SerializeField]
	private TextMeshProUGUI Date;

	[SerializeField]
	private TextMeshProUGUI DaysLeft;

	[SerializeField]
	private TextMeshProUGUI WeekSalary;

	[SerializeField]
	private TextMeshProUGUI MoneyEarnedSpent;

	[SerializeField]
	private TextMeshProUGUI CrimesSolvedFailed;

	[SerializeField]
	private TextMeshProUGUI CasesSolved;

	[SerializeField]
	private TextMeshProUGUI OfficersDied;

	[SerializeField]
	private TextMeshProUGUI DetectivesDied;

	[SerializeField]
	private TextMeshProUGUI OfficersFired;

	[SerializeField]
	private TextMeshProUGUI DetectivesFired;

	[SerializeField]
	private EmployeeCard BestOfficerCard;

	[SerializeField]
	private EmployeeCard BestDetectiveCard;

	private void OnEnable()
	{
		Initialize();
	}

	private void Initialize()
	{
		Date.text = TextDatabase.GetLocalizedText("Day") + " " + GameManager.State.Day + " (" + GameUtilities.DateToStringLong(GameManager.State.Date) + ")";
		if (GameManager.State.IsSandbox)
		{
			DaysLeft.transform.parent.gameObject.SetActive(value: false);
		}
		else
		{
			DaysLeft.text = (GameParametersDatabase.Instance.NumDays - GameManager.State.Day).ToString();
		}
		WeekSalary.text = TextFormatter.Money(GameManager.State.Jack.Salary);
		MoneyEarnedSpent.text = TextFormatter.Money(GameManager.State.Jack.MoneyEarned) + " / " + TextFormatter.Money(GameManager.State.Jack.MoneySpent);
		CrimesSolvedFailed.text = GameManager.State.CrimesSolved + " / " + GameManager.State.CrimesFailed;
		CasesSolved.text = GameManager.State.Investigations.NumCasesSolved.ToString();
		OfficersDied.text = GameManager.State.Employees.OfficersDied.ToString();
		DetectivesDied.text = GameManager.State.Employees.DetectivesDied.ToString();
		OfficersFired.text = GameManager.State.Employees.OfficersFired.ToString();
		DetectivesFired.text = GameManager.State.Employees.DetectivesFired.ToString();
		SetBestEmployees();
	}

	private void SetBestEmployees()
	{
		Employee employee = null;
		Employee employee2 = null;
		for (int i = 0; i < GameManager.State.Employees.Count; i++)
		{
			Employee employee3 = GameManager.State.Employees[i];
			if (employee3.Type == ResourceTypes.Officer)
			{
				if (employee == null || employee3.CompareTo(employee) > 0)
				{
					employee = employee3;
				}
			}
			else if (employee2 == null || employee3.CompareTo(employee2) > 0)
			{
				employee2 = employee3;
			}
		}
		if (employee != null)
		{
			BestOfficerCard.gameObject.SetActive(value: true);
			BestOfficerCard.Initialize(employee);
		}
		else
		{
			BestOfficerCard.gameObject.SetActive(value: false);
		}
		if (employee2 != null)
		{
			BestDetectiveCard.gameObject.SetActive(value: true);
			BestDetectiveCard.Initialize(employee2);
		}
		else
		{
			BestDetectiveCard.gameObject.SetActive(value: false);
		}
	}
}

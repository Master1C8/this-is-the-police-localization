using TMPro;
using UnityEngine;

public class EmployeeUnderInvestigationWindow : BaseWindowSingleton<EmployeeUnderInvestigationWindow>
{
	[SerializeField]
	private EmployeeCard Card;

	[SerializeField]
	private TextMeshProUGUI Message;

	public void Show(Employee employee)
	{
		Card.Initialize(employee);
		Message.text = string.Format(TextDatabase.GetLocalizedText("SpecialEventOfficerUnderInvestigationMessage"), employee.FullName);
		Open();
	}
}

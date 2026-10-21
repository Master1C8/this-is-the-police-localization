using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class AbsentEmployeeWindow : BaseWindowSingleton<AbsentEmployeeWindow>
{
	[SerializeField]
	private EmployeeCard[] EmployeeCards;

	[SerializeField]
	private TextMeshProUGUI Text;

	private Action callback;

	public void Show(Employee employee, string message, Action callback)
	{
		if (employee.IsGoingToAcademy || employee.IsGoingToBarbecue)
		{
			callback?.Invoke();
			return;
		}
		Show(new List<Employee> { employee }, message, callback);
	}

	public void Show(List<Employee> employees, string message, Action callback)
	{
		this.callback = callback;
		Open();
		Text.text = message;
		for (int i = 0; i < EmployeeCards.Length; i++)
		{
			if (i < employees.Count)
			{
				EmployeeCards[i].gameObject.SetActive(value: true);
				EmployeeCards[i].Initialize(employees[i]);
			}
			else
			{
				EmployeeCards[i].gameObject.SetActive(value: false);
			}
		}
	}

	protected override void OnClose()
	{
		Action action = callback;
		if (action != null)
		{
			callback = null;
			action();
		}
	}
}

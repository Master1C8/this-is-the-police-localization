using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class SandboxStartWindow : BaseWindow
{
	[SerializeField]
	private RectTransform ShiftAGrid;

	[SerializeField]
	private RectTransform ShiftBGrid;

	[SerializeField]
	private EmployeeCard CardTemplate;

	[SerializeField]
	private ConfirmationWindow ConfirmationWindow;

	[SerializeField]
	private RenameEmployeeWindow RenameWindow;

	private Action openCallback;

	private bool isProceeding;

	private List<EmployeeCard> cards = new List<EmployeeCard>();

	public void Show(Action callback)
	{
		openCallback = callback;
		base.Open();
		Initialize();
	}

	public void Proceed()
	{
		if (isProceeding)
		{
			return;
		}
		isProceeding = true;
		ConfirmationWindow.Show(TextDatabase.GetLocalizedText("SandboxStartConfirmationMessage"), delegate(bool accept)
		{
			if (accept)
			{
				ConfirmationWindow.Show(TextDatabase.GetLocalizedText("SandboxPokerMessage"), delegate(bool acceptPoker)
				{
					if (acceptPoker)
					{
						GameLevelManager.LoadLevel("Poker", checkpoint: false);
					}
					else
					{
						GameLevelManager.LoadLevel("Map", checkpoint: false);
					}
				});
			}
			else
			{
				isProceeding = false;
			}
		});
	}

	protected override void OnOpen()
	{
		if (openCallback != null)
		{
			openCallback();
		}
		base.OnOpen();
	}

	private void Initialize()
	{
		for (int num = GameManager.State.Employees.ShiftA.Count - 1; num >= 0; num--)
		{
			Employee employee = GameManager.State.Employees.ShiftA[num];
			AddEmployeeCard(employee, ShiftAGrid);
		}
		for (int num2 = GameManager.State.Employees.ShiftB.Count - 1; num2 >= 0; num2--)
		{
			Employee employee2 = GameManager.State.Employees.ShiftB[num2];
			AddEmployeeCard(employee2, ShiftBGrid);
		}
	}

	private void AddEmployeeCard(Employee employee, RectTransform grid)
	{
		EmployeeCard card = UnityEngine.Object.Instantiate(CardTemplate.gameObject).GetComponent<EmployeeCard>();
		card.transform.SetParent(grid);
		card.transform.localScale = Vector3.one;
		card.Initialize(employee);
		if (employee.CannotBeFiredOrKilled || Employee.IsMissionEmployee(employee.Id))
		{
			card.GetComponent<Button>().interactable = false;
		}
		else
		{
			AddOnClick(card.gameObject, delegate
			{
				RenameWindow.Show(card.Employee, delegate(bool accept)
				{
					if (accept)
					{
						card.Initialize(employee);
					}
				});
			});
		}
		cards.Add(card);
	}

	private void AddOnClick(GameObject obj, UnityAction callback)
	{
		Button component = obj.GetComponent<Button>();
		component.onClick.AddListener(callback);
	}
}

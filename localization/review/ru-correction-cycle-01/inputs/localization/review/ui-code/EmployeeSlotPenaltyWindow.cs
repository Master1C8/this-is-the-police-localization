using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class EmployeeSlotPenaltyWindow : BaseWindowSingleton<EmployeeSlotPenaltyWindow>
{
	[SerializeField]
	private GameObject NoEmptySlotsObject;

	[SerializeField]
	private GameObject EmptySlotsRoot;

	[SerializeField]
	private RectTransform SlotsGrid;

	[SerializeField]
	private GameObject CopSlotTemplate;

	[SerializeField]
	private GameObject DetectiveSlotTemplate;

	[SerializeField]
	private RectTransform ShiftAGrid;

	[SerializeField]
	private RectTransform ShiftBGrid;

	[SerializeField]
	private EmployeeCard CardTemplate;

	[SerializeField]
	private TextMeshProUGUI HintText;

	private Action callback;

	private int numToFire;

	private List<GameObject> slots = new List<GameObject>();

	private List<EmployeeCard> cards = new List<EmployeeCard>();

	public void Show(int numToFire, Action callback)
	{
		this.numToFire = numToFire;
		this.callback = callback;
		base.Open();
		Initialize();
	}

	protected override void OnClose()
	{
		base.OnClose();
		Action action = callback;
		if (action != null)
		{
			callback = null;
			action();
		}
	}

	private void Initialize()
	{
		HintText.text = string.Format(TextDatabase.GetLocalizedText("EmployeePenaltyHint"), numToFire);
		ClearAll();
		AddEmptySlots();
		FillTheEmployees();
	}

	private void AddEmptySlots()
	{
		if (GameManager.State.Employees.CopSlots - GameManager.State.Employees.NumCops <= 0 && GameManager.State.Employees.DetectivesSlots - GameManager.State.Employees.NumDetectives <= 0)
		{
			NoEmptySlotsObject.SetActive(value: true);
			EmptySlotsRoot.SetActive(value: false);
			return;
		}
		NoEmptySlotsObject.SetActive(value: false);
		EmptySlotsRoot.SetActive(value: true);
		for (int i = 0; i < GameManager.State.Employees.CopSlots - GameManager.State.Employees.NumCops; i++)
		{
			AddSlot(isDetective: false);
		}
		for (int j = 0; j < GameManager.State.Employees.DetectivesSlots - GameManager.State.Employees.NumDetectives; j++)
		{
			AddSlot(isDetective: true);
		}
	}

	private void AddSlot(bool isDetective)
	{
		GameObject gameObject = ((!isDetective) ? UnityEngine.Object.Instantiate(CopSlotTemplate) : UnityEngine.Object.Instantiate(DetectiveSlotTemplate));
		gameObject.transform.SetParent(SlotsGrid);
		AddOnClick(gameObject, delegate
		{
			if (isDetective)
			{
				GameManager.State.Employees.DetectivesSlots--;
			}
			else
			{
				GameManager.State.Employees.CopSlots--;
			}
			Close();
		});
		slots.Add(gameObject);
	}

	private void FillTheEmployees()
	{
		if (cards.Count <= 0)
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
				if (!card.Employee.IsFired)
				{
					GameManager.State.Employees.FireLegally(employee);
					if (employee.Type == ResourceTypes.Officer)
					{
						GameManager.State.Employees.CopSlots--;
					}
					else
					{
						GameManager.State.Employees.DetectivesSlots--;
					}
					card.Initialize(employee);
					numToFire--;
					if (numToFire == 0)
					{
						Close();
					}
				}
			});
		}
		cards.Add(card);
	}

	private void AddOnClick(GameObject obj, UnityAction callback)
	{
		Button component = obj.GetComponent<Button>();
		component.onClick.AddListener(callback);
	}

	private void ClearAll()
	{
		foreach (EmployeeCard card in cards)
		{
			UnityEngine.Object.Destroy(card.gameObject);
		}
		cards.Clear();
		foreach (GameObject slot in slots)
		{
			UnityEngine.Object.Destroy(slot);
		}
		slots.Clear();
	}
}

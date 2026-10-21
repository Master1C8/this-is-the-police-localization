using System;
using System.Collections.Generic;
using UnityEngine;

public class CopSelectionCardList : CardList
{
	[SerializeField]
	private ResourceCard EmployeeCardTemplate;

	[SerializeField]
	private bool CurrentShift;

	[Tooltip("The shift to use, if current shift is not selected")]
	[HideInInspectorBasedOn("CurrentShift", false)]
	[SerializeField]
	private Shifts Shift;

	private List<ResourceCard> cards = new List<ResourceCard>();

	public void Initialize(Func<Employee, bool> predicate)
	{
		base.gameObject.SetActive(value: true);
		ClearCards();
		InitializeCards(predicate);
	}

	public override void PutBack(ResourceCard card, bool withAnimation)
	{
		card.OnAddedToList();
		card.transform.localScale = new Vector3(1f, 1f, 1f);
		if (withAnimation)
		{
			card.gameObject.SetActive(value: false);
		}
		card.transform.SetParent(List);
		card.transform.localScale = Vector3.one;
		SortCards();
	}

	private void ClearCards()
	{
		foreach (ResourceCard card in cards)
		{
			UnityEngine.Object.Destroy(card.gameObject);
		}
		cards.Clear();
	}

	private void InitializeCards(Func<Employee, bool> predicate)
	{
		List<Employee> list = new List<Employee>();
		if (CurrentShift)
		{
			list.AddRange(GameManager.State.Employees.CurrentShift);
		}
		else if (Shift == Shifts.A)
		{
			list.AddRange(GameManager.State.Employees.ShiftA);
		}
		else
		{
			list.AddRange(GameManager.State.Employees.ShiftB);
		}
		list.Sort((Employee a, Employee b) => ((IComparable<Employee>)b).CompareTo(a));
		foreach (Employee item in list)
		{
			ResourceCard component = UnityEngine.Object.Instantiate(EmployeeCardTemplate.gameObject).GetComponent<ResourceCard>();
			component.AllowDragDropEvenIfBusy = true;
			component.GetComponent<EmployeeCard>().Initialize(item);
			component.transform.SetParent(List);
			component.transform.localScale = Vector3.one;
			component.gameObject.AddComponent<ScrollToSelectedItem>();
			if (predicate != null)
			{
				component.IsInteractable = predicate(item);
			}
			cards.Add(component);
		}
	}
}

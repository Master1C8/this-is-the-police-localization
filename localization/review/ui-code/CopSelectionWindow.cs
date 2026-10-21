using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CopSelectionWindow : BaseWindowSingleton<CopSelectionWindow>
{
	[SerializeField]
	private TextMeshProUGUI Title;

	[SerializeField]
	private TextMeshProUGUI Hint;

	[SerializeField]
	private ResourceSlot[] Slots;

	[SerializeField]
	private Button AcceptButton;

	[SerializeField]
	private CopSelectionCardList CurrentShift;

	[SerializeField]
	private CopSelectionCardList ShiftA;

	[SerializeField]
	private CopSelectionCardList ShiftB;

	private bool currentShift;

	private Func<Employee, bool> predicate;

	private Action<List<Employee>> callback;

	private List<Employee> sentCops = new List<Employee>();

	[ContextMenu("Show")]
	public void ShowTest()
	{
		Show("Test", "Test Hint", 3, currentShift: false, null, null);
	}

	public void Show(string title, string hint, int numCops, bool currentShift, Func<Employee, bool> predicate, Action<List<Employee>> callback)
	{
		this.callback = callback;
		this.predicate = predicate;
		this.currentShift = currentShift;
		sentCops.Clear();
		Open();
		Initialize(title, hint, numCops);
	}

	public bool AddCopToSlots(ResourceCard card)
	{
		for (int i = 0; i < Slots.Length; i++)
		{
			ResourceSlot resourceSlot = Slots[i];
			if (resourceSlot.gameObject.activeInHierarchy && resourceSlot.IsInteractable && !(resourceSlot.Card != null))
			{
				resourceSlot.PutCard(card);
				card.Deselect();
				return true;
			}
		}
		return false;
	}

	public bool RemoveCopFromSlots(ResourceCard card)
	{
		CardList cardList = null;
		if (currentShift)
		{
			cardList = CurrentShift;
		}
		else
		{
			Employee employee = card.Resource as Employee;
			cardList = ((employee.Shift != Shifts.A) ? ShiftB : ShiftA);
		}
		cardList.PutBack(card, withAnimation: false);
		return true;
	}

	public void Accept()
	{
		sentCops.Clear();
		for (int i = 0; i < Slots.Length; i++)
		{
			if (Slots[i].Card != null)
			{
				sentCops.Add(Slots[i].Card.Resource as Employee);
			}
		}
		Close();
	}

	protected override void OnClose()
	{
		callback(sentCops);
		callback = null;
	}

	protected override void Update()
	{
		base.Update();
		int num = 0;
		for (int i = 0; i < Slots.Length; i++)
		{
			if (Slots[i].Card != null)
			{
				num++;
			}
		}
		AcceptButton.interactable = num >= 1;
	}

	private void Initialize(string title, string hint, int numCops)
	{
		AcceptButton.interactable = false;
		Title.text = title;
		Hint.text = hint;
		for (int i = 0; i < Slots.Length; i++)
		{
			Slots[i].gameObject.SetActive(i < numCops);
		}
		if (currentShift)
		{
			CurrentShift.Initialize(predicate);
			return;
		}
		ShiftA.Initialize(predicate);
		ShiftB.Initialize(predicate);
	}

	private void ClearAll()
	{
		ResourceSlot[] slots = Slots;
		foreach (ResourceSlot resourceSlot in slots)
		{
			if (resourceSlot.Card != null)
			{
				UnityEngine.Object.Destroy(resourceSlot.ClearCard());
			}
		}
		CurrentShift.gameObject.SetActive(value: false);
		ShiftA.gameObject.SetActive(value: false);
		ShiftB.gameObject.SetActive(value: false);
	}
}

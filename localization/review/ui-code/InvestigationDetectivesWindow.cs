using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class InvestigationDetectivesWindow : BaseWindowSingleton<InvestigationDetectivesWindow>
{
	[SerializeField]
	private DetectiveCardList CardList;

	[SerializeField]
	private TextMeshProUGUI Title;

	[Space(20f)]
	[SerializeField]
	private EmployeeCard LeadDetectiveCard;

	[SerializeField]
	private Transform DetectivesListRoot;

	[SerializeField]
	private GameObject EmployeeCardTemplate;

	private Action closeCallback;

	[NonSerialized]
	private Investigation investigation;

	private List<ResourceCard> cards = new List<ResourceCard>();

	public void Show(Investigation investigation, Action callback)
	{
		closeCallback = callback;
		this.investigation = investigation;
		Open();
		Initialize();
	}

	public bool AddResource(ResourceCard card)
	{
		if (investigation.Detectives.Count >= 10)
		{
			return false;
		}
		if (!(card.Resource is Employee employee))
		{
			return false;
		}
		if (employee.IsWorkingOnACase || employee.Call != null || employee.TravelTimer > 0f)
		{
			return false;
		}
		card.DontShowFullTimerIfWorkingOnACase = true;
		card.Deselect();
		card.transform.SetParent(DetectivesListRoot);
		card.transform.localScale = Vector3.one;
		card.transform.rotation = Quaternion.identity;
		if (!cards.Contains(card))
		{
			investigation.AddDetective(card.Resource as Employee);
			cards.Add(card);
		}
		return true;
	}

	public void RemoveAllDetectives()
	{
		while (cards.Count > 0)
		{
			RemoveResource(cards[0]);
		}
	}

	public bool RemoveResource(ResourceCard card)
	{
		CardList.PutBack(card, withAnimation: true);
		return true;
	}

	public override void Close()
	{
		closeCallback();
		CardList.Hide(delegate
		{
			base.Close();
		});
	}

	protected override void OnClose()
	{
		ClearAll();
		base.OnClose();
	}

	protected override void OnOpen()
	{
		base.OnOpen();
		List<Employee> list = new List<Employee>();
		list.Add(investigation.LeadDetective);
		list.AddRange(investigation.Detectives);
		CardList.Show(OnCardDropped, list);
	}

	private void Initialize()
	{
		Title.text = investigation.Title;
		LeadDetectiveCard.Initialize(investigation.LeadDetective);
		foreach (Employee detective in investigation.Detectives)
		{
			AddCopCard(detective, DetectivesListRoot);
		}
	}

	private void OnCardDropped(ResourceCard card)
	{
		investigation.RemoveDetective(card.Resource as Employee);
		card.DontShowFullTimerIfWorkingOnACase = false;
		cards.Remove(card);
	}

	private void AddCopCard(Employee cop, Transform list)
	{
		ResourceCard component = UnityEngine.Object.Instantiate(EmployeeCardTemplate).GetComponent<ResourceCard>();
		component.DontShowFullTimerIfWorkingOnACase = true;
		component.SetListElementSize(1f);
		component.transform.SetParent(list);
		component.transform.localScale = Vector3.one;
		component.GetComponent<EmployeeCard>().Initialize(cop);
		cards.Add(component);
	}

	private void ClearAll()
	{
		for (int i = 0; i < cards.Count; i++)
		{
			UnityEngine.Object.Destroy(cards[i].gameObject);
		}
		cards.Clear();
	}
}

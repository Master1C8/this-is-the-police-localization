using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LabourMarketTab : MonoBehaviour
{
	[SerializeField]
	private CandidateCard CandidateCardTemplate;

	[SerializeField]
	private RectTransform Grid;

	[SerializeField]
	private TextMeshProUGUI CopSlots;

	[SerializeField]
	private TextMeshProUGUI DetectiveSlots;

	private List<CandidateCard> cards = new List<CandidateCard>();

	public event HireDelegate OnHired;

	private void OnEnable()
	{
		FillList();
		UpdateSlots();
	}

	private void FillList()
	{
		if (cards.Count > 0)
		{
			return;
		}
		List<Employee> candidates = GameManager.State.Employees.Candidates.Candidates;
		for (int num = candidates.Count - 1; num >= 0; num--)
		{
			CandidateCard component = Object.Instantiate(CandidateCardTemplate.gameObject).GetComponent<CandidateCard>();
			component.Initialize(candidates[num], delegate
			{
				UpdateSlots();
				if (this.OnHired != null)
				{
					this.OnHired();
				}
			});
			component.transform.SetParent(Grid);
			component.GetComponent<Button>().interactable = false;
			cards.Add(component);
		}
	}

	private void UpdateSlots()
	{
		int numCops = GameManager.State.Employees.NumCops;
		int numDetectives = GameManager.State.Employees.NumDetectives;
		CopSlots.text = GameManager.State.Employees.NumCops + "/" + GameManager.State.Employees.CopSlots;
		DetectiveSlots.text = numDetectives + "/" + GameManager.State.Employees.DetectivesSlots;
		bool flag = numCops < GameManager.State.Employees.CopSlots;
		bool flag2 = numDetectives < GameManager.State.Employees.DetectivesSlots;
		for (int i = 0; i < cards.Count; i++)
		{
			cards[i].UpdatePoliticalView();
			Employee employee = cards[i].Employee;
			bool flag3 = GameManager.State.Employees.IsHired(employee);
			if (employee.Type == ResourceTypes.Officer)
			{
				cards[i].GetComponent<Button>().interactable = flag && !flag3;
			}
			else if (employee.Type == ResourceTypes.Detective)
			{
				cards[i].GetComponent<Button>().interactable = flag2 && !flag3;
			}
		}
		Grid.GetComponent<UIGroupNavigation>().ForceFixNavigation();
	}
}

using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CaseClosedWindow : BaseWindowSingleton<CaseClosedWindow>
{
	[Space(20f)]
	[SerializeField]
	private TextMeshProUGUI Title;

	[SerializeField]
	private Image CrimeImage;

	[SerializeField]
	private TextMeshProUGUI ReportTitle;

	[SerializeField]
	private TextMeshProUGUI ReportText;

	[SerializeField]
	private Color GoodColor = Color.green;

	[SerializeField]
	private Color BadColor = Color.red;

	[SerializeField]
	[Space(20f)]
	private EmployeeCard LeadDetectiveCard;

	[SerializeField]
	private Transform DetectivesListRoot;

	[SerializeField]
	private GameObject EmployeeCardTemplate;

	[SerializeField]
	private AudioSource ProfessionalityUpSound;

	[SerializeField]
	private AudioSource ProfessionalityDownSound;

	[NonSerialized]
	private Investigation investigation;

	private Action callback;

	private List<GameObject> cards = new List<GameObject>();

	private List<EmployeeCardReport> reportCards = new List<EmployeeCardReport>();

	private bool changeUp;

	private bool changeDown;

	public void Show(Investigation investigation, Action callback)
	{
		this.callback = callback;
		this.investigation = investigation;
		investigation.ShownResult = true;
		Open();
		StartCoroutine(Initialize());
	}

	protected override void OnClose()
	{
		base.OnClose();
		callback();
		ShowGangReport();
	}

	private void ShowGangReport()
	{
		if (investigation.Gang != null && !investigation.WillOpenGangInvestigation)
		{
			BaseWindowSingleton<GangScreen>.Instance.Show(investigation.Gang);
		}
	}

	private IEnumerator Initialize()
	{
		ClearAll();
		Title.text = investigation.Title;
		CrimeImage.sprite = investigation.Image;
		ReportText.transform.parent.gameObject.SetActive(value: true);
		if (investigation.AllSuspectsCaught)
		{
			ReportTitle.text = TextDatabase.GetLocalizedText("InvestigationSuccessTitle");
			ReportTitle.color = GoodColor;
			ReportText.text = TextDatabase.GetLocalizedText("InvestigationSuccessText");
		}
		else
		{
			ReportTitle.text = TextDatabase.GetLocalizedText("InvestigationFailTitle");
			ReportTitle.color = BadColor;
			if (investigation.SuspectHasEscaped)
			{
				ReportText.text = TextDatabase.GetLocalizedText("InvestigationFailSuspectEscaped");
			}
			else if (investigation.GangInvestigationClosed)
			{
				ReportText.text = TextDatabase.GetLocalizedText("InvestigationFailGangClosed");
			}
			else
			{
				ReportText.text = TextDatabase.GetLocalizedText("InvestigationFailGangNoDetectives");
			}
		}
		LeadDetectiveCard.Initialize(investigation.LeadDetective);
		if (!investigation.LeadDetective.IsDead && investigation.CaseClosedProfessionalismChanges != null)
		{
			ProfessionalismChange change = investigation.CaseClosedProfessionalismChanges[investigation.LeadDetective.Id];
			LeadDetectiveCard.GetComponent<EmployeeCardReport>().InitializeProfessionalism(change.Original, change.Change);
			if (change.Change > 0)
			{
				changeUp = true;
			}
			if (change.Change < 0)
			{
				changeUp = true;
			}
		}
		foreach (DetectiveAssist assist in investigation.DetectiveAssists)
		{
			Employee detective = GameManager.State.Employees[assist.Id];
			if (!detective.IsDead && !detective.IsFired && !detective.IsUnderInvestigation && detective != investigation.LeadDetective)
			{
				AddCopCard(detective);
			}
		}
		if (investigation.DeadDetectives != null)
		{
			foreach (Employee detective2 in investigation.DeadDetectives)
			{
				if (detective2 != investigation.LeadDetective)
				{
					AddCopCard(detective2);
				}
			}
		}
		yield return new WaitForSeconds(1f);
		PlayProfessionalismAnimation();
	}

	private void ClearAll()
	{
		foreach (GameObject card in cards)
		{
			UnityEngine.Object.Destroy(card);
		}
		cards.Clear();
		reportCards.Clear();
		ReportText.transform.parent.gameObject.SetActive(value: false);
		changeUp = (changeDown = false);
	}

	private void AddCopCard(Employee cop)
	{
		EmployeeCard component = UnityEngine.Object.Instantiate(EmployeeCardTemplate).GetComponent<EmployeeCard>();
		component.transform.SetParent(DetectivesListRoot);
		component.transform.localScale = Vector3.one;
		component.Initialize(cop);
		cards.Add(component.gameObject);
		EmployeeCardReport component2 = component.GetComponent<EmployeeCardReport>();
		if (investigation.CaseClosedProfessionalismChanges != null && investigation.CaseClosedProfessionalismChanges.TryGetValue(cop.Id, out var value))
		{
			component2.InitializeProfessionalism(value.Original, value.Change);
			reportCards.Add(component2);
			if (value.Change > 0)
			{
				changeUp = true;
			}
			if (value.Change < 0)
			{
				changeUp = true;
			}
		}
	}

	private bool PlayProfessionalismAnimation()
	{
		LeadDetectiveCard.GetComponent<EmployeeCardReport>().PlayProfessionalismAnimation();
		foreach (EmployeeCardReport reportCard in reportCards)
		{
			reportCard.PlayProfessionalismAnimation();
		}
		if (changeUp)
		{
			ProfessionalityUpSound.Play();
		}
		else if (changeDown)
		{
			ProfessionalityDownSound.Play();
		}
		return changeUp || changeDown;
	}
}

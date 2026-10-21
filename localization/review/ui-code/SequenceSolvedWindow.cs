using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class SequenceSolvedWindow : BaseWindowSingleton<SequenceSolvedWindow>
{
	[SerializeField]
	private TextMeshProUGUI Message;

	[SerializeField]
	private GameObject SuspectItemTemplate;

	[SerializeField]
	private Transform SuspectList;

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
		Open();
		StartCoroutine(Initialize());
	}

	private IEnumerator Initialize()
	{
		ClearAll();
		if (investigation.NumSuspects == 1)
		{
			Message.text = TextDatabase.GetLocalizedText("SuspectListMessageSigular");
		}
		else
		{
			Message.text = TextDatabase.GetLocalizedText("SuspectListMessagePlural");
		}
		for (int i = 0; i < investigation.NumSuspects; i++)
		{
			TextMeshProUGUI item = UnityEngine.Object.Instantiate(SuspectItemTemplate).GetComponent<TextMeshProUGUI>();
			item.text = "- " + investigation.SuspectNames[i];
			if (investigation.SuspectDescriptions != null)
			{
				item.text = item.text + ", " + investigation.SuspectDescriptions[i];
			}
			item.transform.SetParent(SuspectList);
			item.transform.localScale = new Vector3(1f, 1f, 1f);
		}
		LeadDetectiveCard.Initialize(investigation.LeadDetective);
		if (investigation.SequenceFinishedProfessionalismChanges.TryGetValue(investigation.LeadDetective.Id, out var change))
		{
			LeadDetectiveCard.GetComponent<EmployeeCardReport>().InitializeProfessionalism(change.Original, change.Change);
		}
		if (change.Change > 0)
		{
			changeUp = true;
		}
		if (change.Change < 0)
		{
			changeUp = true;
		}
		foreach (DetectiveAssist pair in investigation.DetectiveAssists)
		{
			Employee detective = GameManager.State.Employees[pair.Id];
			if (!detective.IsDead && !detective.IsFired && !detective.IsUnderInvestigation && detective != investigation.LeadDetective)
			{
				AddCopCard(detective);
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
		foreach (Transform suspect in SuspectList)
		{
			suspect.gameObject.SetActive(value: false);
			UnityEngine.Object.Destroy(suspect.gameObject);
		}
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
		changeUp = (changeDown = false);
		if (investigation.SequenceFinishedProfessionalismChanges.TryGetValue(cop.Id, out var value))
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

	protected override void OnClose()
	{
		base.OnClose();
		if (callback != null)
		{
			callback();
		}
		callback = null;
	}
}

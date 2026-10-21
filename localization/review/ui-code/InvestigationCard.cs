using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class InvestigationCard : MonoBehaviour
{
	[SerializeField]
	private TextMeshProUGUI Title;

	[SerializeField]
	private GameObject InfoObject;

	[SerializeField]
	private GameObject CaseSolvedObject;

	[SerializeField]
	private TextMeshProUGUI NumFrames;

	[SerializeField]
	private Image[] Portraits;

	[SerializeField]
	private TextMeshProUGUI ExtraDetectivesCount;

	[SerializeField]
	private Material GrayscaleMaterial;

	[Space(20f)]
	[SerializeField]
	private GameObject DetailsButton;

	[SerializeField]
	private GameObject DetectivesButton;

	[SerializeField]
	private GameObject ArchiveButton;

	[SerializeField]
	private GameObject ArrestButton;

	[NonSerialized]
	private Investigation investigation;

	public void Initialize(Investigation investigation)
	{
		this.investigation = investigation;
		Initialize();
	}

	private void Initialize()
	{
		Title.text = investigation.Title;
		if (investigation.SequenceIsSolved)
		{
			CaseSolvedObject.SetActive(value: true);
			InfoObject.SetActive(value: false);
		}
		else
		{
			CaseSolvedObject.SetActive(value: false);
			InfoObject.SetActive(value: true);
			NumFrames.text = investigation.FramesFound.Count.ToString();
		}
		Image image = Portraits[0];
		if (investigation.LeadDetective != null)
		{
			image.gameObject.SetActive(value: true);
			image.transform.parent.GetComponent<Image>().color = investigation.LeadDetective.GetKnownPoliticalView(isCandidate: false).GetColor();
			image.sprite = investigation.LeadDetective.Portrait;
		}
		else
		{
			image.gameObject.SetActive(value: false);
		}
		List<Employee> list = new List<Employee>();
		if (!investigation.SequenceIsSolved)
		{
			list.AddRange(investigation.Detectives);
		}
		for (int i = 0; i < Portraits.Length - 1; i++)
		{
			Image image2 = Portraits[i + 1];
			if (list.Count > i)
			{
				image2.gameObject.SetActive(value: true);
				image2.transform.parent.GetComponent<Image>().color = list[i].GetKnownPoliticalView(isCandidate: false).GetColor();
				image2.sprite = list[i].Portrait;
			}
			else
			{
				image2.gameObject.SetActive(value: false);
				image2.transform.parent.GetComponent<Image>().color = PoliticalViewTypes.Neutral.GetColor();
			}
		}
		if (list.Count > Portraits.Length - 1)
		{
			Image image3 = Portraits[Portraits.Length - 1];
			image3.gameObject.SetActive(value: false);
			image3.transform.parent.GetComponent<Image>().color = PoliticalViewTypes.Neutral.GetColor();
			ExtraDetectivesCount.gameObject.SetActive(value: true);
			ExtraDetectivesCount.text = "+" + (list.Count - (Portraits.Length - 2));
		}
		else
		{
			ExtraDetectivesCount.gameObject.SetActive(value: false);
		}
		DetailsButton.SetActive(!investigation.SequenceIsSolved);
		DetectivesButton.SetActive(!investigation.SequenceIsSolved);
		ArchiveButton.SetActive(!investigation.SequenceIsSolved);
		ArrestButton.SetActive(investigation.SequenceIsSolved);
	}

	public void ShowDetails()
	{
		BaseWindowSingleton<InvestigationScreen>.Instance.Show(investigation, delegate
		{
			Initialize(investigation);
		});
	}

	public void ShowDetectives()
	{
		BaseWindowSingleton<InvestigationDetectivesWindow>.Instance.Show(investigation, delegate
		{
			Initialize(investigation);
		});
	}

	public void Archive()
	{
		investigation.Archive();
		GetComponent<Button>().interactable = false;
		Image[] componentsInChildren = GetComponentsInChildren<Image>();
		foreach (Image image in componentsInChildren)
		{
			image.material = GrayscaleMaterial;
		}
		LayoutUtils.SelectNextObjectInSiblings(base.transform);
		GetComponentInParent<UIGroupNavigation>().ForceFixNavigation();
	}

	public void ArrestTheSuspects()
	{
		BaseWindowSingleton<InvestigationsWindow>.Instance.Close();
	}
}

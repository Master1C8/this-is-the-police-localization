using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class InvestigationReportWindow : BaseWindowSingleton<InvestigationReportWindow>
{
	[SerializeField]
	private TextMeshProUGUI Title;

	[SerializeField]
	private Image Image;

	[SerializeField]
	private GameObject FromFieldRoot;

	[SerializeField]
	private TextMeshProUGUI From;

	[SerializeField]
	private TextMeshProUGUI Message;

	[SerializeField]
	private InvestigationFrame FrameTemplate;

	[SerializeField]
	private EmployeeCard CardTemplate;

	[SerializeField]
	private Transform List;

	[SerializeField]
	private GenericTutorialWindow TutorialWindow;

	[NonSerialized]
	private Investigation investigation;

	private bool tutorialShown;

	private List<GameObject> items = new List<GameObject>();

	public void Show(Investigation investigation)
	{
		this.investigation = investigation;
		Open();
		Initialize();
	}

	protected override void OnOpen()
	{
		base.OnOpen();
		ShowTutorial();
	}

	private void ShowTutorial()
	{
		if (GameSettings.Current.Tutorial.IsEnabled && GameManager.State.Day == GameParametersDatabase.Instance.InvestigationIntroductionDay && !tutorialShown && !GameManager.State.IsSandbox)
		{
			tutorialShown = true;
			TutorialWindow.Show();
		}
	}

	public void OpenInvestigationScreen()
	{
		Close();
		BaseWindowSingleton<InvestigationScreen>.Instance.Show(investigation);
	}

	private void Initialize()
	{
		Title.text = investigation.Title;
		Image.sprite = investigation.Image;
		if (investigation.Result == InvestigationResults.DetectiveDies)
		{
			FromFieldRoot.SetActive(value: false);
			if (investigation.DeadDetectives.Count == 1)
			{
				Message.text = TextDatabase.GetLocalizedText("InvestigationReportDeath");
			}
			else
			{
				Message.text = TextDatabase.GetLocalizedText("InvestigationReportDeaths");
			}
			{
				foreach (Employee deadDetective in investigation.DeadDetectives)
				{
					EmployeeCard component = UnityEngine.Object.Instantiate(CardTemplate.gameObject).GetComponent<EmployeeCard>();
					component.Initialize(deadDetective);
					component.transform.SetParent(List);
					component.transform.localScale = Vector3.one;
					items.Add(component.gameObject);
				}
				return;
			}
		}
		FromFieldRoot.SetActive(value: true);
		From.text = string.Format(TextDatabase.GetLocalizedText("InvestigationReportFromField"), investigation.LeadDetective.Surname);
		if (investigation.NewFramesThisDay.Count == 0)
		{
			Message.text = TextDatabase.GetLocalizedText("InvestigationReportNoNewFrames");
			return;
		}
		Message.text = string.Format(TextDatabase.GetLocalizedText("InvestigationReportNewFrames"), investigation.NewFramesThisDay.Count);
		foreach (int item in investigation.NewFramesThisDay)
		{
			InvestigationFrame component2 = UnityEngine.Object.Instantiate(FrameTemplate.gameObject).GetComponent<InvestigationFrame>();
			component2.InitializeFrame(investigation, item, isNew: false, canMove: false);
			component2.transform.SetParent(List);
			component2.transform.localScale = Vector3.one;
			items.Add(component2.gameObject);
		}
	}

	protected override void OnClose()
	{
		foreach (GameObject item in items)
		{
			UnityEngine.Object.Destroy(item);
		}
		items.Clear();
	}
}

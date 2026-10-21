using System.Collections;
using System.Collections.Generic;
using SVGImporter;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.UI.Extensions;

public class SideQuestReportWindow : BaseWindowSingleton<SideQuestReportWindow>
{
	[SerializeField]
	private TextMeshProUGUI Title;

	[SerializeField]
	private SVGImage Image;

	[SerializeField]
	private TextMeshProUGUI Message;

	[SerializeField]
	private EmployeeCard EmployeeCardTemplate;

	[SerializeField]
	private Transform CardsRoot;

	[SerializeField]
	private Accordion Accordion;

	[SerializeField]
	private AccordionElement CardsAccordion;

	[SerializeField]
	private AccordionElement ChoiceAccordion;

	[SerializeField]
	private TextMeshProUGUI ChoiceMessage;

	[SerializeField]
	private TextMeshProUGUI CloseButtonText;

	[SerializeField]
	private UIGroupNavigation ButtonsGroup;

	private SideQuest sideQuest;

	private bool playingAnimation;

	private bool shouldSkip;

	private Dictionary<Employee, EmployeeCardReport> cards = new Dictionary<Employee, EmployeeCardReport>();

	private List<EmployeeCardReport> drunkCards = new List<EmployeeCardReport>();

	private List<EmployeeCardReport> energyCards = new List<EmployeeCardReport>();

	private List<EmployeeCardReport> professionalismCards = new List<EmployeeCardReport>();

	private List<EmployeeCardReport> promotionCards = new List<EmployeeCardReport>();

	private List<EmployeeCardReport> academyCards = new List<EmployeeCardReport>();

	public void Show(SideQuest sideQuest)
	{
		Open();
		this.sideQuest = sideQuest;
		StartCoroutine(Initialize());
	}

	public override void Close()
	{
		if (playingAnimation)
		{
			shouldSkip = true;
		}
		else if (sideQuest.Id == "SIDE0024")
		{
			Employee employee = sideQuest.AllocatedResources[0] as Employee;
			Employee employee2 = sideQuest.AllocatedResources[1] as Employee;
			ChoiceMessage.text = string.Format(TextDatabase.GetLocalizedText("SideQuest24ChoiceText"), employee.Surname, employee2.Surname);
			Accordion.transition = Accordion.Transition.Tween;
			CardsAccordion.isOn = false;
			ChoiceAccordion.isOn = true;
			ButtonsGroup.Activate(autoActivate: true);
		}
		else
		{
			base.Close();
		}
	}

	public void OnYes()
	{
		foreach (Employee allocatedResource in sideQuest.AllocatedResources)
		{
			GameManager.State.Deputy.SendToAcademy(allocatedResource, free: true, 4);
			allocatedResource.Stay();
		}
		base.Close();
	}

	public void OnNo()
	{
		base.Close();
	}

	protected override void OnClose()
	{
		base.OnClose();
		ClearAll();
		if (sideQuest.Money > 0)
		{
			BaseWindowSingleton<MoneyRecievedWindow>.Instance.Show(TextDatabase.GetLocalizedText("SideQuestMoneyTitle"), sideQuest.Name, sideQuest.MoneyMessage, "Messages/IllegalMoney", sideQuest.Money, "Sounds/Illegal Money", sideQuest.ResultsShown);
		}
		else
		{
			sideQuest.ResultsShown();
		}
		if (sideQuest.Id == GameParametersDatabase.Instance.PaddyWagonSideQuest)
		{
			GameManager.State.PaddyWagon.IsActivated = true;
			MapCardList.Instance.AddPaddyWagonCard();
		}
	}

	private IEnumerator Initialize()
	{
		CloseButtonText.text = TextDatabase.GetLocalizedText("Skip");
		playingAnimation = true;
		shouldSkip = false;
		ButtonsGroup.Deactivate();
		Accordion.transition = Accordion.Transition.Instant;
		CardsAccordion.isOn = true;
		ChoiceAccordion.isOn = false;
		Title.text = sideQuest.Title;
		Image.vectorGraphics = sideQuest.VectorImage;
		Message.transform.parent.gameObject.SetActive(!string.IsNullOrEmpty(sideQuest.ResultText));
		Message.text = sideQuest.ResultText;
		foreach (Employee cop in sideQuest.LeavingEmployees)
		{
			AddCard(cop);
		}
		foreach (Employee cop2 in sideQuest.NoComebackEmployees)
		{
			AddCard(cop2);
		}
		foreach (Employee cop3 in sideQuest.DeadEmployees)
		{
			AddCard(cop3);
		}
		foreach (KeyValuePair<string, SideQuest.EmployeeChange> change2 in sideQuest.Changes)
		{
			SideQuest.EmployeeChange change = change2.Value;
			AddCard(change);
		}
		foreach (Employee cop4 in sideQuest.AllocatedResources)
		{
			if (!cards.ContainsKey(cop4))
			{
				AddCard(cop4);
			}
		}
		yield return StartCoroutine(WaitForSecondsOrSkip(1f));
		if (drunkCards.Count > 0)
		{
			foreach (EmployeeCardReport card in drunkCards)
			{
				card.PlayDrunkAnimation();
			}
			yield return StartCoroutine(WaitForSecondsOrSkip(1f));
		}
		if (academyCards.Count > 0)
		{
			foreach (EmployeeCardReport card2 in academyCards)
			{
				card2.PlayAcademyAnimation();
			}
			yield return StartCoroutine(WaitForSecondsOrSkip(1f));
		}
		if (energyCards.Count > 0)
		{
			foreach (EmployeeCardReport card3 in energyCards)
			{
				card3.PlayEnergyAnimation();
			}
			yield return StartCoroutine(WaitForSecondsOrSkip(1f));
		}
		if (promotionCards.Count > 0)
		{
			foreach (EmployeeCardReport card4 in promotionCards)
			{
				PlayPromotionAnimation(card4);
			}
			yield return StartCoroutine(WaitForSecondsOrSkip(1f));
		}
		if (professionalismCards.Count > 0)
		{
			foreach (EmployeeCardReport card5 in professionalismCards)
			{
				card5.PlayProfessionalismAnimation();
			}
			yield return StartCoroutine(WaitForSecondsOrSkip(1f));
		}
		yield return StartCoroutine(WaitForSecondsOrSkip(0.5f));
		playingAnimation = false;
		if (sideQuest.Id == "SIDE0024")
		{
			CloseButtonText.text = TextDatabase.GetLocalizedText("Proceed");
		}
		else
		{
			CloseButtonText.text = TextDatabase.GetLocalizedText("Close");
		}
	}

	private IEnumerator WaitForSecondsOrSkip(float timeToWait)
	{
		while (!shouldSkip)
		{
			yield return 0;
			timeToWait -= Time.deltaTime;
			if (timeToWait <= 0f)
			{
				break;
			}
		}
	}

	private EmployeeCardReport AddCard(Employee cop)
	{
		if (cards.TryGetValue(cop, out var value))
		{
			return value;
		}
		value = Object.Instantiate(EmployeeCardTemplate.gameObject).GetComponent<EmployeeCardReport>();
		value.transform.SetParent(CardsRoot);
		value.transform.localScale = new Vector3(1f, 1f, 1f);
		value.GetComponent<EmployeeCard>().Initialize(cop);
		if (cop.IsStayingOnCall)
		{
			value.GetComponent<Button>().interactable = false;
		}
		cards[cop] = value;
		return value;
	}

	private void AddCard(SideQuest.EmployeeChange change)
	{
		EmployeeCardReport employeeCardReport = AddCard(change.Cop);
		if (change.GotDrunk)
		{
			employeeCardReport.InitializeDrunkAnimation();
			drunkCards.Add(employeeCardReport);
		}
		if (change.SentToAcademy)
		{
			employeeCardReport.InitializeAcademyAnimation();
			academyCards.Add(employeeCardReport);
		}
		if (change.NewEnergy != change.OriginalEnergy)
		{
			employeeCardReport.InitializeEnergyAnimation(change.OriginalEnergy, change.NewEnergy);
			energyCards.Add(employeeCardReport);
		}
		if (change.Promoted)
		{
			promotionCards.Add(employeeCardReport);
			Debug.Log("Adding to promoted: " + employeeCardReport.Employee.Surname);
			employeeCardReport.GetComponent<EmployeeCard>().SetBadges(employeeCardReport.Employee.Badges - 1);
		}
		if (change.PChange != 0)
		{
			employeeCardReport.InitializeProfessionalism(change.OriginalP, change.PChange);
			professionalismCards.Add(employeeCardReport);
		}
	}

	private void PlayPromotionAnimation(EmployeeCardReport card)
	{
		card.PlayBadgeAnimation(delegate
		{
			Debug.Log("Setting badges of " + card.Employee.Surname + " to " + card.Employee.Badges);
			card.GetComponent<EmployeeCard>().SetBadges(card.Employee.Badges);
		});
	}

	private void ClearAll()
	{
		for (int i = 0; i < CardsRoot.childCount; i++)
		{
			Object.Destroy(CardsRoot.GetChild(i).gameObject);
		}
		cards.Clear();
	}
}

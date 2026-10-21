using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.UI.Extensions;

public class PokerInvitationWindow : BaseWindowSingleton<PokerInvitationWindow>
{
	[SerializeField]
	[Space(20f)]
	private Accordion Accordion;

	[SerializeField]
	private UIGroupNavigation YesNoGroup;

	[SerializeField]
	private AccordionElement YesNoAccordion;

	[SerializeField]
	private UIGroupNavigation LimitGroup;

	[SerializeField]
	private AccordionElement LimitAccordion;

	[SerializeField]
	private Button YesButton;

	[SerializeField]
	private GameObject NotEnoughMoney;

	[SerializeField]
	private Button LimitButton1;

	[SerializeField]
	private TextMeshProUGUI LimitText1;

	[SerializeField]
	private Button LimitButton2;

	[SerializeField]
	private TextMeshProUGUI LimitText2;

	[SerializeField]
	private Button LimitButton3;

	[SerializeField]
	private TextMeshProUGUI LimitText3;

	private bool choseToCome;

	private bool choseLimit;

	public override void Open()
	{
		base.Open();
		Accordion.transition = Accordion.Transition.Instant;
		YesNoAccordion.isOn = true;
		LimitAccordion.isOn = false;
		choseToCome = false;
		choseLimit = false;
		int money = GameManager.State.Jack.Money;
		YesButton.interactable = money >= GameParametersDatabase.Instance.PokerLimit1;
		NotEnoughMoney.SetActive(!YesButton.interactable);
		LimitText1.text = "$" + GameParametersDatabase.Instance.PokerLimit1;
		LimitButton1.interactable = money >= GameParametersDatabase.Instance.PokerLimit1;
		LimitText2.text = "$" + GameParametersDatabase.Instance.PokerLimit2;
		LimitButton2.interactable = money >= GameParametersDatabase.Instance.PokerLimit2;
		LimitText3.text = "$" + GameParametersDatabase.Instance.PokerLimit3;
		LimitButton3.interactable = money >= GameParametersDatabase.Instance.PokerLimit3;
	}

	public void OnYes()
	{
		if (!choseToCome)
		{
			choseToCome = true;
			GameManager.State.LabourUnion.IsPokerNight = true;
			Accordion.transition = Accordion.Transition.Tween;
			YesNoAccordion.isOn = false;
			LimitAccordion.isOn = true;
			LimitGroup.Activate(autoActivate: true);
		}
	}

	public void OnNo()
	{
		if (!choseToCome)
		{
			GameManager.State.LabourUnion.IsPokerNight = false;
			choseToCome = true;
			Close();
		}
	}

	public void OnLimit(int index)
	{
		if (!choseLimit)
		{
			choseLimit = true;
			switch (index)
			{
			case 1:
				GameManager.State.Jack.Money -= GameParametersDatabase.Instance.PokerLimit1;
				GameManager.State.LabourUnion.PokerLimit = GameParametersDatabase.Instance.PokerLimit1;
				break;
			case 2:
				GameManager.State.Jack.Money -= GameParametersDatabase.Instance.PokerLimit2;
				GameManager.State.LabourUnion.PokerLimit = GameParametersDatabase.Instance.PokerLimit2;
				break;
			case 3:
				GameManager.State.Jack.Money -= GameParametersDatabase.Instance.PokerLimit3;
				GameManager.State.LabourUnion.PokerLimit = GameParametersDatabase.Instance.PokerLimit3;
				break;
			default:
				throw new ApplicationException("Invalid limit index");
			}
			Invoke("Close", 1f);
		}
	}
}

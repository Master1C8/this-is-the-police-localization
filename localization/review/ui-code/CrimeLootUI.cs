using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.UI.Extensions;

public class CrimeLootUI : MonoBehaviour
{
	[SerializeField]
	private TextMeshProUGUI LootMessage;

	[SerializeField]
	private Button CloseButton;

	[SerializeField]
	private UIGroupNavigation ButtonsGroup;

	[SerializeField]
	private Button GiveToMafiaButton;

	[SerializeField]
	private Button BringToStationButton;

	[SerializeField]
	private Accordion Accordion;

	[SerializeField]
	private AccordionElement ResourcesAccordion;

	[SerializeField]
	private AccordionElement LootMessageAccordion;

	[SerializeField]
	private Animator TitleAnimator;

	private Loot loot;

	private int LootTitleAnimParam = Animator.StringToHash("IsShowingLoot");

	private Action callback;

	private bool shouldHide = true;

	public void Show(Loot loot, Action callback)
	{
		this.loot = loot;
		this.callback = callback;
		LootMessage.text = string.Format(TextDatabase.GetLocalizedText("LootFoundMessage"), "<b>" + loot.Name + "</b>");
		Accordion.transition = Accordion.Transition.Tween;
		ResourcesAccordion.isOn = false;
		LootMessageAccordion.isOn = true;
		GiveToMafiaButton.gameObject.SetActive(value: true);
		BringToStationButton.gameObject.SetActive(value: true);
		CloseButton.interactable = false;
		GiveToMafiaButton.interactable = !GameManager.State.OfficialInvestigation && !GameManager.State.Mafia.IsEliminated;
		BringToStationButton.interactable = true;
		TitleAnimator.SetBool(LootTitleAnimParam, value: true);
		ButtonsGroup.Activate(autoActivate: true);
	}

	public void BringToStation()
	{
		callback();
	}

	public void GiveToMafiaForSale()
	{
		GameManager.State.Mafia.GiveLootToSell(loot);
		callback();
	}

	private void OnEnable()
	{
		shouldHide = true;
	}

	private void OnDisable()
	{
		Hide();
	}

	private void Update()
	{
		if (shouldHide)
		{
			Hide();
			shouldHide = false;
		}
	}

	private void Hide()
	{
		Accordion.transition = Accordion.Transition.Instant;
		ResourcesAccordion.isOn = true;
		LootMessageAccordion.isOn = false;
		ButtonsGroup.Deactivate();
		CloseButton.interactable = true;
		GiveToMafiaButton.interactable = false;
		BringToStationButton.interactable = false;
		GiveToMafiaButton.gameObject.SetActive(value: false);
		BringToStationButton.gameObject.SetActive(value: false);
	}
}

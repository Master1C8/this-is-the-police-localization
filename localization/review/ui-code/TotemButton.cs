using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TotemButton : ListUIItem
{
	[SerializeField]
	private Image Icon;

	[Space(20f)]
	[SerializeField]
	private TextMeshProUGUI Title;

	[SerializeField]
	private TextMeshProUGUI Description;

	[SerializeField]
	private TextMeshProUGUI Price;

	[SerializeField]
	private TotemTypes TotemType;

	[SerializeField]
	private Animator ConfirmationPanel;

	[SerializeField]
	private TextMeshProUGUI ConfirmationText;

	private int price;

	private Button button;

	private List<Button> deactivatedItems = new List<Button>();

	private static int IsVisibleHash = Animator.StringToHash("IsVisible");

	public void Initialize(SpecialEvent e)
	{
		button = GetComponent<Button>();
		switch (TotemType)
		{
		case TotemTypes.BlameOfficer:
			Title.text = string.Format(TextDatabase.GetLocalizedText("SpecialEventTotemTitle"), e.OfficerToBlame.FullName);
			Description.text = e.BlameOfficerDescription;
			Icon.sprite = e.BlameOfficerIcon.GetSprite();
			price = e.BlameMafiaPrice;
			button.interactable = GameManager.State.Jack.Money >= price;
			break;
		case TotemTypes.BlameMafia:
			if (e.Id == GameParametersDatabase.Instance.LGBTEventId)
			{
				Title.text = string.Format(TextDatabase.GetLocalizedText("SpecialEventTotemTitle"), TextDatabase.GetLocalizedText("Church"));
			}
			else
			{
				Title.text = string.Format(TextDatabase.GetLocalizedText("SpecialEventTotemTitle"), GameManager.State.Mafia.BossName);
			}
			Description.text = e.BlameMafiaDescription;
			Icon.sprite = e.BlameMafiaIcon.GetSprite();
			price = e.BlameMafiaPrice;
			button.interactable = GameManager.State.Jack.Money >= price && !GameManager.State.Mafia.IsEliminated;
			break;
		default:
			throw new ApplicationException("Invalid totem: " + TotemType);
		}
		Price.text = TextFormatter.Money(price);
	}

	protected override void OnClick()
	{
		deactivatedItems.Clear();
		for (int i = 0; i < base.transform.parent.childCount; i++)
		{
			Button component = base.transform.parent.GetChild(i).GetComponent<Button>();
			if (component != null && component.gameObject != base.gameObject && component.interactable)
			{
				component.interactable = false;
				deactivatedItems.Add(component);
			}
		}
		InputManager.GetExclusiveFocus(base.gameObject);
		ConfirmationPanel.GetComponent<UIGroupNavigation>().ForceActivate();
		ConfirmationPanel.gameObject.SetActive(value: true);
		ConfirmationPanel.SetBool(IsVisibleHash, value: true);
		ConfirmationText.text = string.Format(TextDatabase.GetLocalizedText("SpecialEventTotemConfirmMessage"), TextFormatter.Money(price));
	}

	public void OnYes()
	{
		GoBack();
		GameManager.State.SpecialEvents.BuyTotem(TotemType, price);
		BaseWindowSingleton<TotemShopWindow>.Instance.OnTotemBought();
	}

	public void OnNo()
	{
		GoBack();
	}

	private void GoBack()
	{
		ConfirmationPanel.SetBool(IsVisibleHash, value: false);
		foreach (Button deactivatedItem in deactivatedItems)
		{
			deactivatedItem.interactable = true;
		}
		deactivatedItems.Clear();
		InputManager.ReleaseExclusiveFocus();
		ConfirmationPanel.GetComponent<UIGroupNavigation>().Deactivate();
		GetComponentInParent<UIGroupNavigation>().Activate();
	}
}

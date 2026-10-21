using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public abstract class ServiceCardBase : ListUIItem
{
	[SerializeField]
	private Button Button;

	[SerializeField]
	private TextMeshProUGUI TitleText;

	[SerializeField]
	private TextMeshProUGUI DescriptionText;

	[SerializeField]
	private TextMeshProUGUI PriceText;

	[SerializeField]
	private Animator ConfirmationPanel;

	[SerializeField]
	private TextMeshProUGUI ConfirmationText;

	[SerializeField]
	private Animator MessagePanel;

	[SerializeField]
	private TextMeshProUGUI MessageText;

	private bool showingMessages;

	private List<ServiceCardBase> deactivatedItems = new List<ServiceCardBase>(3);

	private static int IsVisibleHash = Animator.StringToHash("IsVisible");

	protected abstract bool IsAvailable { get; }

	protected abstract string Title { get; }

	protected abstract string Description { get; }

	protected abstract int Price { get; }

	protected override void OnClick()
	{
		if (!showingMessages)
		{
			if (Price > 0)
			{
				InputManager.GetExclusiveFocus(base.gameObject);
				showingMessages = true;
				ConfirmationPanel.gameObject.SetActive(value: true);
				ConfirmationPanel.SetBool(IsVisibleHash, value: true);
				ConfirmationText.text = string.Format(TextDatabase.GetLocalizedText("BuyConfirmationMessage"), TextFormatter.Money(Price));
				ConfirmationPanel.GetComponent<UIGroupNavigation>().Activate(autoActivate: true);
				DeactivateOtherItems();
			}
			else
			{
				OnYes();
			}
		}
	}

	public void OnYes()
	{
		if (ConfirmationPanel.gameObject.activeInHierarchy)
		{
			ConfirmationPanel.SetBool(IsVisibleHash, value: false);
			InputManager.ReleaseExclusiveFocus();
		}
		OnYesClicked();
		LayoutUtils.SelectNextObjectInSiblings(base.transform);
	}

	public void OnNo()
	{
		GoBack();
	}

	public void OnOK()
	{
		GoBack();
	}

	protected virtual void OnYesClicked()
	{
	}

	protected void ShowMessage(string message)
	{
		InputManager.GetExclusiveFocus(base.gameObject);
		MessageText.text = message;
		MessagePanel.gameObject.SetActive(value: true);
		MessagePanel.SetBool(IsVisibleHash, value: true);
	}

	protected void GoBack()
	{
		if (ConfirmationPanel.gameObject.activeInHierarchy)
		{
			ConfirmationPanel.SetBool(IsVisibleHash, value: false);
		}
		if (MessagePanel.gameObject.activeInHierarchy)
		{
			MessagePanel.SetBool(IsVisibleHash, value: false);
		}
		showingMessages = false;
		ReactivateOtherItems();
		Button.interactable = IsAvailable;
		if (InputManager.ExclusiveFocusHolder == base.gameObject)
		{
			InputManager.ReleaseExclusiveFocus();
		}
		GetComponentInParent<UIGroupNavigation>().ForceActivate();
	}

	private void Reset()
	{
		Button = GetComponent<Button>();
	}

	private void OnEnable()
	{
		Initailize();
	}

	private void OnDisable()
	{
		showingMessages = false;
		ConfirmationPanel.gameObject.SetActive(value: false);
		MessagePanel.gameObject.SetActive(value: false);
		if (InputManager.ExclusiveFocusHolder == base.gameObject)
		{
			InputManager.ReleaseExclusiveFocus();
		}
	}

	private void Initailize()
	{
		Button.interactable = IsAvailable;
		TitleText.text = Title;
		DescriptionText.text = Description;
		PriceText.transform.parent.gameObject.SetActive(Price > 0);
		if (Price > 0)
		{
			PriceText.text = TextFormatter.Money(Price);
		}
	}

	private void DeactivateOtherItems()
	{
		deactivatedItems.Clear();
		ServiceCardBase[] componentsInChildren = base.transform.parent.GetComponentsInChildren<ServiceCardBase>();
		foreach (ServiceCardBase serviceCardBase in componentsInChildren)
		{
			if (serviceCardBase.gameObject.activeInHierarchy && serviceCardBase != this && serviceCardBase.Button.interactable)
			{
				serviceCardBase.Button.interactable = false;
				deactivatedItems.Add(serviceCardBase);
			}
		}
	}

	private void ReactivateOtherItems()
	{
		foreach (ServiceCardBase deactivatedItem in deactivatedItems)
		{
			deactivatedItem.Button.interactable = deactivatedItem.IsAvailable;
		}
		deactivatedItems.Clear();
	}
}

using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CatalogItem : ListUIItem
{
	[SerializeField]
	private Image Cover;

	[SerializeField]
	private TextMeshProUGUI Title;

	[SerializeField]
	private TextMeshProUGUI Artist;

	[SerializeField]
	private TextMeshProUGUI Description;

	[SerializeField]
	private TextMeshProUGUI Review;

	[SerializeField]
	private TextMeshProUGUI PriceCrossed;

	[SerializeField]
	private TextMeshProUGUI Price;

	[SerializeField]
	private ConfirmationMessage MessagePanel;

	private Vinyl vinyl;

	private Button button;

	private bool showingMessage;

	private List<CatalogItem> deactivatedItems = new List<CatalogItem>();

	public void Initialize(Vinyl vinyl)
	{
		this.vinyl = vinyl;
		Initialize();
	}

	private void Initialize()
	{
		if (vinyl != null)
		{
			Cover.sprite = vinyl.CoverImage;
			Title.text = vinyl.Title;
			Artist.text = vinyl.Artist;
			Description.text = vinyl.Description;
			Review.text = vinyl.Review;
			if (vinyl.IsAvailableForPurchase)
			{
				PriceCrossed.gameObject.SetActive(value: false);
				Price.text = TextFormatter.Money(vinyl.FullPrice);
			}
			else
			{
				PriceCrossed.gameObject.SetActive(value: true);
				PriceCrossed.text = TextFormatter.Money(vinyl.FullPrice);
				Price.text = TextFormatter.Money(vinyl.PreorderPrice);
			}
			button = GetComponent<Button>();
			button.interactable = !vinyl.IsUnlocked && GameManager.State.Jack.Money >= vinyl.CurrentPrice;
		}
	}

	private void OnEnable()
	{
		Initialize();
	}

	private void OnDisable()
	{
		if (showingMessage)
		{
			showingMessage = false;
			ReactivateOtherItems();
		}
	}

	protected override void OnClick()
	{
		if (showingMessage)
		{
			return;
		}
		showingMessage = true;
		string confirmationMessage = string.Format(TextDatabase.GetLocalizedText("BuyConfirmationMessage"), TextFormatter.Money(vinyl.CurrentPrice));
		string resultMessage = null;
		if (!vinyl.IsAvailableForPurchase)
		{
			resultMessage = string.Format(TextDatabase.GetLocalizedText("PreorderBuyMessage"), GameUtilities.DateToStringShort(vinyl.AvailableDate));
		}
		MessagePanel.Show(confirmationMessage, resultMessage, delegate
		{
			GameManager.State.Jack.BuyVinyl(vinyl);
			if (vinyl.IsAvailableForPurchase)
			{
				MusicRoom.Instance.AddNewVinyl(vinyl);
			}
		}, delegate
		{
			showingMessage = false;
			ReactivateOtherItems();
			Initialize();
			GetComponentInParent<UIGroupNavigation>().ForceActivate();
		});
		DeactivateOtherItems();
	}

	private void DeactivateOtherItems()
	{
		deactivatedItems.Clear();
		Transform transform = base.transform.GetComponentInParent<CatalogPages>().transform;
		CatalogItem[] componentsInChildren = transform.GetComponentsInChildren<CatalogItem>();
		foreach (CatalogItem catalogItem in componentsInChildren)
		{
			if (catalogItem.gameObject.activeInHierarchy && catalogItem != this && catalogItem.GetComponent<Selectable>().interactable)
			{
				catalogItem.button.interactable = false;
				deactivatedItems.Add(catalogItem);
			}
		}
	}

	private void ReactivateOtherItems()
	{
		foreach (CatalogItem deactivatedItem in deactivatedItems)
		{
			deactivatedItem.button.interactable = true;
			deactivatedItem.Initialize();
		}
		deactivatedItems.Clear();
	}
}

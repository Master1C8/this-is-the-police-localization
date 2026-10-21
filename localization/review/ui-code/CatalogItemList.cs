using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class CatalogItemList : MonoBehaviour
{
	[SerializeField]
	private TextMeshProUGUI Title;

	[SerializeField]
	private TextMeshProUGUI Subtitle;

	[SerializeField]
	private CatalogItem[] Items;

	public void Initialize(int issueNumber, List<Vinyl> vinyls)
	{
		if (vinyls[0].IssueStart == issueNumber)
		{
			SetWhatsNew();
		}
		else if (vinyls[0].IssueStart > issueNumber)
		{
			SetComingSoon(issueNumber);
		}
		else
		{
			SetInStore();
		}
		for (int i = 0; i < Items.Length; i++)
		{
			CatalogItem catalogItem = Items[i];
			if (i < vinyls.Count)
			{
				catalogItem.gameObject.SetActive(value: true);
				catalogItem.Initialize(vinyls[i]);
			}
			else
			{
				catalogItem.gameObject.SetActive(value: false);
			}
		}
	}

	private void SetWhatsNew()
	{
		Title.text = TextDatabase.GetLocalizedText("WhatsNew");
		Subtitle.gameObject.SetActive(value: true);
		Subtitle.text = TextDatabase.GetLocalizedText("WhatsNewSubtitle");
	}

	private void SetComingSoon(int issueNumber)
	{
		Title.text = TextDatabase.GetLocalizedText("ComingSoon");
		string arg = GameUtilities.DateToStringShort(VinylCatalogDatabase.Instance.GetIssueDate(issueNumber + 1));
		string text = string.Format(TextDatabase.GetLocalizedText("ComingSoonDateSubtitle"), arg);
		string text2 = string.Format(TextDatabase.GetLocalizedText("ComingSoonDiscountSubtitle"), GameParametersDatabase.Instance.CatalogPreorderDiscount);
		Subtitle.gameObject.SetActive(value: true);
		Subtitle.text = text + "\n" + text2;
	}

	private void SetInStore()
	{
		Title.text = TextDatabase.GetLocalizedText("InStore");
		Subtitle.gameObject.SetActive(value: false);
	}
}

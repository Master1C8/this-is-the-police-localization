using TMPro;
using UnityEngine;

public class LootSoldWindow : BaseWindowSingleton<LootSoldWindow>
{
	[SerializeField]
	private TextMeshProUGUI Message;

	[SerializeField]
	private TextMeshProUGUI Money;

	[SerializeField]
	private TextMeshProUGUI ShareButtonText;

	private Loot loot;

	public void Show(Loot loot)
	{
		this.loot = loot;
		Open();
		Initialize();
	}

	public void TakeEverything()
	{
		loot.TakeEverything();
		Close();
	}

	public void ShareWithPersonnel()
	{
		loot.ShareWithPersonnel();
		Close();
	}

	private void Initialize()
	{
		Message.text = string.Format(TextDatabase.GetLocalizedText("LootSoldMessage"), "<b>" + loot.Name + "</b>");
		Money.text = TextFormatter.Money(loot.SellPrice);
		ShareButtonText.text = string.Format(TextDatabase.GetLocalizedText("LootShareButton"), GameParametersDatabase.Instance.LootSharePercentage);
	}
}

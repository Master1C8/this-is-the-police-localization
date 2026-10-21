using UnityEngine;

public class MafiaServiceCard : ServiceCardBase
{
	[SerializeField]
	private MafiaServices Service;

	protected override bool IsAvailable => GameManager.State.Mafia.CanBuyService(Service);

	protected override string Title => Service.GetTitle();

	protected override string Description => Service.GetDescription();

	protected override int Price => Service.GetPrice();

	protected override void OnYesClicked()
	{
		MafiaBoughtService mafiaBoughtService = GameManager.State.Mafia.BuyService(Service);
		if (Service != MafiaServices.Threaten)
		{
			ShowMessage(string.Format(TextDatabase.GetLocalizedText("MafiaTrapBoughtMessage"), mafiaBoughtService.Date.ToString("HH:mm")));
		}
		else
		{
			GoBack();
		}
	}
}

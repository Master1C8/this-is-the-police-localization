using UnityEngine;

public class ChurchServiceCard : ServiceCardBase
{
	[SerializeField]
	private ChurchServices Service;

	protected override bool IsAvailable => GameManager.State.Church.CanBuyService(Service);

	protected override string Title => Service.GetTitle();

	protected override string Description => Service.GetDescription();

	protected override int Price => Service.GetPrice();

	protected override void OnYesClicked()
	{
		GameManager.State.Church.BuyService(Service);
		ShowMessage(Service.GetBuyMessage());
	}
}

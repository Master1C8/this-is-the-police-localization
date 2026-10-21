using UnityEngine;

public class InvestigationTrapDispatchWindow : DispatchWindowSingletone<InvestigationTrapDispatchWindow>
{
	[SerializeField]
	private DetectiveCardList CardList;

	public override bool UsesDetectiveCardList => true;

	protected override void OnOpen()
	{
		CardList.Show();
	}

	protected override void OnInitialize(Assignment assignment)
	{
		InvestigationTrap investigationTrap = assignment as InvestigationTrap;
		for (int i = 0; i < Slots.Length; i++)
		{
			Slots[i].SlotEnabled = i < investigationTrap.MaxCops;
		}
	}

	public override void Close()
	{
		CardList.Hide(delegate
		{
			base.Close();
		});
	}
}

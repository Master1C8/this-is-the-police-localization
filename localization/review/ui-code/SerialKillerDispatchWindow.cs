using UnityEngine;

public class SerialKillerDispatchWindow : DispatchWindowSingletone<SerialKillerDispatchWindow>
{
	[SerializeField]
	private DetectiveCardList CardList;

	public override bool UsesDetectiveCardList => true;

	protected override void OnInitialize(Assignment assignment)
	{
		for (int i = 0; i < Slots.Length; i++)
		{
			Slots[i].SlotEnabled = i < 2;
		}
		base.SwatSlot.SlotEnabled = GameManager.State.SerialKiller.MustSendSwat;
	}

	protected override void OnOpen()
	{
		CardList.Show(null, null, base.SwatSlot.SlotEnabled);
	}

	public override void Close()
	{
		CardList.Hide(delegate
		{
			base.Close();
		});
	}
}

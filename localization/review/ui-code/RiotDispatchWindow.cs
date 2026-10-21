public class RiotDispatchWindow : DispatchWindowSingletone<RiotDispatchWindow>
{
	protected override void OnInitialize(Assignment assignment)
	{
		Riot riot = assignment as Riot;
		for (int i = 0; i < Slots.Length; i++)
		{
			Slots[i].SlotEnabled = i < riot.NumNeededCops;
		}
		base.SwatSlot.SlotEnabled = riot.ShouldSendSwat;
		base.PaddyWagonSlot.SlotEnabled = riot.ShouldSendPaddyWagon;
	}

	public override void Close()
	{
		if (!base.Sent)
		{
			BaseWindowSingleton<ConfirmationWindow>.Instance.Show(TextDatabase.GetLocalizedText("SpecialEventNotSendCopsMessage"), delegate(bool accepted)
			{
				if (accepted)
				{
					base.Close();
				}
			});
		}
		else
		{
			base.Close();
		}
	}
}

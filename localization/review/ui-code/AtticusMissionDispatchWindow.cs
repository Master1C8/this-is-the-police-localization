public class AtticusMissionDispatchWindow : DispatchWindowSingletone<AtticusMissionDispatchWindow>
{
	protected override void OnInitialize(Assignment assignment)
	{
		AtticusMission atticusMission = assignment as AtticusMission;
		for (int i = 0; i < Slots.Length; i++)
		{
			Slots[i].SlotEnabled = i < atticusMission.NumCops;
		}
	}
}

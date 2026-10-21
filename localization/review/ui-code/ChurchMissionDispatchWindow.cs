public class ChurchMissionDispatchWindow : DispatchWindowSingletone<ChurchMissionDispatchWindow>
{
	protected override void OnInitialize(Assignment assignment)
	{
		ChurchMission churchMission = assignment as ChurchMission;
		for (int i = 0; i < Slots.Length; i++)
		{
			Slots[i].SlotEnabled = i < churchMission.NumCops;
		}
	}
}

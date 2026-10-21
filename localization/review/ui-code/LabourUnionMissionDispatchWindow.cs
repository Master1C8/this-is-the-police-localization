public class LabourUnionMissionDispatchWindow : DispatchWindowSingletone<LabourUnionMissionDispatchWindow>
{
	protected override void OnInitialize(Assignment assignment)
	{
		LabourUnionMission labourUnionMission = assignment as LabourUnionMission;
		for (int i = 0; i < Slots.Length; i++)
		{
			Slots[i].SlotEnabled = i < labourUnionMission.NumCops;
		}
	}
}

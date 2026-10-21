using UnityEngine;
using UnityEngine.UI;

public class SideQuestDispatchWindow : DispatchWindowSingletone<SideQuestDispatchWindow>
{
	[SerializeField]
	private Image Portrait;

	protected override void OnInitialize(Assignment assignment)
	{
		SideQuest sideQuest = assignment as SideQuest;
		for (int i = 0; i < Slots.Length; i++)
		{
			Slots[i].SlotEnabled = i < sideQuest.NumCops;
		}
		Portrait.sprite = sideQuest.Portrait;
	}
}

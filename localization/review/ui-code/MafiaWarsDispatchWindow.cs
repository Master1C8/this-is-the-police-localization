using TMPro;
using UnityEngine;

public class MafiaWarsDispatchWindow : DispatchWindowSingletone<MafiaWarsDispatchWindow>
{
	[SerializeField]
	private TextMeshProUGUI Sender;

	protected override void OnInitialize(Assignment assignment)
	{
		MafiaWarsAssignment mafiaWarsAssignment = assignment as MafiaWarsAssignment;
		Sender.text = mafiaWarsAssignment.Sender;
		for (int i = 0; i < Slots.Length; i++)
		{
			Slots[i].gameObject.SetActive(i < mafiaWarsAssignment.NumNeededCops);
		}
	}
}

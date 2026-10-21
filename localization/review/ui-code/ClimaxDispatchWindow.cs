using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ClimaxDispatchWindow : DispatchWindowSingletone<ClimaxDispatchWindow>
{
	[SerializeField]
	[Space(20f)]
	private Image Portrait;

	[SerializeField]
	private TextMeshProUGUI Name;

	[SerializeField]
	private DetectiveCardList CardList;

	public override bool UsesDetectiveCardList => true;

	protected override void OnInitialize(Assignment assignment)
	{
		ClimaxAssignment climaxAssignment = assignment as ClimaxAssignment;
		Portrait.sprite = climaxAssignment.Portrait;
		Name.text = climaxAssignment.Name;
		for (int i = 0; i < Slots.Length; i++)
		{
			Slots[i].SlotEnabled = i < climaxAssignment.NumDetectives;
		}
	}

	protected override void OnOpen()
	{
		CardList.Show();
	}

	public override void Close()
	{
		CardList.Hide(delegate
		{
			base.Close();
		});
	}
}

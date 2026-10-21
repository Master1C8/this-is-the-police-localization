using TMPro;
using UnityEngine;

public class SendCopDispatchWindow : DispatchWindowSingletone<SendCopDispatchWindow>
{
	[SerializeField]
	private TextMeshProUGUI From;

	protected override void OnInitialize(Assignment assignment)
	{
		SendCopAssignment sendCopAssignment = assignment as SendCopAssignment;
		From.text = sendCopAssignment.From;
		for (int i = 0; i < Slots.Length; i++)
		{
			Slots[i].gameObject.SetActive(i < sendCopAssignment.NumNeededCops);
		}
	}
}

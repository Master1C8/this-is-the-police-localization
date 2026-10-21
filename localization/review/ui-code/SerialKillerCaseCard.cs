using TMPro;
using UnityEngine;

public class SerialKillerCaseCard : ListUIItem
{
	[SerializeField]
	private TextMeshProUGUI Frames;

	private void OnEnable()
	{
		Frames.text = $"{GameManager.State.SerialKiller.NumCollectedFrames}/15";
	}

	protected override void OnClick()
	{
		if (GameManager.State.SerialKiller.SequenceStarted)
		{
			BaseWindowSingleton<SerialKillerInvestigationScreen>.Instance.Open();
		}
		else
		{
			BaseWindowSingleton<SerialKillerNotebookWindow>.Instance.Open();
		}
	}
}

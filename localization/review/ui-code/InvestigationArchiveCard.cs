using System;
using TMPro;
using UnityEngine;

public class InvestigationArchiveCard : MonoBehaviour
{
	[SerializeField]
	private TextMeshProUGUI Title;

	[SerializeField]
	private TextMeshProUGUI NumFrames;

	[SerializeField]
	private TextMeshProUGUI NumDaysInArchive;

	[NonSerialized]
	private Investigation investigation;

	public void Initialize(Investigation investigation)
	{
		this.investigation = investigation;
		Title.text = investigation.Title;
		NumFrames.text = investigation.FramesFound.Count.ToString();
		NumDaysInArchive.text = string.Format(TextDatabase.GetLocalizedText("DayCounter"), investigation.NumDaysInArchive);
	}

	public void Reopen()
	{
		BaseWindowSingleton<InvestigationsWindow>.Instance.Close(delegate
		{
			DispatchWindowSingletone<InvestigationDispatchWindow>.Instance.Show(investigation);
		});
	}
}

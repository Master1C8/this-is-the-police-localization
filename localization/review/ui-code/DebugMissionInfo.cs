using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class DebugMissionInfo : MonoBehaviour
{
	[SerializeField]
	private GameObject Root;

	[SerializeField]
	private TextMeshProUGUI NeededJPText;

	[SerializeField]
	private GameObject FalseAlarm;

	private void Update()
	{
		if (SceneManager.GetActiveScene().name == "Map")
		{
			if (DispatchWindowSingletone<CrimeDispatchWindow>.Instance != null && DispatchWindowSingletone<CrimeDispatchWindow>.Instance.CompletelyOpen)
			{
				Root.SetActive(value: true);
				UpdateInfo(DispatchWindowSingletone<CrimeDispatchWindow>.Instance.Assignment as Crime);
			}
			else if (DispatchWindowSingletone<InvestigationDispatchWindow>.Instance != null && DispatchWindowSingletone<InvestigationDispatchWindow>.Instance.CompletelyOpen && DispatchWindowSingletone<InvestigationDispatchWindow>.Instance.Assignment is StaticInvestigation)
			{
				Root.SetActive(value: true);
				UpdateInfo(DispatchWindowSingletone<InvestigationDispatchWindow>.Instance.Assignment as StaticInvestigation);
			}
			else
			{
				Root.SetActive(value: false);
			}
		}
		else
		{
			Root.SetActive(value: false);
		}
	}

	private void UpdateInfo(Crime crime)
	{
		FalseAlarm.SetActive(crime.IsFalseAlarm);
		CrimeData data = crime.GetData();
		string text = string.Empty;
		for (int i = 0; i < data.Scores.Length; i++)
		{
			text = text + data.Scores[i] + ((i >= data.Scores.Length - 1) ? string.Empty : ", ");
		}
		NeededJPText.text = text;
	}

	private void UpdateInfo(StaticInvestigation investigation)
	{
		FalseAlarm.SetActive(value: false);
		InvestigationData data = investigation.GetData();
		string text = string.Empty;
		for (int i = 0; i < data.Scores.Length; i++)
		{
			text = text + data.Scores[i] + ((i >= data.Scores.Length - 1) ? string.Empty : ", ");
		}
		NeededJPText.text = text;
	}
}

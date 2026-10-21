using TMPro;
using UnityEngine;

public class MafiaServicesWindow : BaseWindowSingleton<MafiaServicesWindow>
{
	[SerializeField]
	private TextMeshProUGUI Title;

	public override void Open()
	{
		base.Open();
		Title.text = string.Format(TextDatabase.GetLocalizedText("MafiaServicesWindowTitle"), GameManager.State.Mafia.FamilyName);
	}
}

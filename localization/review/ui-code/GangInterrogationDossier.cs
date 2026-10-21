using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GangInterrogationDossier : BaseWindowSingleton<GangInterrogationDossier>, IOverlayWindow
{
	[SerializeField]
	private Image Portrait;

	[SerializeField]
	private TextMeshProUGUI Name;

	[SerializeField]
	private TextMeshProUGUI Gender;

	[SerializeField]
	private TextMeshProUGUI Age;

	[SerializeField]
	private TextMeshProUGUI MedicalExamination;

	[SerializeField]
	private TextMeshProUGUI AdditionalInfo;

	public ScreenBlurEffect ScreenBlurEffect { get; set; }

	public void Initialize(GangInterrogation interrogation)
	{
		Portrait.sprite = interrogation.Portrait;
		Name.text = interrogation.Name;
		Gender.text = interrogation.Gender.GetText();
		Age.text = interrogation.Age.ToString();
		MedicalExamination.text = interrogation.MedicalExamination;
		AdditionalInfo.text = interrogation.AdditionalInfo;
	}

	public override void Open()
	{
		ScreenBlurEffect.IsBlurred = true;
		base.Open();
	}

	public override void Close()
	{
		ScreenBlurEffect.IsBlurred = false;
		base.Close();
	}
}

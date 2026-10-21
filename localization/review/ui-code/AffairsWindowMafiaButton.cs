using SVGImporter;
using TMPro;
using UnityEngine;

public class AffairsWindowMafiaButton : AffairsButtonBase
{
	[SerializeField]
	private TextMeshProUGUI Text;

	[SerializeField]
	private SVGImage Image;

	[SerializeField]
	private SVGAsset OldMafiaImage;

	[SerializeField]
	private SVGAsset NewMafiaImage;

	protected override void CheckStatus()
	{
		Text.text = GameManager.State.Mafia.FamilyName;
		if (GameManager.State.Mafia.IsNewMafia)
		{
			Image.vectorGraphics = NewMafiaImage;
		}
		else
		{
			Image.vectorGraphics = OldMafiaImage;
		}
		base.IsUnknown = !GameManager.State.Mafia.IsIntroduced;
		base.IsDefeated = GameManager.State.Mafia.IsEliminated;
	}

	protected override void OnClick()
	{
		BaseWindowSingleton<MafiaServicesWindow>.Instance.Open();
	}
}

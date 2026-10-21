using SVGImporter;
using TMPro;
using UnityEngine;

public class PokerMiniCard : MonoBehaviour
{
	[SerializeField]
	private SVGImage Suit;

	[SerializeField]
	private SVGAsset[] SuitImages;

	[SerializeField]
	private TextMeshProUGUI Rank;

	public void Initialize(PokerCard card)
	{
		Suit.vectorGraphics = SuitImages[(int)card.Suit];
		Rank.text = card.Rank.GetShortText();
	}
}

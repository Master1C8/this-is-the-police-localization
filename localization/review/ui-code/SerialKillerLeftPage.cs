using SVGImporter;
using TMPro;
using UnityEngine;

public class SerialKillerLeftPage : MonoBehaviour
{
	[SerializeField]
	private TextMeshProUGUI CardNumber;

	[SerializeField]
	private SerialKillerCard Card;

	[SerializeField]
	private GameObject EvidenceRoot;

	[SerializeField]
	private SVGImage Evidence;

	[SerializeField]
	private TextMeshProUGUI EvidenceText;

	public void Initialize(SerialKillerMurder murder)
	{
		CardNumber.text = string.Format(TextDatabase.GetLocalizedText("SerialKillerCardNumber"), murder.Number);
		Card.Initialize(murder);
		if (murder.EvidenceFound)
		{
			EvidenceRoot.SetActive(value: true);
			Evidence.vectorGraphics = murder.EvidenceImage;
			EvidenceText.text = murder.EvidenceText;
		}
		else
		{
			EvidenceRoot.SetActive(value: false);
		}
	}
}

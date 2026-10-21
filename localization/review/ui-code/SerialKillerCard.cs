using SVGImporter;
using TMPro;
using UnityEngine;

public class SerialKillerCard : ListUIItem
{
	[SerializeField]
	private RectTransform RectTransform;

	[SerializeField]
	private SVGImage CardImage;

	[SerializeField]
	private GameObject HorizontalBack;

	[SerializeField]
	private TextMeshProUGUI HorizontalMessage;

	[SerializeField]
	private GameObject VerticalBack;

	[SerializeField]
	private TextMeshProUGUI VerticalMessage;

	[SerializeField]
	private SerialKillerCardZoom ZoomAnimator;

	public void ZoomIn()
	{
		ZoomAnimator.ZoomIn();
	}

	public void Initialize(SerialKillerMurder murder)
	{
		SVGAsset cardImage = murder.CardImage;
		float x = cardImage.canvasRectangle.width / cardImage.canvasRectangle.height * RectTransform.sizeDelta.y;
		RectTransform.sizeDelta = new Vector2(x, RectTransform.sizeDelta.y);
		CardImage.vectorGraphics = cardImage;
		if (murder.CardImage.canvasRectangle.width > murder.CardImage.canvasRectangle.height)
		{
			HorizontalBack.gameObject.SetActive(value: true);
			VerticalBack.gameObject.SetActive(value: false);
			HorizontalMessage.text = murder.Message;
		}
		else
		{
			HorizontalBack.gameObject.SetActive(value: false);
			VerticalBack.gameObject.SetActive(value: true);
			VerticalMessage.text = murder.Message;
		}
	}

	protected override void OnClick()
	{
		ZoomIn();
	}

	private void Reset()
	{
		RectTransform = GetComponent<RectTransform>();
	}
}

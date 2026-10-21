using SVGImporter;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CatalogCover : MonoBehaviour
{
	[SerializeField]
	private TextMeshProUGUI Title;

	[SerializeField]
	private TextMeshProUGUI Date;

	[SerializeField]
	private SVGImage CoverVectorImage;

	[SerializeField]
	private Graphic TitleImage;

	public void Initialize(int issueNumber)
	{
		if (Date != null)
		{
			string text = GameUtilities.DateToStringShort(VinylCatalogDatabase.Instance.GetIssueDate(issueNumber));
			Date.text = text;
		}
		int issueDay = VinylCatalogDatabase.Instance.GetIssueDay(issueNumber);
		if (issueDay <= GameParametersDatabase.Instance.ComaStartDay)
		{
			if (Title != null)
			{
				Title.text = TextDatabase.GetLocalizedText("CatalogTitle1");
				Title.color = new Color(0.3f, 0.3f, 0.3f);
				TitleImage.color = new Color(0.3f, 0.3f, 0.3f);
				Date.color = new Color(0.3f, 0.3f, 0.3f);
			}
			CoverVectorImage.vectorGraphics = Resources.Load<SVGAsset>("Vinyls/CatalogCovers/CatalogCover1");
		}
		else if (issueDay > GameParametersDatabase.Instance.SecondBlackoutStartDay)
		{
			if (Title != null)
			{
				Title.text = TextDatabase.GetLocalizedText("CatalogTitle3");
				Title.color = new Color(1f, 1f, 1f);
				TitleImage.color = new Color(1f, 1f, 1f);
				Date.color = new Color(1f, 1f, 1f);
			}
			CoverVectorImage.vectorGraphics = Resources.Load<SVGAsset>("Vinyls/CatalogCovers/CatalogCover3");
		}
		else
		{
			if (Title != null)
			{
				Title.text = TextDatabase.GetLocalizedText("CatalogTitle2");
				Title.color = new Color(0.3f, 0.3f, 0.3f);
				TitleImage.color = new Color(0.3f, 0.3f, 0.3f);
				Date.color = new Color(0.3f, 0.3f, 0.3f);
			}
			CoverVectorImage.vectorGraphics = Resources.Load<SVGAsset>("Vinyls/CatalogCovers/CatalogCover2");
		}
	}
}

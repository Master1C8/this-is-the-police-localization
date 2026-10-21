using System.Collections;
using SVGImporter;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SerialKillerEvidenceReportWindow : BaseWindowSingleton<SerialKillerEvidenceReportWindow>
{
	[SerializeField]
	private Image Image;

	[SerializeField]
	private SVGImage SVGImage;

	[SerializeField]
	private GameObject NormalButtons;

	[SerializeField]
	private GameObject CloseButton;

	[SerializeField]
	private GameObject WrongLocationImage;

	[SerializeField]
	private TextMeshProUGUI Text;

	[SerializeField]
	private GameObject EvidenceRoot;

	[SerializeField]
	private SVGImage EvidenceImage;

	[SerializeField]
	private TextMeshProUGUI EvidenceText;

	private SerialKillerEvidenceAssignment assignment;

	private bool openInvestigation;

	public void Show(SerialKillerEvidenceAssignment assignement, bool rightLocation)
	{
		assignment = assignement;
		openInvestigation = false;
		Open();
		StartCoroutine(Initialize(rightLocation));
	}

	public void OpenInvestigation()
	{
		openInvestigation = true;
		Close();
	}

	private IEnumerator Initialize(bool rightLocation)
	{
		if (assignment.VectorImage != null)
		{
			Image.gameObject.SetActive(value: false);
			SVGImage.vectorGraphics = assignment.VectorImage;
		}
		else
		{
			Image.gameObject.SetActive(value: true);
			Image.sprite = assignment.Image;
			SVGImage.vectorGraphics = null;
		}
		WrongLocationImage.SetActive(value: false);
		if (rightLocation)
		{
			NormalButtons.SetActive(value: true);
			CloseButton.SetActive(value: false);
			EvidenceRoot.SetActive(value: true);
			EvidenceImage.vectorGraphics = assignment.Murder.EvidenceImage;
			EvidenceText.text = assignment.Murder.EvidenceText;
			Text.text = TextDatabase.GetLocalizedText("SerialKillerEvidenceReportFound");
		}
		else
		{
			NormalButtons.SetActive(value: false);
			CloseButton.SetActive(value: true);
			EvidenceRoot.SetActive(value: false);
			Text.text = TextDatabase.GetLocalizedText("SerialKillerEvidenceReportWrongPlace");
			yield return new WaitForSeconds(1f);
			WrongLocationImage.SetActive(value: true);
		}
		yield return new WaitForSeconds(1f);
	}

	protected override void OnClose()
	{
		if (assignment.DeadDetective != null)
		{
			string localizedText = TextDatabase.GetLocalizedText("SerialKillerDetectiveDeathTitle");
			string message = string.Format(TextDatabase.GetLocalizedText("SerialKillerDetectiveDeathMessage"), assignment.DeadDetective.Surname);
			BaseWindowSingleton<EmployeeDiedWindow>.Instance.Show(localizedText, message, "SerialKiller/DeadDetectiveMessage", assignment.DeadDetective, null, delegate
			{
				BaseWindowSingleton<SerialKillerSwatMessage>.Instance.Show(assignment.SurvivedDetective, assignment.DeadDetective, delegate
				{
					if (openInvestigation && !GameManager.State.SerialKiller.IsCollaboaratingWithFeds)
					{
						BaseWindowSingleton<SerialKillerNotebookWindow>.Instance.Open();
					}
				});
			});
		}
		else if (openInvestigation && !GameManager.State.SerialKiller.IsCollaboaratingWithFeds)
		{
			BaseWindowSingleton<SerialKillerNotebookWindow>.Instance.Open();
		}
	}
}

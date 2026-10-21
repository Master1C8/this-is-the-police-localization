using System.Collections;
using System.Collections.Generic;
using SVGImporter;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SpecialAssignmentReportWindow : BaseWindowSingleton<SpecialAssignmentReportWindow>
{
	[SerializeField]
	private TextMeshProUGUI Title;

	[SerializeField]
	private TextMeshProUGUI Message;

	[Space(20f)]
	[SerializeField]
	private Transform ReportListRoot;

	[SerializeField]
	private CrimeReportItem ReportItemTemplate;

	[SerializeField]
	private Animator ImageListAnimator;

	[SerializeField]
	private SVGImage AssignmentVectorImage;

	[SerializeField]
	private Image ResultImage;

	[SerializeField]
	private AudioSource Sound;

	private static int ImageHash = Animator.StringToHash("Image1");

	private List<CrimeReportItem> reportItems = new List<CrimeReportItem>();

	public void Show(SpecialAssignment assignment)
	{
		Open();
		StartCoroutine(Initialize(assignment));
	}

	private IEnumerator Initialize(SpecialAssignment assignment)
	{
		ClearAll();
		Title.text = assignment.Title;
		AssignmentVectorImage.vectorGraphics = assignment.VectorImage;
		if (assignment.IsDone)
		{
			Message.text = TextDatabase.GetLocalizedText("AssignmentFinishedMessage");
			ResultImage.sprite = Resources.Load<Sprite>("Messages/SpecialEvents/MayorSatisfied");
		}
		else
		{
			Message.text = TextDatabase.GetLocalizedText("AssignmentFailedMessage");
			ResultImage.sprite = Resources.Load<Sprite>("Messages/SpecialEvents/MayorDisappointed");
		}
		yield return new WaitForSeconds(1f);
		if (assignment.IsDone)
		{
			AddReportItem(TextDatabase.GetLocalizedText("AssignmentFinishedTitle"), isGood: true);
		}
		else
		{
			AddReportItem(TextDatabase.GetLocalizedText("AssignmentFailedTitle"), isGood: false);
		}
		ImageListAnimator.SetBool(ImageHash, value: true);
		Sound.Play();
	}

	private void ClearAll()
	{
		foreach (CrimeReportItem reportItem in reportItems)
		{
			Object.Destroy(reportItem.gameObject);
		}
		reportItems.Clear();
		ReportListRoot.parent.gameObject.SetActive(value: false);
	}

	private void AddReportItem(string text, bool isGood)
	{
		ReportListRoot.parent.gameObject.SetActive(value: true);
		CrimeReportItem component = Object.Instantiate(ReportItemTemplate.gameObject).GetComponent<CrimeReportItem>();
		component.transform.SetParent(ReportListRoot);
		component.transform.localScale = new Vector3(1f, 1f, 1f);
		component.Initialize(text, isGood);
		component.Show();
		reportItems.Add(component);
	}
}

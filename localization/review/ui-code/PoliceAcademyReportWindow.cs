using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PoliceAcademyReportWindow : BaseWindowSingleton<PoliceAcademyReportWindow>
{
	[SerializeField]
	private Image Image;

	[SerializeField]
	private TextMeshProUGUI Message;

	[SerializeField]
	private EmployeeCard card;

	[SerializeField]
	private BadgeAnimation BadgeAnimation;

	[SerializeField]
	private ProfessionalismAnimation ProfessionalismAnimation;

	private Employee employee;

	private bool success;

	private int originalBadges;

	private int originalP;

	public void Show(Employee employee, bool success, int oldBadge, int newBadge, int oldP, int newP)
	{
		this.employee = employee;
		this.success = success;
		if (success)
		{
			originalBadges = employee.Badges;
			originalP = employee.Professionalism;
			employee.Badges = oldBadge;
			employee.Professionalism = oldP;
		}
		Open();
		StartCoroutine(Initilize(newBadge, newP));
	}

	private IEnumerator Initilize(int newBadge, int newP)
	{
		card.Initialize(employee);
		if (success)
		{
			Image.sprite = Resources.Load<Sprite>("Messages/AcademySuccess");
			Message.text = string.Format(TextDatabase.GetLocalizedText("PoliceAcademySuccessMessage"), employee.FullName);
		}
		else
		{
			Image.sprite = Resources.Load<Sprite>("Messages/AcademyFail");
			Message.text = string.Format(TextDatabase.GetLocalizedText("PoliceAcademyFailureMessage"), employee.FullName);
		}
		yield return new WaitForSeconds(1f);
		if (!success)
		{
			yield break;
		}
		if (newBadge == employee.Badges)
		{
			ProfessionalismAnimation.InitializeAnimation(employee.Professionalism, newP - employee.Professionalism);
			ProfessionalismAnimation.PlayAnimation();
			yield break;
		}
		int newBadge2 = default(int);
		int newP2 = default(int);
		BadgeAnimation.PlayAnimation(delegate
		{
			employee.Badges = newBadge2;
			employee.Professionalism = newP2;
			card.Initialize(employee);
		});
	}

	protected override void OnClose()
	{
		base.OnClose();
		if (success)
		{
			employee.Badges = originalBadges;
			employee.Professionalism = originalP;
		}
	}
}

using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ArrestDispatchWindow : DispatchWindowSingletone<ArrestDispatchWindow>
{
	[Space(20f)]
	[SerializeField]
	private GameObject GangInfoRoot;

	[SerializeField]
	private Image GangLogo;

	[SerializeField]
	private Image GangMemberPortrait;

	[SerializeField]
	private TextMeshProUGUI WindowTitle;

	[Space(20f)]
	[SerializeField]
	private ResourceCard LeadDetectiveCard;

	private InvestigationArrest arrest;

	private bool asked;

	protected override string GenerateRequirementText()
	{
		string text = string.Format(TextDatabase.GetLocalizedText("DispatchRequirementOfficer"), 2);
		return text + " " + TextDatabase.GetLocalizedText("DispatchRequirementAnd") + " " + TextDatabase.GetLocalizedText("DispatchRequirementArrestLeadDetective") + ".";
	}

	protected override void OnInitialize(Assignment assignment)
	{
		arrest = assignment as InvestigationArrest;
		LeadDetectiveCard.DraggingDisabled = true;
		LeadDetectiveCard.DontShowFullTimerIfWorkingOnACase = true;
		LeadDetectiveCard.GetComponent<EmployeeCard>().Initialize(arrest.LeadDetective);
		if (!arrest.LeadDetective.IsWorkingToday)
		{
			LeadDetectiveCard.GetComponent<EmployeeCard>().GrayOutCard();
		}
		WindowTitle.text = arrest.ArrestTitle;
		GangInfoRoot.SetActive(arrest.Investigation.IsInvestigatingGangMember);
		if (arrest.Investigation.IsInvestigatingGangMember)
		{
			GangLogo.sprite = arrest.Investigation.Gang.Logo;
			GangMemberPortrait.sprite = arrest.Investigation.InvestigatingGangMember.Portrait;
		}
		asked = false;
	}

	protected override bool OnSendPressed()
	{
		bool flag = arrest.LeadDetective.TravelTimer == 0f && arrest.LeadDetective.IsWorkingToday && !arrest.LeadDetective.IsDead;
		arrest.LeadDetectiveAvailable = flag;
		if (flag || asked)
		{
			return base.OnSendPressed();
		}
		BaseWindowSingleton<ConfirmationWindow>.Instance.Show(TextDatabase.GetLocalizedText("ArrestNoLeadDetectiveWarning"), delegate(bool result)
		{
			if (result)
			{
				asked = true;
				Send();
			}
		});
		return false;
	}
}

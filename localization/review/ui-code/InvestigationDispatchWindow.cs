using UnityEngine;
using UnityEngine.UI;

public class InvestigationDispatchWindow : DispatchWindowSingletone<InvestigationDispatchWindow>
{
	[SerializeField]
	[Space(20f)]
	private GameObject GangInfoRoot;

	[SerializeField]
	private Image GangLogo;

	[SerializeField]
	private Image GangMemberPortrait;

	[SerializeField]
	private DetectiveCardList CardList;

	public override bool UsesDetectiveCardList => true;

	protected override void OnInitialize(Assignment assignment)
	{
		Investigation investigation = assignment as Investigation;
		GangInfoRoot.SetActive(investigation.IsInvestigatingGangMember);
		if (investigation.IsInvestigatingGangMember)
		{
			GangLogo.sprite = investigation.Gang.Logo;
			GangMemberPortrait.sprite = investigation.InvestigatingGangMember.Portrait;
		}
	}

	protected override void OnOpen()
	{
		CardList.Show();
	}

	public override void Close()
	{
		CardList.Hide(delegate
		{
			base.Close();
		});
	}
}

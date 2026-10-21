using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GangFrame : MonoBehaviour
{
	[SerializeField]
	private Image Image;

	[SerializeField]
	private Material GrayscaleMaterial;

	[SerializeField]
	private GameObject PinTop;

	[SerializeField]
	private GameObject PinBottom;

	[SerializeField]
	private GameObject MenuRoot;

	[SerializeField]
	private Transform Root;

	[Space(20f)]
	[SerializeField]
	private GameObject LeaderNameObject;

	[SerializeField]
	private TextMeshProUGUI LeaderNameText;

	[SerializeField]
	private GameObject MemberNameObject;

	[SerializeField]
	private TextMeshProUGUI MemberNameText;

	[SerializeField]
	[Space(20f)]
	private GameObject InterrogateButton;

	[SerializeField]
	private GameObject InvestigateButton;

	[SerializeField]
	private GameObject InvestigateIcon;

	[SerializeField]
	[Space(20f)]
	private GameObject ArrestButton;

	[SerializeField]
	private TextMeshProUGUI ArrestButtonText;

	[Space(20f)]
	[SerializeField]
	private GameObject EliminateButton;

	private ListItemWithContextMenu contextMenu;

	[NonSerialized]
	private GangMember member;

	public Vector3 TopPinPosition => PinTop.transform.position;

	public Vector3 BottomPinPosition => PinBottom.transform.position;

	private void Awake()
	{
		contextMenu = GetComponent<ListItemWithContextMenu>();
	}

	public void Initialize(GangMember member)
	{
		this.member = member;
		if (member.IsLeader)
		{
			Root.localScale = new Vector3(1.3f, 1.3f, 1.3f);
		}
		else
		{
			RandomizeRotation();
		}
		LeaderNameObject.SetActive(member.IsLeader);
		MemberNameObject.SetActive(!member.IsLeader);
		EliminateButton.SetActive(member.IsLeader && member.IsCaught);
		if (!member.IsKnown)
		{
			contextMenu.IgnoreClick = true;
			GetComponent<Button>().interactable = false;
			return;
		}
		GetComponent<Button>().interactable = true;
		InterrogateButton.SetActive(member.NeedsInterrogation && !member.InterrogationFailed);
		InvestigateIcon.SetActive(member.IsUnderInvestigation);
		InvestigateButton.SetActive(member.CanBeInvestigated && !member.IsCaught);
		InvestigateButton.GetComponent<Button>().interactable = member.IsUnderInvestigation || (!GameManager.State.ShiftFinished && !member.DetectivesAreOnTheWay);
		ArrestButton.SetActive(member.CanBeArrestedForReward && !member.IsLeader);
		ArrestButton.GetComponent<Button>().interactable = member.IsLeader || !member.Gang.Members[member.Index - 2].DetectivesAreOnTheWay;
		LeaderNameText.text = member.Name;
		MemberNameText.text = member.Name;
		if (member.IsKnown)
		{
			Image.sprite = member.Portrait;
		}
		if (!member.IsCaught)
		{
			SetGrayScaleMaterial();
		}
		ArrestButtonText.text = string.Format(TextDatabase.GetLocalizedText("GangMemberArrestButton"), TextFormatter.Money(member.ArrestReward));
		contextMenu.IgnoreClick = !member.CanBeInvestigated && !member.IsCaught;
	}

	public void Disable()
	{
		GetComponent<Button>().interactable = false;
	}

	public Transform GetRoot()
	{
		return Root;
	}

	public void Interrogate()
	{
		BaseWindowSingleton<GangInterrogationScreen>.Instance.Show(new GangInterrogation(member.Gang));
	}

	public void Investigate()
	{
		if (GameManager.ShowingTutorial)
		{
			return;
		}
		BaseWindowSingleton<InvestigationsWindow>.Instance.Close();
		BaseWindowSingleton<GangScreen>.Instance.Close(delegate
		{
			Investigation investigation = GameManager.State.Investigations[member.InvestigationId];
			if (investigation != null)
			{
				if (!investigation.SequenceIsSolved)
				{
					BaseWindowSingleton<InvestigationScreen>.Instance.Show(investigation);
				}
			}
			else
			{
				investigation = DayManager.Instance.AddGangInvestigation(member.InvestigationId);
				DispatchWindowSingletone<InvestigationDispatchWindow>.Instance.Show(investigation);
			}
		});
	}

	public void Arrest()
	{
		if (!GameManager.ShowingTutorial)
		{
			BaseWindowSingleton<GangScreen>.Instance.OnMemberArrested(member);
		}
	}

	public void EliminateGang()
	{
		if (!GameManager.ShowingTutorial)
		{
			BaseWindowSingleton<GangScreen>.Instance.OnMemberArrested(member);
		}
	}

	private void RandomizeRotation()
	{
		float angle = UnityEngine.Random.Range(-10, 10);
		base.transform.rotation = Quaternion.AngleAxis(angle, new Vector3(0f, 0f, 1f));
		MenuRoot.transform.rotation = Quaternion.identity;
		LeaderNameObject.transform.rotation = Quaternion.identity;
	}

	private void SetGrayScaleMaterial()
	{
		Image[] componentsInChildren = Root.GetComponentsInChildren<Image>();
		foreach (Image image in componentsInChildren)
		{
			image.material = GrayscaleMaterial;
		}
	}
}

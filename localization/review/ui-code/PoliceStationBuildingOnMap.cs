using TMPro;
using UnityEngine;

public class PoliceStationBuildingOnMap : ClickableBuildingSingleton<PoliceStationBuildingOnMap>
{
	[SerializeField]
	private Animator Notification;

	[SerializeField]
	private TextMeshProUGUI Number;

	private int previousNumHires;

	private static int IsVisibleHash = Animator.StringToHash("IsVisible");

	protected override bool IsAvailable => GameManager.State.Employees.IsPoliceStationIntroduced;

	public override void Enable()
	{
		base.Enable();
		BaseWindowSingleton<PoliceStationWindow>.PreloadWindow();
	}

	protected override void OnClick()
	{
		BaseWindowSingleton<PoliceStationWindow>.Instance.Open();
	}

	private void Update()
	{
		UpdateNotification();
	}

	private void UpdateNotification()
	{
		int numPossibleHires = GameManager.State.Employees.Candidates.NumPossibleHires;
		bool flag = numPossibleHires > 0;
		Notification.SetBool(IsVisibleHash, flag && base.Interactable);
		if (flag && numPossibleHires != previousNumHires)
		{
			previousNumHires = numPossibleHires;
			Number.text = numPossibleHires.ToString();
		}
	}
}

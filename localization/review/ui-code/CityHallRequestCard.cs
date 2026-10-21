using TMPro;
using UnityEngine;

public class CityHallRequestCard : ListUIItem
{
	public CityHallRequestTypes RequestType;

	[SerializeField]
	private TextMeshProUGUI Title;

	[SerializeField]
	private TextMeshProUGUI Description;

	[SerializeField]
	private Animator Tick;

	private bool isChecked;

	public bool IsChecked
	{
		get
		{
			return isChecked;
		}
		set
		{
			isChecked = value;
			Tick.SetBool("IsVisible", isChecked);
		}
	}

	protected override void OnClick()
	{
		IsChecked = !IsChecked;
	}

	protected override void Awake()
	{
		base.Awake();
	}

	private void OnEnable()
	{
		Title.text = RequestType.GetTitle();
		Description.text = RequestType.GetDescription();
		IsChecked = GameManager.State.CityHall.Requests.Contains(RequestType);
		base.IsInteractable = GameManager.State.CityHall.CanSendRequest(RequestType);
	}
}

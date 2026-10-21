using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CallListItem : MapListItem
{
	[SerializeField]
	private Image TitleBackground;

	[SerializeField]
	private TextMeshProUGUI TitleText;

	[SerializeField]
	private TextMeshProUGUI TimeText;

	[SerializeField]
	private TextMeshProUGUI PlaceText;

	private Assignment call;

	private TimedAssignment timedCall;

	private MapPin pin;

	private bool removing;

	private float timeSinceUpdate = 1f;

	private Animator animator;

	private static int ExitParameter = Animator.StringToHash("Exit");

	public void Initialize(Assignment call)
	{
		this.call = call;
		timedCall = call as TimedAssignment;
		TimeText.gameObject.SetActive(timedCall != null);
		TitleText.text = call.Title;
		PlaceText.text = call.Location.Name;
		UpdateInfo();
	}

	public void SetPin(MapPin pin)
	{
		this.pin = pin;
	}

	private void Update()
	{
		UpdateInfo();
		RemoveIfNeeded();
	}

	private void RemoveIfNeeded()
	{
		if (!removing && (call.OfficersSent || call.TimedOut))
		{
			removing = true;
			animator.SetBool(ExitParameter, value: true);
			Object.Destroy(base.gameObject, 1f);
		}
	}

	private void UpdateInfo()
	{
		timeSinceUpdate += Time.deltaTime;
		if (!(timeSinceUpdate < 0.2f))
		{
			timeSinceUpdate = 0f;
			TitleBackground.color = call.Color;
			TitleText.color = call.TextColor;
			if (timedCall != null)
			{
				TimeText.text = timedCall.RemainingTimeText;
				TimeText.color = timedCall.TextColor;
			}
		}
	}

	protected override void OnSelect()
	{
		pin.GetComponent<Button>().OnSelect(null);
	}

	protected override void OnDeselect()
	{
		pin.GetComponent<Button>().OnDeselect(null);
	}

	protected override void OnClick()
	{
		if (!removing && !call.IsCallFinished)
		{
			Map.ShowDispatchWindow(call);
		}
	}

	protected override void Awake()
	{
		base.Awake();
		animator = GetComponent<Animator>();
	}
}

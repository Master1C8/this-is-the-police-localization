using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class MapPin : NoFocusButton, IPointerExitHandler, IEventSystemHandler, IPointerEnterHandler
{
	[SerializeField]
	private Graphic Background;

	[SerializeField]
	private TextMeshProUGUI TimeText;

	private Assignment call;

	private TimedAssignment timedCall;

	private CallListItem callListItem;

	private Animator animator;

	private static int EndingParameter = Animator.StringToHash("Ending");

	private static int ExitParameter = Animator.StringToHash("Exit");

	private float timeSinceUpdate = 1f;

	private bool removing;

	void IPointerEnterHandler.OnPointerEnter(PointerEventData eventData)
	{
		callListItem.GetComponent<Button>().OnSelect(null);
	}

	void IPointerExitHandler.OnPointerExit(PointerEventData eventData)
	{
		callListItem.GetComponent<Button>().OnDeselect(null);
	}

	public void Initialize(Assignment call)
	{
		this.call = call;
		if (Background != null)
		{
			Background.color = call.Color;
		}
		timedCall = call as TimedAssignment;
		GetComponent<RectTransform>().anchoredPosition = MapRoutePlanner.GetPositionOnMap2D(call.Location.Position);
		UpdateInfo();
		if (call is Crime)
		{
			MapSoundManager.OnCrimeInProgress(call as Crime);
		}
	}

	public void SetCallListItem(CallListItem callListItem)
	{
		this.callListItem = callListItem;
	}

	public void Select()
	{
		GetComponent<Button>().OnSelect(null);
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

	private void Update()
	{
		UpdateInfo();
		RemoveIfNeeded();
	}

	private void UpdateInfo()
	{
		timeSinceUpdate += Time.deltaTime;
		if (timeSinceUpdate < 0.2f)
		{
			return;
		}
		timeSinceUpdate = 0f;
		if (timedCall != null)
		{
			if (Background != null)
			{
				Background.color = call.Color;
			}
			TimeText.text = timedCall.RemainingTimeText;
			TimeText.color = call.TextColor;
		}
		animator.SetBool(EndingParameter, call.IsCritical);
	}

	private void RemoveIfNeeded()
	{
		if (!removing && (call.OfficersSent || call.TimedOut))
		{
			removing = true;
			GetComponent<Animator>().SetBool(ExitParameter, value: true);
			Object.Destroy(base.gameObject, 1f);
		}
	}
}

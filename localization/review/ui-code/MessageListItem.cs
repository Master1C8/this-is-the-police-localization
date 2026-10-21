using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MessageListItem : MapListItem
{
	[SerializeField]
	private Image TitleBackground;

	[SerializeField]
	private TextMeshProUGUI TitleText;

	[SerializeField]
	private TextMeshProUGUI MessageText;

	private Action clickCallback;

	private Func<bool> shouldBeRemovedCallback;

	private static int NotifyParameter = Animator.StringToHash("Notify");

	private bool exited;

	private static int ExitParameter = Animator.StringToHash("Exit");

	private Animator animator;

	public string Title { get; private set; }

	public string Message { get; private set; }

	public event MessageItemDelegate OnClicked;

	public void Initialize(string title, string message, Action clickCallback, Func<bool> shouldBeRemovedCallback)
	{
		Title = title;
		Message = message;
		TitleText.text = title;
		MessageText.text = message;
		this.clickCallback = clickCallback;
		this.shouldBeRemovedCallback = shouldBeRemovedCallback;
	}

	public void PlayNotify()
	{
		animator.SetTrigger(NotifyParameter);
	}

	private void Update()
	{
		if (!exited && shouldBeRemovedCallback != null && shouldBeRemovedCallback())
		{
			Exit();
		}
	}

	protected override void OnClick()
	{
		if (!exited)
		{
			if (clickCallback != null)
			{
				clickCallback();
			}
			clickCallback = null;
			if (this.OnClicked != null)
			{
				this.OnClicked();
			}
			Exit();
		}
	}

	private void Exit()
	{
		exited = true;
		animator.SetBool(ExitParameter, value: true);
		UnityEngine.Object.Destroy(base.gameObject, 1f);
	}

	protected override void Awake()
	{
		base.Awake();
		animator = GetComponent<Animator>();
	}
}

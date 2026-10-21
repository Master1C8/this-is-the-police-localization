using System;
using TMPro;
using UnityEngine;

public class ClimaxNoteItem : MapListItem
{
	[SerializeField]
	private Animator Animator;

	[SerializeField]
	private TextMeshProUGUI TitleText;

	[SerializeField]
	private TextMeshProUGUI MessageText;

	[SerializeField]
	private GameObject NewIcon;

	private Action clickCallback;

	private static int EnterInstantlyParameter = Animator.StringToHash("EnterInstantly");

	private static int NotifyParameter = Animator.StringToHash("Notify");

	public bool IsNew
	{
		get
		{
			return NewIcon.activeSelf;
		}
		set
		{
			NewIcon.SetActive(value);
		}
	}

	public event MessageItemDelegate OnClicked;

	public void Initialize(ClimaxNote note, bool enterInstantly, Action clickCallback)
	{
		TitleText.text = note.Name;
		MessageText.text = note.ShortDescription;
		this.clickCallback = clickCallback;
		if (enterInstantly)
		{
			Animator.SetTrigger(EnterInstantlyParameter);
		}
		base.HasMiHeight = true;
	}

	public void PlayNotify()
	{
		Animator.SetTrigger(NotifyParameter);
	}

	protected override void OnClick()
	{
		if (clickCallback != null)
		{
			clickCallback();
		}
		if (this.OnClicked != null)
		{
			this.OnClicked();
		}
	}
}

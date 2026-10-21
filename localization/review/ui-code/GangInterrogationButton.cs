using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GangInterrogationButton : ListUIItem
{
	[SerializeField]
	private TextMeshProUGUI Text;

	[SerializeField]
	private Animator Animator;

	private Action callback;

	private LayoutElement element;

	private float initialHeight;

	private bool clicked;

	private bool isHiding;

	private float hideTimer;

	public int AnswerIndex { get; private set; }

	public void Initialize(string text, Action callback)
	{
		this.callback = callback;
		Text.text = text;
		element = GetComponent<LayoutElement>();
		initialHeight = element.preferredHeight;
		Enter();
	}

	public void Exit()
	{
		Animator.SetTrigger("Exit");
	}

	protected override void OnClick()
	{
		if (clicked || isHiding)
		{
			return;
		}
		clicked = true;
		if (callback != null)
		{
			callback();
			callback = null;
		}
		Animator.SetTrigger("Select");
		GangInterrogationButton[] componentsInChildren = base.transform.parent.GetComponentsInChildren<GangInterrogationButton>();
		foreach (GangInterrogationButton gangInterrogationButton in componentsInChildren)
		{
			if (gangInterrogationButton != this)
			{
				gangInterrogationButton.Hide();
			}
		}
	}

	private void Enter()
	{
		Animator.SetTrigger("Enter");
	}

	private void Hide()
	{
		Animator.SetTrigger("Hide");
		isHiding = true;
	}

	private void Update()
	{
		if (isHiding && hideTimer < 1f)
		{
			hideTimer += Time.deltaTime * 2f;
			hideTimer = Mathf.Clamp01(hideTimer);
			element.preferredHeight = Mathf.Lerp(initialHeight, 0f, hideTimer);
		}
	}
}

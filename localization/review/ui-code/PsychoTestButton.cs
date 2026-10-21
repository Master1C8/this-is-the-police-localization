using System;
using TMPro;
using UnityEngine;

public class PsychoTestButton : ListUIItem
{
	[SerializeField]
	private TextMeshProUGUI Text;

	[SerializeField]
	private Animator Animator;

	private Action<PsychoTestButton> callback;

	public int AnswerIndex { get; private set; }

	public void Initialize(int index, string answer, Action<PsychoTestButton> callback)
	{
		this.callback = callback;
		AnswerIndex = index;
		Text.text = answer;
		Enter();
	}

	private void Enter()
	{
		Animator.SetTrigger("Enter");
	}

	public void Exit()
	{
		Animator.SetTrigger("Exit");
	}

	protected override void OnClick()
	{
		callback(this);
		Animator.SetTrigger("Select");
		PsychoTestButton[] componentsInChildren = base.transform.parent.GetComponentsInChildren<PsychoTestButton>();
		foreach (PsychoTestButton psychoTestButton in componentsInChildren)
		{
			if (psychoTestButton != this)
			{
				psychoTestButton.Animator.SetTrigger("Hide");
			}
		}
	}
}

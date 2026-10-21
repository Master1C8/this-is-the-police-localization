using TMPro;
using UnityEngine;

public class PCAnswerButton : ListUIItem
{
	[SerializeField]
	private TextMeshProUGUI Text;

	private string fullAnswer;

	public int AnswerIndex { get; private set; }

	public void Initialize(int index, string shortAnswer, string fullAnswer)
	{
		AnswerIndex = index;
		Text.text = shortAnswer;
		this.fullAnswer = fullAnswer;
		Enter();
	}

	private void Enter()
	{
		GetComponent<Animator>().SetTrigger("Enter");
	}

	public void Exit()
	{
		GetComponent<Animator>().SetTrigger("Exit");
	}

	public void OnChangeTextToLongAnswer()
	{
		Text.text = fullAnswer;
	}

	protected override void OnClick()
	{
		CameraFlashes.OnAnswerSelected();
		PressConferenceScreen.OnAnswerSelected(AnswerIndex);
		GetComponent<Animator>().SetTrigger("Select");
		PCAnswerButton[] componentsInChildren = base.transform.parent.GetComponentsInChildren<PCAnswerButton>();
		foreach (PCAnswerButton pCAnswerButton in componentsInChildren)
		{
			if (pCAnswerButton != this)
			{
				pCAnswerButton.GetComponent<Animator>().SetTrigger("Hide");
			}
		}
	}
}

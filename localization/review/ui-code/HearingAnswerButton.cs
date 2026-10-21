using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class HearingAnswerButton : ListUIItem
{
	[SerializeField]
	private TextMeshProUGUI Text;

	[SerializeField]
	private GameObject IconRoot;

	[SerializeField]
	private Image Icon;

	private string fullAnswer;

	public int AnswerIndex { get; private set; }

	public void Initialize(int index, string shortAnswer, string fullAnswer, TotemIcons icon)
	{
		AnswerIndex = index;
		Text.text = shortAnswer;
		this.fullAnswer = fullAnswer;
		if (icon == TotemIcons.None)
		{
			IconRoot.SetActive(value: false);
		}
		else
		{
			IconRoot.SetActive(value: true);
			Icon.sprite = icon.GetSprite();
		}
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
		GetComponent<Button>().interactable = false;
		HearingScreen.OnAnswerSelected(AnswerIndex);
		GetComponent<Animator>().SetTrigger("Select");
		HearingAnswerButton[] componentsInChildren = base.transform.parent.GetComponentsInChildren<HearingAnswerButton>();
		foreach (HearingAnswerButton hearingAnswerButton in componentsInChildren)
		{
			if (hearingAnswerButton != this)
			{
				hearingAnswerButton.GetComponent<Animator>().SetTrigger("Hide");
				hearingAnswerButton.GetComponent<Button>().interactable = false;
			}
		}
	}
}

using System;
using TMPro;
using UnityEngine;

public class PromotionTutorialAnimation : MonoBehaviour
{
	[SerializeField]
	private Animator Animator;

	[SerializeField]
	private TextMeshProUGUI BadgeCount;

	[SerializeField]
	private ShiftEmployeeCard EmployeeCard;

	private Action callback;

	public void PlayAnimation(Action callback)
	{
		this.callback = callback;
		if (InputManager.UsingGamepad)
		{
			Animator.SetTrigger("GamePadTutorial");
		}
		else
		{
			Animator.SetTrigger("MouseTutorial");
		}
	}

	public void OnDoPromotion()
	{
		BadgeCount.text = "2";
		EmployeeCard.DoPromoteTutorial();
	}

	public void OnAnimationFinished()
	{
		callback();
	}

	private void Awake()
	{
		Employee employee = new Employee();
		employee.Initialize("COP0017");
		employee.Professionalism = 120;
		employee.Badges = 1;
		EmployeeCard.GetComponent<EmployeeCard>().Initialize(employee);
	}

	private void LateUpdate()
	{
		EmployeeCard.transform.localScale = new Vector3(2f, 2f, 2f);
	}
}

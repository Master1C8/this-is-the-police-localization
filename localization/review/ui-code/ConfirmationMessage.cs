using System;
using TMPro;
using UnityEngine;

public class ConfirmationMessage : MonoBehaviour
{
	[SerializeField]
	private Animator ConfirmationMessageAnimator;

	[SerializeField]
	private TextMeshProUGUI ConfirmationMessageText;

	[SerializeField]
	private Animator ResultMessageAnimator;

	[SerializeField]
	private TextMeshProUGUI ResultMessageText;

	private bool isShowingConfirmation;

	private bool isShowingResult;

	private bool shouldShowResult;

	private static int IsVisibleHash = Animator.StringToHash("IsVisible");

	private Action acceptCallback;

	private Action closeCallback;

	public void Show(string confirmationMessage, string resultMessage, Action acceptCallback, Action closeCallback)
	{
		InputManager.GetExclusiveFocus(base.gameObject);
		this.acceptCallback = acceptCallback;
		this.closeCallback = closeCallback;
		isShowingConfirmation = true;
		isShowingResult = false;
		ConfirmationMessageText.text = confirmationMessage;
		ConfirmationMessageAnimator.SetBool(IsVisibleHash, value: true);
		shouldShowResult = !string.IsNullOrEmpty(resultMessage);
		if (shouldShowResult)
		{
			ResultMessageText.text = resultMessage;
		}
		ResultMessageAnimator.SetBool(IsVisibleHash, value: false);
	}

	public void Hide()
	{
		if (isShowingConfirmation || isShowingResult)
		{
			InputManager.ReleaseExclusiveFocus();
			ConfirmationMessageAnimator.SetBool(IsVisibleHash, value: false);
			ResultMessageAnimator.SetBool(IsVisibleHash, value: false);
			isShowingConfirmation = false;
			isShowingResult = false;
		}
	}

	public void OnYes()
	{
		if (isShowingConfirmation)
		{
			isShowingConfirmation = false;
			RaiseCallback(ref acceptCallback);
			ConfirmationMessageAnimator.SetBool(IsVisibleHash, value: false);
			if (shouldShowResult)
			{
				ResultMessageAnimator.SetBool(IsVisibleHash, value: true);
				isShowingResult = true;
			}
			else
			{
				InputManager.ReleaseExclusiveFocus();
				RaiseCallback(ref closeCallback);
			}
		}
	}

	public void OnNo()
	{
		if (isShowingConfirmation)
		{
			Hide();
			RaiseCallback(ref closeCallback);
		}
	}

	public void OnOK()
	{
		if (isShowingResult)
		{
			Hide();
			RaiseCallback(ref closeCallback);
		}
	}

	private void OnEnable()
	{
		Hide();
	}

	private void OnDisable()
	{
		Hide();
	}

	private void RaiseCallback(ref Action callback)
	{
		Action action = callback;
		callback = null;
		action?.Invoke();
	}
}

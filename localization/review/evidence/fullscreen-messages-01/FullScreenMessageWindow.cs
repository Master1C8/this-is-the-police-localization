using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class FullScreenMessageWindow : BaseWindow
{
	[SerializeField]
	private TextMeshProUGUI MessageText;

	[SerializeField]
	private Button Option1Button;

	[SerializeField]
	private TextMeshProUGUI Option1Text;

	[SerializeField]
	private Button Option2Button;

	[SerializeField]
	private TextMeshProUGUI Option2Text;

	[SerializeField]
	private UIGroupNavigation GroupNavigation;

	private Action<int> callback;

	private UIGroupNavigation activatedNavigation;

	private Action closeCallback;

	public void Show(string message, string option1, string option2, Action<int> callback)
	{
		this.callback = callback;
		MessageText.text = message;
		if (string.IsNullOrEmpty(option1))
		{
			Option1Button.gameObject.SetActive(value: false);
		}
		else
		{
			Option1Button.gameObject.SetActive(value: true);
			Option1Text.text = option1;
		}
		if (string.IsNullOrEmpty(option2))
		{
			Option2Button.gameObject.SetActive(value: false);
		}
		else
		{
			Option2Button.gameObject.SetActive(value: true);
			Option2Text.text = option2;
		}
		activatedNavigation = null;
		Open();
	}

	protected override void Update()
	{
		base.Update();
		if (UIGroupNavigation.CurrentActiveGroup != GroupNavigation)
		{
			activatedNavigation = UIGroupNavigation.CurrentActiveGroup;
			GroupNavigation.Activate(autoActivate: true);
		}
	}

	public void Hide(Action callback)
	{
		closeCallback = callback;
		Close();
	}

	protected override void OnClose()
	{
		base.OnClose();
		Action action = closeCallback;
		closeCallback = null;
		action?.Invoke();
		if (activatedNavigation != null)
		{
			if (activatedNavigation.IsAutoActivated)
			{
				activatedNavigation.Activate(autoActivate: true);
			}
			else
			{
				activatedNavigation.Activate();
			}
			activatedNavigation = null;
		}
	}

	public void SelectOption(int option)
	{
		Action<int> action = callback;
		callback = null;
		action?.Invoke(option);
	}
}

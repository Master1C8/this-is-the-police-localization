using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class RenameEmployeeWindow : BaseWindow
{
	[SerializeField]
	private EmployeeCard Card;

	[SerializeField]
	private TextMeshProUGUI SurnameOnCard;

	[SerializeField]
	private TMP_InputField Name;

	[SerializeField]
	private TMP_InputField Surname;

	[SerializeField]
	private UIButtonActionActivator AcceptButtonActivator;

	[SerializeField]
	private Button AcceptButton;

	private Employee employee;

	private Action<bool> closeCallback;

	private bool accepted;

	private InputDevices? previoudDevice;

	private bool nameSelected;

	private bool closing;

	public void Show(Employee employee, Action<bool> callback)
	{
		closeCallback = callback;
		this.employee = employee;
		accepted = false;
		Open();
		Card.Initialize(employee);
		Name.text = employee.Name;
		Surname.text = employee.Surname;
		closing = false;
		AcceptButton.interactable = true;
	}

	protected override void Update()
	{
		base.Update();
		InputDevices? inputDevices = previoudDevice;
		if (!inputDevices.HasValue || previoudDevice.Value != InputManager.CurrentDevice)
		{
			if (InputManager.CurrentDevice == InputDevices.MouseAndKeyboard)
			{
				AcceptButtonActivator.SetAction(new InputActions[1] { InputActions.Submit });
			}
			else
			{
				AcceptButtonActivator.SetAction(new InputActions[1] { InputActions.Action2 });
			}
			previoudDevice = InputManager.CurrentDevice;
		}
		if (InputManager.GetButtonDown("Next") || InputManager.GetButtonDown("Previous"))
		{
			nameSelected = !nameSelected;
			if (nameSelected)
			{
				Name.Select();
			}
			else
			{
				Surname.Select();
			}
		}
	}

	protected override void OnOpen()
	{
		base.OnOpen();
		Name.Select();
		nameSelected = true;
	}

	public void OnNameChanged()
	{
		SurnameOnCard.text = Surname.text.Trim();
		AcceptButton.interactable = !string.IsNullOrEmpty(Name.text.Trim()) && !string.IsNullOrEmpty(Surname.text.Trim());
	}

	public void Accept()
	{
		if (!closing)
		{
			closing = true;
			NameOverride nameOverride = new NameOverride();
			nameOverride.Id = employee.Id;
			nameOverride.Name = Name.text.Trim();
			nameOverride.Surname = Surname.text.Trim();
			GameManager.State.Sandbox.NameOverrides.Add(nameOverride);
			accepted = true;
			Close();
		}
	}

	public void Cancel()
	{
		if (!closing)
		{
			closing = true;
			accepted = false;
			Close();
		}
	}

	protected override void OnClose()
	{
		Action<bool> action = closeCallback;
		closeCallback = null;
		action(accepted);
		base.OnClose();
	}
}

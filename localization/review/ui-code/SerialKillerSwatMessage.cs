using System;
using TMPro;
using UnityEngine;

public class SerialKillerSwatMessage : BaseWindowSingleton<SerialKillerSwatMessage>
{
	[SerializeField]
	private EmployeeCard Card;

	[SerializeField]
	private TextMeshProUGUI Name;

	[SerializeField]
	private TextMeshProUGUI Message;

	private Action callback;

	public void Show(Employee survivor, Employee dead, Action callback)
	{
		this.callback = callback;
		Card.Initialize(survivor);
		Name.text = survivor.Surname;
		Message.text = string.Format(TextDatabase.GetLocalizedText("SerialKillerSwatMessageMessage"), dead.Surname);
		Open();
	}

	protected override void OnClose()
	{
		callback();
		callback = null;
	}
}

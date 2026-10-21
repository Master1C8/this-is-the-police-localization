using TMPro;
using UnityEngine;

public class SecretAccountWindow : BaseWindowSingleton<SecretAccountWindow>
{
	[SerializeField]
	[Space(20f)]
	private TextMeshProUGUI RegularAmount;

	[SerializeField]
	private TextMeshProUGUI SecretAmount;

	[SerializeField]
	private int TransactionStep = 100;

	[SerializeField]
	private AudioSource AudioSource;

	[SerializeField]
	private AudioClip DepositSound;

	[SerializeField]
	private AudioClip WithdrawSound;

	[ContextMenu("Open")]
	public override void Open()
	{
		UpdateText();
		base.Open();
	}

	public void Deposit()
	{
		if (GameManager.State.Atticus.DepositMoneyToSecretAccount(TransactionStep))
		{
			WithdrawSound.PlayOneShot(AudioSource);
			UpdateText();
		}
	}

	public void Withdraw()
	{
		if (GameManager.State.Atticus.WithdrawMonryFromSecretAccount(TransactionStep))
		{
			WithdrawSound.PlayOneShot(AudioSource);
			UpdateText();
		}
	}

	private void UpdateText()
	{
		RegularAmount.text = TextFormatter.Money(GameManager.State.Jack.Money);
		SecretAmount.text = TextFormatter.Money(GameManager.State.Atticus.SecretAccountAmount);
	}
}

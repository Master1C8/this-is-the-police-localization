using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PokerBetControls : MonoBehaviour
{
	[SerializeField]
	private TextMeshProUGUI Text;

	[SerializeField]
	private TextMeshProUGUI AmountText;

	[SerializeField]
	private TextMeshProUGUI BetButtonText;

	[SerializeField]
	private Button IncreaseButton;

	[SerializeField]
	private Button DecreaseButton;

	private int minAmount;

	private int maxAmount;

	private int step;

	private int currentAmount;

	private Action<int> callback;

	public void Open(bool raising, int minAmount, int maxAmount, int step, Action<int> callback)
	{
		this.callback = callback;
		base.gameObject.SetActive(value: true);
		this.minAmount = minAmount;
		this.maxAmount = maxAmount;
		this.step = step;
		currentAmount = minAmount;
		UpdateUI();
		Text.text = ((!raising) ? TextDatabase.GetLocalizedText("PokerBetBy") : TextDatabase.GetLocalizedText("PokerRaiseBy"));
		BetButtonText.text = ((!raising) ? TextDatabase.GetLocalizedText("PokerBet") : TextDatabase.GetLocalizedText("PokerRaise"));
	}

	public void Bet()
	{
		base.gameObject.SetActive(value: false);
		callback(currentAmount);
		callback = null;
	}

	public void GoBack()
	{
		base.gameObject.SetActive(value: false);
		callback(0);
		callback = null;
	}

	public void Increase()
	{
		currentAmount += step;
		UpdateUI();
	}

	public void Decrease()
	{
		currentAmount -= step;
		UpdateUI();
	}

	private void UpdateUI()
	{
		AmountText.text = TextFormatter.Money(currentAmount);
		IncreaseButton.interactable = currentAmount <= maxAmount - step;
		DecreaseButton.interactable = currentAmount >= minAmount + step;
	}

	private void OnEnable()
	{
		InputManager.GetExclusiveFocus(base.gameObject);
	}

	private void OnDisable()
	{
		InputManager.ReleaseExclusiveFocus();
	}
}

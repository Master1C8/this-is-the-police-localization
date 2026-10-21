using TMPro;
using UnityEngine;

public class DeadSoulMoneyAnimator : MonoBehaviour
{
	[SerializeField]
	private Animator Animator;

	[SerializeField]
	private TextMeshProUGUI Title;

	[SerializeField]
	private TextMeshProUGUI MoneyAmount;

	private int addedAmount;

	private static int AddAmountHash = Animator.StringToHash("AddAmount");

	private static int ShowTotalHash = Animator.StringToHash("ShowTotal");

	private int currentAmount;

	public void AddAmount(string name, int amount)
	{
		addedAmount = amount;
		Title.text = name + " +" + TextFormatter.Money(amount);
		Animator.SetTrigger(AddAmountHash);
	}

	public void ShowTotal()
	{
		Title.text = TextDatabase.GetLocalizedText("IncomeTotal");
		Animator.SetTrigger(ShowTotalHash);
	}

	public void OnChangeAmount()
	{
		currentAmount += addedAmount;
		MoneyAmount.text = TextFormatter.Money(currentAmount);
	}

	private void OnEnable()
	{
		currentAmount = 0;
		addedAmount = 0;
		MoneyAmount.text = TextFormatter.Money(0);
	}
}

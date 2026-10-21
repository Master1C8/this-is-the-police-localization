using TMPro;
using UnityEngine;

public class DebugMoneyChanger : MonoBehaviour
{
	[SerializeField]
	private TextMeshProUGUI ValueText;

	[SerializeField]
	private int Step = 100;

	public void Add()
	{
		if (GameManager.GameInitialized)
		{
			int value = GameManager.State.Jack.Money + Step;
			value = Mathf.Clamp(value, 0, int.MaxValue);
			GameManager.State.Jack.Money = value;
			UpdateValue();
		}
	}

	public void Subtract()
	{
		if (GameManager.GameInitialized)
		{
			int value = GameManager.State.Jack.Money - Step;
			value = Mathf.Clamp(value, 0, int.MaxValue);
			GameManager.State.Jack.Money = value;
			UpdateValue();
		}
	}

	private void Start()
	{
		UpdateValue();
	}

	public void UpdateValue()
	{
		if (GameManager.GameInitialized)
		{
			ValueText.text = TextFormatter.Money(GameManager.State.Jack.Money);
		}
	}
}

using TMPro;
using UnityEngine;

public class PokerPotUIItem : MonoBehaviour
{
	[SerializeField]
	private TextMeshProUGUI PotAmount;

	[SerializeField]
	private AudioSource AudioSource;

	[SerializeField]
	private AudioClip[] PotSounds;

	private PokerGame game;

	private int previousPot;

	public void Initialize(PokerGame game)
	{
		this.game = game;
	}

	private void Update()
	{
		if (game != null && game.Pot.Amount != previousPot)
		{
			int num = Mathf.Abs(game.Pot.Amount - previousPot);
			previousPot = game.Pot.Amount;
			PotAmount.text = TextFormatter.Money(game.Pot.Amount);
			int num2 = Mathf.Clamp(num / game.MinimumBet - 1, 0, PotSounds.Length - 1);
			PotSounds[num2].PlayOneShot(AudioSource);
		}
	}
}

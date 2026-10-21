public class PokerPlayerHuman : PokerPlayer
{
	public override string Name => TextDatabase.GetLocalizedText("PokerPlayerName1");

	public PokerPlayerHuman(PokerGame game, int money)
		: base(game, money)
	{
	}
}

public static class PokerHandTypesExtensions
{
	public static string GetText(this PokerHandTypes hand)
	{
		return TextDatabase.GetLocalizedText("Poker" + hand);
	}
}

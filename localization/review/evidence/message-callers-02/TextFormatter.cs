using System.Globalization;

public static class TextFormatter
{
	public static string Money(int amount)
	{
		return string.Format(CultureInfo.InvariantCulture, "${0:N0}", amount);
	}
}

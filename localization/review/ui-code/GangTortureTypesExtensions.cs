public static class GangTortureTypesExtensions
{
	public static string GetTitle(this GangTortureTypes torture)
	{
		return TextDatabase.GetLocalizedText("Torture" + torture);
	}

	public static string GetDescription(this GangTortureTypes torture)
	{
		return TextDatabase.GetLocalizedText(string.Concat("Torture", torture, "Description"));
	}
}

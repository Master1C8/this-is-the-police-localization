using System;

public class RGInvestigationClueTexts : LocalizedTextCollection
{
	private RGInvestigation investigation;

	public override string this[int index] => GetText(investigation.RGIClues[index]);

	public RGInvestigationClueTexts(RGInvestigation investigation)
	{
		this.investigation = investigation;
	}

	private string GetText(RGInvestigationClue clue)
	{
		return clue.ClueType switch
		{
			RGIClueTypes.Before => string.Format(TextDatabase.GetLocalizedText("RGIEvidenceBefore"), GetName(clue.First), GetName(clue.Second)), 
			RGIClueTypes.After => string.Format(TextDatabase.GetLocalizedText("RGIEvidenceAfter"), GetName(clue.First), GetName(clue.Second)), 
			RGIClueTypes.Between => string.Format(TextDatabase.GetLocalizedText("RGIEvidenceBetween"), GetName(clue.Middle), GetName(clue.First), GetName(clue.Second)), 
			_ => throw new Exception(), 
		};
	}

	private string GetName(int frame)
	{
		return "<b>" + investigation.GetFrameName(frame) + "</b>";
	}
}

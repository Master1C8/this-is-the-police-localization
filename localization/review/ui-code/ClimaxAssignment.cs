using UnityEngine;

public class ClimaxAssignment : TimedAssignment
{
	private ClimaxData data;

	public override string Title => TextDatabase.GetLocalizedText("Assault");

	public override string Description => TextDatabase.GetLocalizedText(base.Id + "_DESC");

	public int NumDetectives => data.NumDetectives;

	public override Color Color => GameParametersDatabase.Instance.ClimaxColor;

	public override Color TextColor => Color.white;

	public override string RemainingTimeText => (!HasNoDeadline) ? base.RemainingTimeText : string.Empty;

	public override bool IsCritical => !HasNoDeadline && base.IsCritical;

	public override bool TimedOut => HasNoDeadline ? GameManager.State.ShiftFinished : (base.TimedOut || !GameManager.State.Atticus.IsAvailable);

	public bool HasNoDeadline { get; private set; }

	public string Name => TextDatabase.GetLocalizedText(base.Id + "_NAME");

	public Sprite Portrait => ClimaxDatabase.GetPortrait(base.Id);

	public void Initialize(ClimaxData data)
	{
		this.data = data;
		base.Id = data.Id;
		HasNoDeadline = data.Duration == 0f;
		base.Location = new Location(LocationDatabase.Instance[data.LocationId]);
		base.RemainingTime = data.Duration;
		Time = GameUtilities.DataTimeToGameTime(data.Time);
	}

	protected override void OnOfficersArrived()
	{
		GameManager.State.Climax.UnlockNote(data.Id);
		FinishCall(successfullyArrived: true, goBackInstantly: false);
	}
}

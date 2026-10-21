using UnityEngine;

public class Location
{
	private Sprite dayImage;

	private Sprite nightImage;

	private LocationData data;

	public string Id => data.Id;

	public string Name => TextDatabase.GetLocalizedText(data.Id + "_NAME");

	public Vector3 Position => new Vector3(data.X, data.Y, 0f);

	public Sprite Image
	{
		get
		{
			if (GameManager.State.IsSnowing)
			{
				if (GameManager.State.IsDay)
				{
					return LocationDatabase.GetLocationWinterDayImage(Id);
				}
				return LocationDatabase.GetLocationWinterNightImage(Id);
			}
			if (GameManager.State.IsDay)
			{
				return LocationDatabase.GetLocationDayImage(Id);
			}
			return LocationDatabase.GetLocationNightImage(Id);
		}
	}

	public Location(LocationData data)
	{
		this.data = data;
	}
}

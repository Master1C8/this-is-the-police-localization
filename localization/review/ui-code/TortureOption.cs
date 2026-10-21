using UnityEngine;

public class TortureOption
{
	private GangTortureData data;

	public string Id => data.Id;

	public GangTortureTypes Type => data.Type;

	public string Title => data.Type.GetTitle();

	public string Description => data.Type.GetDescription();

	public int HP => data.HP;

	public int WP => data.WP;

	public AudioClip Sound => Resources.Load<AudioClip>("Sounds/Tortures/" + data.Type);

	public TortureOption(GangTortureData data)
	{
		this.data = data;
	}
}

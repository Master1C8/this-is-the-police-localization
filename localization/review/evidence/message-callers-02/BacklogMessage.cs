using System;

[Serializable]
public class BacklogMessage
{
	public int Id { get; set; }

	public int Day { get; set; }

	public string Title { get; set; }

	public string Sender { get; set; }

	public string Text { get; set; }

	public string ImagePath { get; set; }

	public string AudioPath { get; set; }

	public BacklogItemProgress Progress { get; set; }
}

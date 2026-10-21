using TMPro;
using UnityEngine;

public class UITextLocalizer : MonoBehaviour
{
	[SerializeField]
	private TextMeshProUGUI Text;

	[SerializeField]
	[InspectorButton("Create Sheet Entry", "CreateSheetEntry", false, 50f)]
	private string TextId;

	private void Reset()
	{
		Text = GetComponent<TextMeshProUGUI>();
	}

	private void OnEnable()
	{
		Localize();
	}

	public void Localize()
	{
		if (!(Text == null) && TextId != null)
		{
			Text.text = TextDatabase.GetLocalizedText(TextId);
		}
	}
}

using System.Text;
using TMPro;
using UnityEngine;

public class Credits : MonoBehaviour
{
	private const string BoldStart = "<b>";

	private const string BoldEnd = "</b>";

	[SerializeField]
	private RectTransform RectTransform;

	[SerializeField]
	private RectTransform ItemsRoot;

	[SerializeField]
	private TextMeshProUGUI MainText;

	[SerializeField]
	private TextMeshProUGUI[] Columns;

	private float? previousY;

	public void Initialize()
	{
		InitializeText();
	}

	public void Show()
	{
		base.gameObject.SetActive(value: true);
	}

	public void SetPosition(float position)
	{
		float a = (0f - RectTransform.sizeDelta.y) * 0.5f;
		float y = ItemsRoot.sizeDelta.y;
		float b = RectTransform.sizeDelta.y * 0.5f + y;
		float num = Mathf.Lerp(a, b, position);
		if (previousY.HasValue)
		{
			num = Mathf.Lerp(previousY.Value, num, 0.5f);
		}
		previousY = num;
		ItemsRoot.anchoredPosition = new Vector2(0f, num);
	}

	[ContextMenu("Initialize Text")]
	private void InitializeText()
	{
		int num = 0;
		StringBuilder stringBuilder = new StringBuilder();
		StringBuilder[] array = new StringBuilder[Columns.Length];
		for (int i = 0; i < Columns.Length; i++)
		{
			array[i] = new StringBuilder();
		}
		CreditsData[] items = CreditsDatabase.Instance.Items;
		foreach (CreditsData creditsData in items)
		{
			if (creditsData.Format == CreditsFormats.Small)
			{
				array[num].AppendLine(creditsData.Text);
				num++;
				num %= Columns.Length;
			}
			else if (creditsData.Format == CreditsFormats.Bold)
			{
				stringBuilder.Append("<b>");
				stringBuilder.Append(creditsData.Text);
				stringBuilder.Append("</b>");
				stringBuilder.AppendLine();
			}
			else
			{
				stringBuilder.AppendLine(creditsData.Text);
			}
		}
		MainText.text = stringBuilder.ToString();
		for (int k = 0; k < Columns.Length; k++)
		{
			Columns[k].text = array[k].ToString();
		}
	}

	[ContextMenu("MoveToStart")]
	private void MoveToStart()
	{
		SetPosition(0f);
	}

	[ContextMenu("MoveToEnd")]
	private void MoveToEnd()
	{
		SetPosition(1f);
	}
}

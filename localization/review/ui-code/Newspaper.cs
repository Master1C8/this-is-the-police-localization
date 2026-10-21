using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class Newspaper : MonoBehaviour
{
	[SerializeField]
	private TextMeshProUGUI Day;

	[SerializeField]
	private TextMeshProUGUI Date;

	[SerializeField]
	private TextMeshProUGUI Title;

	[SerializeField]
	private Image Stain;

	[SerializeField]
	private GameObject[] ColumnVariations;

	public void Initialize(string title)
	{
		Day.text = GameManager.State.Day.ToString();
		Date.text = GameUtilities.DateToStringLong(GameManager.State.Date);
		Title.text = title;
		if (GameSettings.Current.Language == SystemLanguage.Japanese || GameSettings.Current.Language == SystemLanguage.Chinese)
		{
			Title.lineSpacing = 0f;
		}
		else
		{
			Title.lineSpacing = -20f;
		}
		int num = Random.Range(0, ColumnVariations.Length);
		for (int i = 0; i < ColumnVariations.Length; i++)
		{
			ColumnVariations[i].SetActive(i == num);
		}
		bool flag = Random.Range(0, 100) < 50;
		Stain.gameObject.SetActive(flag);
		if (flag)
		{
			Stain.rectTransform.anchoredPosition = new Vector2(Random.Range(-330, 330), Random.Range(-220, 220));
			Stain.rectTransform.localEulerAngles = new Vector3(0f, 0f, Random.Range(0, 360));
		}
	}
}

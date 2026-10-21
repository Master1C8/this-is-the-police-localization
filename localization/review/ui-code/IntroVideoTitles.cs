using TMPro;
using UnityEngine;

public class IntroVideoTitles : MonoBehaviour
{
	[SerializeField]
	private GameObject TitlesRoot;

	[SerializeField]
	private TextMeshProUGUI Text;

	[SerializeField]
	private float PublisherTitleStartTime;

	[SerializeField]
	private float PublisherTitleEndTime;

	[SerializeField]
	private float DeveloperTitleStartTime;

	[SerializeField]
	private float DeveloperTitleEndTime;

	private bool publisherSet;

	private bool developerSet;

	private void Awake()
	{
		TitlesRoot.gameObject.SetActive(value: false);
		publisherSet = false;
		developerSet = false;
	}

	public void Initialize()
	{
		UpdateTitles(0f);
	}

	public void UpdateTitles(float time)
	{
		if (time >= PublisherTitleStartTime && time <= PublisherTitleEndTime)
		{
			SetPubliserTitle();
		}
		else if (time >= DeveloperTitleStartTime && time <= DeveloperTitleEndTime)
		{
			SetDeveloperTitle();
		}
		else
		{
			TitlesRoot.gameObject.SetActive(value: false);
		}
	}

	private void SetPubliserTitle()
	{
		if (!publisherSet)
		{
			publisherSet = true;
			TitlesRoot.gameObject.SetActive(value: true);
			Text.text = string.Format(TextDatabase.GetLocalizedText("IntroPublisherTitle"), "<font=\"Roboto-Black SDF\">" + TextDatabase.GetLocalizedText("PublisherName1") + "</font>", "<font=\"Roboto-Black SDF\">" + TextDatabase.GetLocalizedText("PublisherName2") + "</font>");
		}
	}

	private void SetDeveloperTitle()
	{
		if (!developerSet)
		{
			developerSet = true;
			TitlesRoot.gameObject.SetActive(value: true);
			Text.text = string.Format(TextDatabase.GetLocalizedText("IntroDeveloperTitle"), "<font=\"Roboto-Black SDF\">" + TextDatabase.GetLocalizedText("DeveloperName") + "</font>");
		}
	}
}

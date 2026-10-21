using TMPro;
using UnityEngine;

public class UpdateDataButton : MonoBehaviour
{
	[SerializeField]
	private TextMeshProUGUI Text;

	private bool isLoading;

	private bool downloadingAssets;

	private float timeSinceSucccess = 100f;

	public void UpdateData()
	{
		if (isLoading)
		{
			return;
		}
		isLoading = true;
		GoogleDataConnector.Instance.GetAllData(delegate
		{
			downloadingAssets = true;
			AssetServerConnector.DownloadNewAssets(delegate
			{
				isLoading = false;
				downloadingAssets = false;
			});
		});
	}

	private void Update()
	{
		if (!string.IsNullOrEmpty(GoogleDataConnector.Instance.CurrentStatus))
		{
			if (downloadingAssets)
			{
				Text.text = "Downloading Assets";
			}
			else
			{
				Text.text = GoogleDataConnector.Instance.CurrentStatus;
			}
		}
		if (!isLoading)
		{
			timeSinceSucccess += Time.deltaTime;
			if (timeSinceSucccess > 1f)
			{
				Text.text = "Update Data";
			}
		}
		else
		{
			timeSinceSucccess = 0f;
		}
	}
}

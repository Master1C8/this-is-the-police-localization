using System.Collections;
using TMPro;
using UnityEngine;

internal class ClearCacheButton : MonoBehaviour
{
	[SerializeField]
	private TextMeshProUGUI Text;

	public void ClearCache()
	{
		StartCoroutine(ClearCacheCoroutine());
	}

	private IEnumerator ClearCacheCoroutine()
	{
		AssetServerConnector.ClearCache();
		Text.text = "Cache Cleared";
		yield return new WaitForSeconds(1f);
		Text.text = "Clear Cache";
	}
}

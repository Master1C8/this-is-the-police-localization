using UnityEngine;

public class BuildVersionOverlay : MonoBehaviour
{
	private void Awake()
	{
		if (BuildInfo.Instance.ShowBetaOverlay)
		{
			GameObject target = base.transform.root.gameObject;
			Object.DontDestroyOnLoad(target);
		}
		else
		{
			base.gameObject.SetActive(value: false);
			Object.Destroy(base.gameObject);
		}
	}
}

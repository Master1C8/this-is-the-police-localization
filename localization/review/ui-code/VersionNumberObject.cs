using TMPro;
using UnityEngine;

public class VersionNumberObject : MonoBehaviour
{
	[SerializeField]
	private TextMeshProUGUI Text;

	private void Awake()
	{
		Text.text = "Version: " + BuildInfo.Instance.VersionNumber;
	}
}

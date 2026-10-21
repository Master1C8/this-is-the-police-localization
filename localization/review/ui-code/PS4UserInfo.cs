using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PS4UserInfo : MonoBehaviour
{
	[SerializeField]
	private RawImage Picture;

	[SerializeField]
	private TextMeshProUGUI Text;

	private void Awake()
	{
		base.gameObject.SetActive(value: false);
	}
}

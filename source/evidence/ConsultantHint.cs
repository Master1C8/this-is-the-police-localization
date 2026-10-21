using UnityEngine;

public class ConsultantHint : MonoBehaviour
{
	[SerializeField]
	private GameObject Root;

	[SerializeField]
	private GameObject Icon;

	[SerializeField]
	private GameObject HaveAllFrames;

	[SerializeField]
	private GameObject DontHaveAllFrames;

	public void Initialize(Investigation investigation)
	{
		if (!GameManager.State.Deputy.HiredConsultingDetective)
		{
			Root.SetActive(value: false);
			return;
		}
		Root.SetActive(value: true);
		if (investigation.HasAllCorrectFrames)
		{
			Icon.SetActive(value: true);
			HaveAllFrames.SetActive(value: true);
			DontHaveAllFrames.SetActive(value: false);
		}
		else
		{
			Icon.SetActive(value: false);
			HaveAllFrames.SetActive(value: false);
			DontHaveAllFrames.SetActive(value: true);
		}
	}
}

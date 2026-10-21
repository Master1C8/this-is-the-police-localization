using System.Collections;
using UnityEngine;

public class SandboxStartScreen : MonoBehaviour
{
	[SerializeField]
	private GenericTutorialWindow MessageWindow;

	[SerializeField]
	private SandboxStartWindow StartWindow;

	private IEnumerator Start()
	{
		GameManager.InitializeNewDay();
		yield return new WaitForSeconds(0.5f);
		if (GameSettings.Current.Tutorial.SandboxShown)
		{
			StartWindow.Show(null);
			yield break;
		}
		MessageWindow.Show(TextDatabase.GetLocalizedText("NewSandbox"), TextDatabase.GetLocalizedText("SandboxStartMessage1"), TextDatabase.GetLocalizedText("Proceed"), delegate
		{
			StartWindow.Show(delegate
			{
				MessageWindow.Show(TextDatabase.GetLocalizedText("SandboxWindowTitle"), TextDatabase.GetLocalizedText("SandboxStartMessage2"), TextDatabase.GetLocalizedText("Proceed"), delegate
				{
					GameSettings.Current.Tutorial.SandboxShown = true;
					GameSettings.Current.Save();
				});
			});
		});
	}
}

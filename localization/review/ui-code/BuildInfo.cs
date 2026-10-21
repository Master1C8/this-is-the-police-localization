using System.IO;
using UnityEngine;

public class BuildInfo : ScriptableObject
{
	private const string AssetName = "Data/BuildInfo";

	private const string MenuName = "This is the Police/Build Settings...";

	[SerializeField]
	[PropertyChange("UpdateSettings")]
	private string versionNumber = "1.0.0";

	[SerializeField]
	[InspectorButton("Select", "SelectFolder", true, 50f)]
	private string buildFolder = string.Empty;

	[SerializeField]
	private string executableName = "Game";

	[SerializeField]
	private string macAppStoreExecutable;

	[SerializeField]
	[Header("Targets")]
	private bool Windows = true;

	[SerializeField]
	private bool MacOSX = true;

	[SerializeField]
	private bool Linux = true;

	[SerializeField]
	[PropertyChange("UpdateSettings")]
	[Space(20f)]
	private bool SteamIntegration;

	[PropertyChange("UpdateSettings")]
	[InspectorButton("Fix GoG Mac", "FixGoGMacBuild", true, 150f)]
	[SerializeField]
	private bool goGIntegration;

	[SerializeField]
	[PropertyChange("UpdateSettings")]
	[InspectorButton("Fix MacAppStore", "FixMacAppStoreBuild", true, 150f)]
	private bool macAppStore;

	[SerializeField]
	private bool censorSexualContent;

	[Space(20f)]
	[PropertyChange("UpdateSettings")]
	[SerializeField]
	private bool DebugOverlay;

	[SerializeField]
	private bool Development = true;

	[SerializeField]
	private bool showIntro;

	[SerializeField]
	private bool sandboxMode;

	[SerializeField]
	private bool sandboxModeDebug;

	[SerializeField]
	[InspectorButton("Build", "Build", false, 50f)]
	private bool showBetaOverlay;

	private static BuildInfo instance;

	public string VersionNumber => versionNumber;

	public string BuildFolder => buildFolder;

	public string ExecutableName => executableName;

	public string MacAppStoreExecutableName => macAppStoreExecutable;

	public bool SteamWorksEnabled => SteamIntegration;

	public bool GogIntergration => goGIntegration;

	public bool MacAppStore => macAppStore;

	public bool CensorSexualContent => censorSexualContent;

	public bool DebugOverlayEnabled => DebugOverlay;

	public bool ShowIntro => showIntro;

	public bool SandboxMode => sandboxMode;

	public bool SandboxModeDebugging => sandboxModeDebug;

	public bool ShowBetaOverlay => showBetaOverlay;

	public static BuildInfo Instance
	{
		get
		{
			if (instance == null)
			{
				instance = DataAssetManager.LoadOrCreateDataAsset<BuildInfo>("Data/BuildInfo");
			}
			return instance;
		}
	}

	private void SelectFolder()
	{
		buildFolder = ApplicationBuilder.GetBuildFolder(buildFolder);
	}

	private void Build()
	{
		UpdateSettings();
		executableName = Path.GetFileNameWithoutExtension(executableName);
		ApplicationBuilder.Build(buildFolder, executableName, Windows, MacOSX, Linux, Development);
	}

	private void UpdateSettings()
	{
	}

	private void FixGoGMacBuild()
	{
		GoGMacFix.FixBuild(buildFolder + "/mac", executableName);
	}

	public static void FixMacAppStoreBuild()
	{
		MacAppStoreFix.FixBuild(Instance.buildFolder + "/mac", Instance.executableName);
	}
}

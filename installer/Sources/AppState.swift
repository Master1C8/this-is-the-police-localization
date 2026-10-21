import AppKit
import Foundation

enum InstallerPhase: Equatable {
    case preparing
    case installing
    case ready
    case failed
}

@MainActor
final class AppState: ObservableObject {
    @Published private(set) var phase: InstallerPhase = .preparing
    @Published private(set) var message: String
    @Published private(set) var copy: InstallerCopy

    private var installation: URL?
    private var installedApp: URL?
    private var hasStarted = false
    private var package: PayloadManifest?
    private var packageLoadError: Error?
    private let core = InstallerCore()

    init() {
        let fallback = InstallerCopy.fallback
        copy = fallback
        message = fallback.preparingMessage
        do {
            let urls = try Self.resourceURLs()
            let loaded = try PayloadManifest.load(urls.payload)
            package = loaded
        } catch {
            packageLoadError = error
        }
    }

    var phaseTitle: String {
        switch phase {
        case .preparing: copy.preparingTitle
        case .installing: copy.installingTitle
        case .ready: copy.readyTitle
        case .failed: copy.failedTitle
        }
    }

    func start() async {
        guard !hasStarted else { return }
        hasStarted = true
        phase = .preparing
        message = copy.findingGameMessage

        guard let package else {
            return fail(packageLoadError?.localizedDescription ?? copy.installationErrorMessage)
        }
        if installation == nil {
            installation = core.detectInstallation(package: package)
        }
        guard let installation else { return fail(copy.gameNotFoundMessage) }
        guard let resources = try? Self.resourceURLs() else {
            return fail(copy.installationErrorMessage)
        }

        phase = .installing
        do {
            message = copy.installingTranslationMessage
            let destination = core.destination
            installedApp = try await withCheckedThrowingContinuation { continuation in
                DispatchQueue.global(qos: .userInitiated).async {
                    do {
                        let app = try InstallerCore(destination: destination).install(source: installation, payload: resources.payload, package: package)
                        continuation.resume(returning: app)
                    } catch { continuation.resume(throwing: error) }
                }
            }
            phase = .ready
            message = copy.installedMessage
        } catch {
            let details = error.localizedDescription.trimmingCharacters(in: .whitespacesAndNewlines)
            fail(details.isEmpty ? copy.installationErrorMessage : details)
        }
    }

    func retry() async {
        hasStarted = false
        await start()
    }

    func chooseGameFolder() async {
        let panel = NSOpenPanel()
        panel.title = copy.chooseGameTitle
        panel.message = copy.chooseGameMessage
        panel.prompt = copy.chooseGamePrompt
        panel.canChooseDirectories = true
        panel.canChooseFiles = true
        panel.allowsMultipleSelection = false
        guard panel.runModal() == .OK, let url = panel.url else { return }
        guard let found = package.flatMap({ core.resolveInstallation(url, package: $0) }) else {
            return fail(copy.gameNotFoundMessage)
        }
        installation = found
        await retry()
    }

    func launchGame() {
        guard phase == .ready, let installation = installedApp else { return }
        let running = NSWorkspace.shared.runningApplications.filter { $0.bundleIdentifier == "unity.Weappy.This Is The Police" }
        guard running.isEmpty else { return fail("Close the running game before launching the localized copy.") }
        let configuration = NSWorkspace.OpenConfiguration()
        configuration.createsNewApplicationInstance = true
        message = copy.launchingMessage
        NSWorkspace.shared.openApplication(at: installation, configuration: configuration) { [weak self] app, error in
            Task { @MainActor in
                if let error { return self?.fail(error.localizedDescription) ?? () }
                guard app?.bundleURL?.standardizedFileURL == installation.standardizedFileURL else {
                    return self?.fail("The localized copy could not be launched.") ?? ()
                }
                DispatchQueue.main.asyncAfter(deadline: .now() + 1) { NSApplication.shared.terminate(nil) }
            }
        }
    }

    private static func resourceURLs() throws -> (payload: URL, config: URL) {
        guard let resources = Bundle.main.resourceURL else { throw InstallError.invalidPayload }
        let payload = resources.appendingPathComponent("ModPayload", isDirectory: true)
        return (payload, payload.appendingPathComponent("manifest.json"))
    }

    private func fail(_ text: String) {
        phase = .failed
        message = text
    }
}

private extension InstallerCopy {
    static let fallback = InstallerCopy(
        windowTitle: "VN Revival Languages for This Is the Police",
        preparingTitle: "VN Revival Languages for This Is the Police",
        installingTitle: "Installing translations",
        readyTitle: "Ready",
        failedTitle: "Installation failed",
        preparingMessage: "Preparing installation…",
        findingGameMessage: "Finding This Is the Police…",
        gameNotFoundMessage: "This Is the Police was not found. Choose the game folder.",
        chooseGameTitle: "Choose This Is the Police",
        chooseGameMessage: "Choose the original This Is the Police.app.",
        chooseGamePrompt: "Choose",
        installingTranslationMessage: "Installing all VN Revival language packs…",
        installedMessage: "All translations installed",
        launchingMessage: "Launching This Is the Police…",
        steamFailedMessage: "Steam could not be opened. Launch This Is the Police from your Steam library.",
        installationErrorMessage: "Installation did not finish. The original game has been preserved.",
        downloadingSMAPI: "Downloading SMAPI {version}…",
        downloadingContentPatcher: "Downloading Content Patcher {version}…",
        launchButton: "Launch game",
        chooseGameButton: "Choose game…",
        retryButton: "Retry",
        waitHint: "This may take a few minutes"
    )
}

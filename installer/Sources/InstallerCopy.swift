import Foundation

struct InstallerCopy: Codable, Equatable, Sendable {
    let windowTitle: String
    let preparingTitle: String
    let installingTitle: String
    let readyTitle: String
    let failedTitle: String
    let preparingMessage: String
    let findingGameMessage: String
    let gameNotFoundMessage: String
    let chooseGameTitle: String
    let chooseGameMessage: String
    let chooseGamePrompt: String
    let installingTranslationMessage: String
    let installedMessage: String
    let launchingMessage: String
    let steamFailedMessage: String
    let installationErrorMessage: String
    let downloadingSMAPI: String
    let downloadingContentPatcher: String
    let launchButton: String
    let chooseGameButton: String
    let retryButton: String
    let waitHint: String

}

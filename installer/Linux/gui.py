"""Native GTK front end for the verified GOG Linux installer."""

import argparse
import json
import sys
from pathlib import Path

import gi

gi.require_version("Gtk", "3.0")
from gi.repository import Gio, GLib, Gtk, Pango

from install import HERE, META, DATA_NAME, check_not_running, read_catalog
from patch import member

TITLE = "This Is The Police Languages"
LANGUAGE_NAMES = {
    "ar": "Arabic", "bg": "Bulgarian", "cs": "Czech", "el": "Greek",
    "es-419": "Latin American Spanish", "fa": "Persian", "fil": "Filipino",
    "he": "Hebrew", "hi": "Hindi", "hu": "Hungarian", "id": "Indonesian",
    "it": "Italian", "ko": "Korean", "nl": "Dutch", "pl": "Polish",
    "ro": "Romanian", "ru": "Russian", "sr": "Serbian", "sw": "Swahili",
    "th": "Thai", "tr": "Turkish", "uk": "Ukrainian", "vi": "Vietnamese",
    "zh-TW": "Traditional Chinese",
}


class Installer(Gtk.Application):
    def __init__(self, game):
        super().__init__(application_id="fun.vnrevival.PoliceLanguages")
        self.game = game.resolve()
        self.package = HERE / "ModPayload"
        self.icon = self.game.parent / "support/icon.png"
        self.window = None
        self.busy = False
        self.running = False
        self.installed = None

    def do_activate(self):
        if self.window is not None:
            self.window.present()
            return

        self.window = Gtk.ApplicationWindow(application=self, title=TITLE)
        self.window.set_default_size(460, 300)
        self.window.set_border_width(24)
        self.window.connect("delete-event", lambda *_: self.busy)
        if self.icon.is_file():
            self.window.set_icon_from_file(str(self.icon))
        layout = Gtk.Box(orientation=Gtk.Orientation.VERTICAL, spacing=16)
        self.window.add(layout)

        header = Gtk.Box(spacing=12)
        layout.pack_start(header, False, False, 0)
        if self.icon.is_file():
            from gi.repository import GdkPixbuf

            image = GdkPixbuf.Pixbuf.new_from_file_at_scale(str(self.icon), 52, 52, True)
            header.pack_start(Gtk.Image.new_from_pixbuf(image), False, False, 0)
        heading = Gtk.Box(orientation=Gtk.Orientation.VERTICAL, spacing=3)
        header.pack_start(heading, True, True, 0)
        title = Gtk.Label(label="This Is The Police", xalign=0)
        title.get_style_context().add_class("title")
        attributes = Pango.AttrList()
        attributes.insert(Pango.attr_weight_new(Pango.Weight.BOLD))
        attributes.insert(Pango.attr_scale_new(1.35))
        title.set_attributes(attributes)
        heading.pack_start(title, False, False, 0)
        subtitle = Gtk.Label(label="VN Revival translation installer", xalign=0)
        subtitle.get_style_context().add_class("dim-label")
        heading.pack_start(subtitle, False, False, 0)

        field = Gtk.Box(orientation=Gtk.Orientation.VERTICAL, spacing=6)
        layout.pack_start(field, False, False, 0)
        label = Gtk.Label.new_with_mnemonic("_Translation language")
        label.set_xalign(0)
        field.pack_start(label, False, False, 0)
        self.languages = Gtk.ComboBoxText()
        label.set_mnemonic_widget(self.languages)
        field.pack_start(self.languages, False, False, 0)
        self.current = Gtk.Label(xalign=0)
        self.current.get_style_context().add_class("dim-label")
        field.pack_start(self.current, False, False, 0)

        self.status = Gtk.Label(xalign=0, wrap=True)
        self.status.set_selectable(True)
        layout.pack_start(self.status, True, True, 0)

        footer = Gtk.Box(spacing=8, halign=Gtk.Align.END)
        layout.pack_end(footer, False, False, 0)
        self.play = Gtk.Button(label="Launch Game")
        self.apply = Gtk.Button(label="Install Language")
        self.apply.get_style_context().add_class("suggested-action")
        footer.pack_start(self.play, False, False, 0)
        footer.pack_start(self.apply, False, False, 0)
        self.languages.connect("changed", self.update_controls)
        self.apply.connect("clicked", self.apply_language)
        self.play.connect("clicked", self.play_game)

        try:
            catalog = read_catalog(self.package)
            self.names = {row["siteLocale"]: LANGUAGE_NAMES[row["siteLocale"]]
                          for row in catalog["languages"]}
            self.refresh_current()
            for code, name in sorted(self.names.items(), key=lambda row: row[1].casefold()):
                self.languages.append(code, name)
            if self.installed:
                self.languages.set_active_id(self.installed)
            self.poll_game()
            GLib.timeout_add_seconds(1, self.poll_game)
        except (OSError, ValueError, KeyError) as error:
            self.status.set_text(f"Could not open the installer. {error}")
            for control in (self.languages, self.apply, self.play):
                control.set_sensitive(False)
        self.window.show_all()

    def refresh_current(self):
        state = member(self.game, f"{DATA_NAME}/{META}/state.json")
        self.installed = json.loads(state.read_text())["siteLocale"] if state.is_file() else None
        language = self.names.get(self.installed, self.installed) if self.installed else None
        self.current.set_text(f"Installed language: {language}" if language else "No translation installed")

    def poll_game(self):
        was_running = self.running
        try:
            check_not_running(self.game)
            self.running = False
        except ValueError:
            self.running = True
        if not self.busy:
            if self.running:
                self.status.set_text("Close the game before changing the language.")
            elif was_running:
                self.status.set_text("")
            self.update_controls()
        return GLib.SOURCE_CONTINUE

    def update_controls(self, *_):
        ready = not self.busy and not self.running
        locale = self.languages.get_active_id()
        self.languages.set_sensitive(not self.busy)
        self.apply.set_sensitive(ready and locale is not None and locale != self.installed)
        self.play.set_sensitive(ready)

    def command(self, *flags):
        return [sys.executable, "-B", str(HERE / "install.py"), "--game", str(self.game), *flags]

    def apply_language(self, *_):
        locale = self.languages.get_active_id()
        self.busy = True
        self.status.set_text(f"Installing {self.names[locale]}…")
        self.update_controls()
        try:
            process = Gio.Subprocess.new(
                self.command("--locale", locale),
                Gio.SubprocessFlags.STDOUT_PIPE | Gio.SubprocessFlags.STDERR_PIPE,
            )
            process.communicate_utf8_async(None, None, self.install_finished, locale)
        except GLib.Error as error:
            self.finish(f"Could not start the installation. {error.message}")

    def install_finished(self, process, result, locale):
        try:
            _, _, error = process.communicate_utf8_finish(result)
            if process.get_successful():
                self.refresh_current()
                self.finish(f"Installed {self.names[locale]}.")
            else:
                self.finish(f"Could not install the translation. {error.strip()}")
        except (GLib.Error, OSError, ValueError, KeyError) as error:
            self.finish(f"Could not finish the installation. {error}")

    def finish(self, message):
        self.busy = False
        self.poll_game()
        self.status.set_text(message)

    def play_game(self, *_):
        if self.languages.get_active_id() != self.installed and self.installed is not None:
            self.status.set_text("Install the selected language first.")
            return
        launcher = self.game.parent / "launch.sh"
        command = [str(launcher)] if launcher.is_file() else self.command("--launch")
        try:
            process = Gio.Subprocess.new(command, Gio.SubprocessFlags.NONE)
            self.running = True
            self.status.set_text("Launching the game…")
            self.update_controls()
            process.wait_async(None, self.game_exited)
        except GLib.Error as error:
            self.status.set_text(f"Could not launch the game. {error.message}")

    def game_exited(self, process, result):
        try:
            process.wait_finish(result)
            self.poll_game()
            if not process.get_successful():
                self.status.set_text("The game exited with an error.")
        except GLib.Error as error:
            self.status.set_text(f"Could not check whether the game launched. {error.message}")


def main():
    parser = argparse.ArgumentParser(description=TITLE)
    parser.add_argument("--game", type=Path, default=HERE.parent / "game")
    args = parser.parse_args()
    return Installer(args.game).run([])


if __name__ == "__main__":
    raise SystemExit(main())

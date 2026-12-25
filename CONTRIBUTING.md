| 🇺🇸 [en](CONTRIBUTING.md) | 🇧🇷 [pt-BR](CONTRIBUTING.pt-BR.md) | 🤖 [ai](CONTRIBUTING.ai.md) |
|---|---|---|

# Contributing

Contributions to The Counterspy are welcome.

This is a didactic game, so the code is meant to be read as much as played. Contributions
may include bug fixes, gameplay ideas, balance adjustments, translations, documentation
improvements and clearer code.

## Issues

Use issues to report bugs, propose ideas or discuss significant changes.

For a bug, provide when possible:

* Game version (shown on the main menu) and operating system
* Device used (keyboard or gamepad)
* Contract, and whether it was the campaign or a quick mission
* Steps to reproduce, what happened and what you expected

For an idea, explain the motivation and how it changes the way the game is played.

## Pull Requests

Keep pull requests focused and explain what was changed and why.

For significant changes (new modes, new contracts, architecture changes), open an issue first
to discuss the proposal.

Before opening a pull request:

* Run `dotnet build` and `dotnet test`. Warnings are errors, so the build must be clean.
* Play the change at least once: tests do not show whether something is fun.

## Code Guidelines

Contributions should:

* Keep `Core/` free of MonoGame: game rules stay testable without a window.
* Communicate through events (`EventBus`) instead of direct calls between systems.
* Document every public member with `/// <summary>`; the build fails without it.
* Write every `using` explicitly (implicit usings are off).
* Add or update tests in `tests/` for changes in `Core/`.
* Write code comments in English and explain why, not only what: people learn from them.
* Keep the stealth rules inside `Core/Suspicion.cs` and `Core/Mission.cs`, and cover them with
  tests in `MissionTests.cs`.
* Back balance changes with numbers from the balance simulation (see
  [How-to recipes](docs/03-how-to/README.md#tune-the-difficulty)).

## Translations

The game is available in English, Brazilian Portuguese, Spanish, Italian and German; the
documentation in English and Brazilian Portuguese.

* Game texts live in `scripts/generate-texts.cs`, all languages side by side. Add the line
  there and run `dotnet run scripts/generate-texts.cs`; do not edit the JSON files by hand.
* Texts must use Latin-1 characters only (the range included in the fonts) and stay short,
  because buttons and menu rows have fixed widths.
* Story texts (briefings, epilogues, guard lines and clues) are part of the game: a new one needs
  every language too.
* A documentation change should reach every language. If you cannot translate it, change
  the English version and say so in the pull request.
* Native speakers are especially welcome to review existing translations.

## Assets

Art is primitive shapes, and all sound and music are synthesized by code. Do not add
images, sounds, music or fonts you do not have the right to share. New fonts must use a
license that allows redistribution, such as the SIL Open Font License.

## Discussions

Different perspectives are welcome. Critique ideas and code rather than individuals, and
keep discussions constructive.

## License

By contributing, you agree that your contributions may be distributed under the project's
[MIT License](LICENSE).

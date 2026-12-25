Contribute only changes that improve The Counterspy's gameplay, correctness, clarity, accessibility or value as a didactic codebase.

Preserve the project's purpose: a small, fully documented MonoGame stealth and deduction game that people learn from by reading its code and docs.

When editing:

* Keep `Core/` free of MonoGame references; communicate between systems through `EventBus` events.
* Document every public member with `/// <summary>` (CS1591 is an error), write every `using` explicitly, and keep the build free of warnings.
* Run `dotnet build` and `dotnet test`; add or update tests in `tests/` for changes in `Core/`.
* Write code comments in English that explain why, not only what.
* Keep stealth rules in `Core/Suspicion.cs` and `Core/Mission.cs` and cover changes with the tests in `MissionTests.cs`; keep contracts, guards, outfits and traits as data in their catalogs. Every generated case must keep exactly one solution (`InvestigationTests`).
* Add every new UI text to the table in `scripts/generate-texts.cs` with all five languages (en, pt-BR, es, it, de), then run `dotnet run scripts/generate-texts.cs`; never edit `src/TheCounterspy/Content/Lang/*.json` by hand. Use Latin-1 characters only and short strings that fit fixed-width menu rows.
* Add story texts (briefings, epilogues, guard lines and clues) to every language; tests check enum-derived keys and matching placeholders.
* Keep documentation in sync across `.md`, `.pt-BR.md` and `.ai.md`; if a translation is not possible, update English and state it in the pull request. Documentation must not mention or compare with other games.
* Back balance changes with `BalanceSimulator` results rather than intuition, and update the results table in `docs/04-investigation-and-contracts`.
* Add no images, sounds, music or fonts without redistribution rights; art stays primitive and audio stays synthesized by code.
* Keep `<Version>` in the csproj and `GameInfo.Version` equal when preparing a release (`scripts/publish.ps1` checks this).

For significant changes (new modes, contracts or architecture changes), open an issue first and check consistency with the docs in `docs/`.

Contributions are distributed under the MIT License. The maintainer has final editorial authority.

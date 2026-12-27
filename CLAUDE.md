# Featherguard

Original turn-based mobile RPG in a dark Slavic folklore setting, fully 3D; the target design is `docs/GDD.md`. The current build is an earlier prototype being reworked towards it, described in `docs/GAME_DESIGN.md`: the Stronghold → world map → battle loop with the new heroes, while the bird and lizard art of the prototype stands in until their own is made. The gambling layer is gone, and the bird setting will be removed entirely as the game is reworked. Unity 6000.6.2f1, URP, uGUI built from code, Input System, landscape mobile.

Two people develop this repo, each with their own Claude. These rules are shared; follow them even when a request seems to imply otherwise, and say so if a request conflicts with them.

Never recreate an existing game's names, characters, art or music. Everything stays original.

## Architecture

Every layer is its own assembly, so the compiler rejects a reference that goes the wrong way. Namespaces are per module, not per folder, because `[SerializeReference]` data stores full type names. Never rename a namespace or a serialized class, or move it to another assembly, without `[MovedFrom]`.

| Layer | Assembly | Path | Role | May reference |
|---|---|---|---|---|
| Core | `Featherguard.Core` | Scripts/Core | `IRandomSource`, `WeightedRandom`, `SubclassSelector`, `GameClock` pause | – |
| Battle model | `Featherguard.Battle` | Scripts/Battle/Definitions, Scripts/Battle/Model | Pure C# battle: `BattleModel` resolves synchronously and returns `BattleEvent` lists. Definitions hold rules only. | Core |
| Feedback | `Featherguard.Feedback` | Scripts/Feedback | Combat feedback: audio, VFX, hitstop, camera shake | Core |
| Battle presentation | `Featherguard.Battle.Presentation` | Scripts/Battle/Presentation | `BattlePresenter` routes events to handlers (`UnitStage`, `BattleAnnouncer`, `ActionPlayback`) that play them through `UnitView`s, `PlayerCommands` handles input, `BattleController` glues model and presenter. `AbilityVisuals`, `UnitVisuals` and `StatusVisuals` hold how abilities, units and statuses look and sound; `BattleVisuals` finds them. | Battle, Feedback, Core |
| Meta | `Featherguard.Meta` | Scripts/Meta | Hero roster, world progress (`WorldProgress`), activity battles (`ActivityBattle`), `ISaveStore` | Battle, Core |
| UI | `Featherguard.UI` | Scripts/UI | Battle HUD, the Stronghold, Camp, world map, preparation and result screens, and the debug menu, all built in code. UI only displays and forwards input; it never contains game rules. | Battle.Presentation, Meta, Battle, Feedback, Core |
| Game | `Featherguard.Game` | Scripts/Game | `GameBootstrap` (battle scene), `StrongholdBootstrap` (Stronghold scene, the main screen), `WorldMapBootstrap` (world map) and `PreparationBootstrap` (battle preparation) composition roots, `ActivityFlow` (the result of an activity battle), `DebugTools` (the options of the debug menu), `GameScenes`, `GameConfig` | everything above |

`Featherguard.Editor` (Assets/Editor) and `Featherguard.Tests.EditMode` (Assets/Tests/EditMode) reference the layers they need.

Layer rules:
- References only go down the table: a layer never references one below it in the table or beside it unless listed. Never add a reference to work around this; move the type to the right layer instead.
- Model code never references Presentation, UI, `MonoBehaviour`, `Transform` or `WaitForSeconds`. Definitions (`UnitDefinition`, `AbilityDefinition`, `StatusDefinition`, ...) hold rules and numbers only; animation, colours, sounds, VFX and delivery live in presentation assets such as `AbilityVisuals`.
- New gameplay goes into the model plus a new `BattleEvent` if the presenter must show it; the presenter shows it through a handler registered on `BattleEventRouter`, not a new branch in existing code. Reward or economy logic goes into the Meta model (such as `WorldProgress`), not into UI steps.
- Extend behaviour through the existing strategies (`AbilityEffect`, `ItemTrait`, `AbilityDelivery`, `ImpactEffect`, `IEnemyBrain`) instead of adding switch statements.

SOLID rules:
- **One job per class.** A class that decides something (rules, judging, scoring) does not also read input, draw, or play sound; split it so the decision is plain C# with EditMode tests. When a class keeps growing a second concern (a state machine, a cache), move it into its own class.
- **Open for extension.** New kinds of behaviour are new strategy classes, not new branches in existing code.
- **Substitutable strategies.** Every implementation of a strategy works wherever the base type is used, with no type checks on the caller's side.
- **Small interfaces.** Split an interface by its users: a caller depends only on the methods it needs (for example timing cues apart from banners and popups).
- **Dependencies come in.** Classes get their collaborators through the constructor or `BattleServices`, created in a composition root (`GameBootstrap` and the `ActivityFlow` it drives, `StrongholdBootstrap`, `WorldMapBootstrap` or `PreparationBootstrap`). Only the composition root, views (MonoBehaviours and code-built UI such as `PauseMenu`) and input adapters behind an interface (such as `PointerUnitPicker` behind `IUnitPicker`, or `PointerGestures` behind `IScreenGestures`) reach static state (`Camera.main`, `Pointer.current`, `Keyboard.current`, `GameClock`, `UnityRandomSource.Shared`); everything else receives it. `SavedGame` keeps the one `MetaProgression` across scene loads; only composition roots call it, and they pass the progression, roster or world on.

## Data and balance

All tuning lives in ScriptableObjects under `Assets/Data`:
- Units, UnitVisuals, Abilities, AbilityVisuals, Statuses, StatusVisuals, Encounters, Materials, Potions, Equipment, Recipes, World/Lands, World/Activities.
- Single assets, each named after its class: `BattleRules`, `BattlePresentationConfig`, `MetaConfig`, `MaterialConfig`, `PotionConfig`, `EquipmentConfig`, `GameConfig`, `World/WorldDefinition`.

Change balance by editing those assets, not code.

Default content is seeded from `Assets/Editor/Setup/*Catalog.cs`:
- **Featherguard > Rebuild Battle Scene** creates missing assets and refreshes art links without overwriting edited values. It also regenerates all four scenes, `Assets/Scenes/Stronghold.unity`, `WorldMap.unity`, `Preparation.unity` and `Battle.unity`, with their post-FX in `Assets/Settings`.
- **Featherguard > Rebuild Stronghold Scene** regenerates only the Stronghold scene (main screen), its post-FX and its placeholder materials in `Assets/Art/Materials/Stronghold`.
- **Featherguard > Rebuild World Map Scene** seeds missing lands and activities, then regenerates only the world map scene, its post-FX and its materials in `Assets/Art/Environment/WorldMap/Materials` from `WorldMap.layout.json`.
- **Featherguard > Rebuild Preparation Scene** regenerates only the battle preparation scene, its post-FX and its materials in `Assets/Art/Environment/Preparation/Materials` from `Preparation.layout.json`.
- **Featherguard > Reset Data To Defaults** overwrites all data with catalog values. Only run it on purpose.
- When you add content, add it to the catalog too, so a fresh checkout can rebuild it.

`docs/GAME_DESIGN.md` describes the current build. Update it in the same PR whenever you change content or rules.

There is no separate decision log. Apply an agreed decision directly in the one doc it belongs to (`docs/GDD.md` for the game, `docs/ROADMAP.md` for scope and plan, `CLAUDE.md` for rules); the PR approval records who agreed. Other docs link to that doc instead of repeating it.

`docs/GDD.md` is the agreed target design. Do not change the current build towards it unless the issue you work on asks for it; each rework gets its own issue. Change it only through a PR both developers agree on.

## Art and audio

- **Only what the game uses goes into the repo.** Models are made in Blender outside the repo: `.blend` files and Blender scripts are never committed (`.gitignore` blocks `.blend`), and each developer keeps their own. The repo gets the exported `.fbx` (with `<Name>.clips.json` for characters) and the textures in `Assets/Art`, plus the concept images in `Art/Concepts`.
- **Characters** are finished in Blender, following `docs/ART_PIPELINE.md` (names, scale, budgets, clips, `OnHitFrame` markers) and the look in `docs/STYLE_GUIDE.md`. Each has a sheet in `docs/design/characters/`. The export writes `<Name>.fbx`, `<Name>.clips.json` and `Textures/<Name>_Albedo.png` to `Assets/Art/Characters`. The sculpt and the animations do not have to be made by hand: they may start from a ready-made base whose licence allows use in the game, and then go through the same steps and checks.
- **Environment models** (the Stronghold, lands, the world map) are exported the same way to `Assets/Art/Environment/<Place>`.
- **Icons and sound effects:** generated by `IconFactory` and `SfxSynth` during Rebuild. `GeneratedFiles.Write` skips unchanged files and refuses to overwrite a read-only (unlocked) file. Material and equipment icons, their rarity frames and the frameless potion icons come from the Illustrator scripts `Art/Illustrator/material_icons.jsx`, `equipment_icons.jsx` and `potion_icons.jsx` (see `docs/ART_PIPELINE.md`).
- **Adding, changing or regenerating art or audio is a separate PR**, with no gameplay rule changes. Shaders and VFX may ship with the presentation code they need. Lock the existing binaries you will change first (`git lfs lock <path>`), then unlock after merge.

## Tests

- **EditMode tests** live in `Assets/Tests/EditMode/{Battle,Meta,Support}`. They cover the battle model (full headless simulations), world progress and the rest of the meta model.
- **Running them** (use whichever is available):
  - In the editor: Window → General → Test Runner → EditMode → Run All.
  - With the optional Unity CLI connected to an open editor: `unity command test run --mode EditMode --filter Featherguard`.
  - Without an open editor (the project must be closed in Unity): `"<Unity.exe>" -batchmode -projectPath . -runTests -testPlatform EditMode -testResults Temp/results.xml`.
- **On every pull request** into `main`, GitHub Actions runs the EditMode tests (`.github/workflows/tests.yml`) and shows the result on the PR.
- **Before every push:** run the tests. Add or update tests for any rule or economy change. Prefer testing the model directly with `FakeRandom`.
- If you cannot run the tests or the game yourself, ask the person you work with to run them and report back. Never claim tests passed or something works without seeing it.

## Code style

`.editorconfig` enforces formatting; follow the existing code when in doubt.

- C# 9 as supported by Unity 6. Block-scoped `namespace Featherguard.<Module>` (not file-scoped), 4-space indent, braces on their own lines.
- `using` directives at the top, `System` first, then `Featherguard`, then `UnityEngine`/`UnityEditor`.
- One main type per file, file named after it. Small closely related types may share a file (event classes, strategy variants such as `DamageEffect`/`HealEffect`, small data structs).
- Naming: types, methods, properties, events, constants and `static readonly` fields in `PascalCase`; other fields, locals and parameters in `camelCase`; interfaces start with `I`. No `_` prefix and no Hungarian notation.
- Omit the default `private` modifier on fields and methods. Mark fields `readonly` when possible.
- Plain C# classes are `sealed` unless designed for inheritance. Strategies (`AbilityEffect`, `ImpactEffect`, ...) are `[Serializable]` abstract base classes with `sealed` implementations.
- ScriptableObject data uses public `camelCase` fields with `[Tooltip]`, `[Range]`, `[Min]` and `[Header]` where they help the inspector.
- MonoBehaviours use `[SerializeField]` private fields, never public fields, for scene references.
- Use `var` when the type is obvious, expression-bodied members for one-liners, target-typed `new()`.
- No `#region`, no XML doc comments, no commented-out code, no `Debug.Log` left in gameplay code.
- Logic is synchronous and testable; coroutines and `WaitForSeconds` live only in presentation and UI.
- Randomness that affects play (damage, AI, rewards, timing windows) always goes through `IRandomSource` so tests can control it. Purely cosmetic randomness in views and effects (particle spread, sound pitch, popup jitter) may use `UnityEngine.Random`.

## Working as Claude in this repo

- Each developer has their own Claude session; `CLAUDE.md`, `.claude/settings.json` and the skills in `.claude/skills/` are the only shared instructions. Personal memory and personal skills are not shared, so anything both sessions must follow belongs here or in a shared skill.
- `CLAUDE.md` holds the rules; the shared skills hold the step-by-step procedures. Use them:
  - `featherguard-task`: from the issue to the PR (worktrees while Unity is open, Rebuild and its noise, tests through the Unity CLI or batch mode, stacked PRs);
  - `featherguard-spec`: specs and character sheets (draft with proposals, the developer decides, one spec per PR);
  - `featherguard-character`: concept prompts, Blender reference images, modelling through the Blender connection, export;
  - `systematic-debugging`, `verification-before-completion` and `receiving-code-review`: general habits (MIT, from obra/superpowers).
  Change a procedure by changing its skill in a PR, like a rule.
- Start every change from an issue. If there is none, propose one and create it with `gh issue create` using the matching template once your developer agrees.
- Branch from an up-to-date `main`, keep the PR small, run the tests, push, and open the PR with `gh pr create` following `.github/pull_request_template.md`.
- Never do these without your developer explicitly asking in this conversation:
  - approve or merge a pull request, or close someone else's issue or PR;
  - push to `main`, force-push, rewrite history or delete branches you did not create;
  - change GitHub repository settings, rulesets, collaborators or labels;
  - run **Reset Data To Defaults**, regenerate art or audio, or change `ProjectSettings`, `Packages/manifest.json` or the Unity version.
- **Debug menu:** in development builds and the editor, the faint "dbg" button in the top-left corner of every screen opens it. Add a new debug option as one `DebugAction` in `DebugTools.Install`; options that wipe or change progress ask for a second tap (`confirm: true`).
- Before ending a task, check `git status`: commit only files that belong to the task and discard Rebuild noise.
- Write in English in the repo; reply to your developer in whatever language they use.

## Conventions

- Everything is in English: code, identifiers, file names, in-game text, data assets, docs, commits, branches and PRs.
- Avoid unnecessary comments; names should explain the code.
- Small, focused classes; constructor injection; configuration in ScriptableObjects; no singletons beyond `FeedbackHub.Instance`, `SavedGame` and the debug menu in `DebugTools`.
- Every piece of work starts from a GitHub issue. One issue → one branch → one small PR. Never push directly to `main`.
- Names say what the work does, not which issue it is: no issue numbers in branch names, commit messages or PR titles. The issue number appears only in the PR description, so GitHub links and closes the issue.
- Branch names: `<type>/<short-task>`, where type is `feature`, `fix`, `balance`, `art` or `chore`, for example `feature/block-sounds` or `fix/double-rage-gain`.
- Commit messages: one short imperative line (max ~60 characters) naming the exact task, for example `Add perfect block sound to the battle`. No body unless something is surprising.
- PR title: the task, for example `Add block sounds`; the description starts with `Closes #<issue>`. PRs are squash-merged after one approval from the other developer.
- Issue labels: `gameplay`, `art`, `audio`, `UI`, `bug`, `balance`. Docs and tooling work (`chore/` branches) needs no label.
- Never add AI attribution: no `Co-Authored-By` trailers, no "Generated with Claude Code" lines, no mention of AI tools in commits, branches or PRs. `.claude/settings.json` disables it; keep it that way.

## Unity pitfalls

- Everyone uses Unity **6000.6.2f1** exactly. Never upgrade the editor or packages in a feature PR.
- Never hand-edit `.unity`, `.prefab` or `.asset` YAML while an editor has the project open; Unity overwrites it. Prefer editing through scripts or the inspector.
- Only one person changes a scene (`Battle.unity`, `Stronghold.unity`, `WorldMap.unity` or `Preparation.unity`) at a time. Rebuild regenerates it, so discard scene, post-FX and ProjectSettings noise from a Rebuild (`git restore`) unless the PR is about them.
- Always commit `.meta` files together with their assets; moving a script or asset must move its `.meta` (use `git mv`) to keep GUIDs.
- Binaries (`fbx`, `blend`, `png`, `wav`, `ogg`) are in Git LFS and lockable: lock before editing and unlock after merging.
- Set up Unity Smart Merge once per clone (see `docs/CONTRIBUTING.md`).

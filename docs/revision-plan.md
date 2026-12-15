# Architecture revision (#36)

Baseline: 920fcce. Preserve existing behavior, signed backups, approved catalog and release identity.

## Stage 1 — Quality gates

- [x] Verify baseline Android and targeted regression CI.
- [x] Separate Core regression and Android compilation jobs; enable full regression as a required job outcome.
- [ ] Investigate and correct obsolete catalog assertions without weakening current invariants.
- [ ] Migrate regression runner to a standard test framework and publish test results and coverage.

## Stage 2 — State and domain

- [ ] Encapsulate mutable state and immutable built-in catalog access.
- [ ] Unify mutation, persistence and rollback; serialize whole transactions.
- [ ] Introduce TimeProvider and test day/month boundaries.
- [ ] Define application/domain/infrastructure boundaries, DI and typed statuses with serialization compatibility.

## Stage 3 — Presentation and rigging

- [ ] Introduce MVVM incrementally; extract player state machine, editor and catalog presentation logic.
- [ ] Review navigation, lifecycle, audio, cancellation and C#/JavaScript contracts.

## Stage 4 — Code quality and documentation

- [ ] Align namespaces, analyzers, nullable annotations, localization, XML documentation and regions.
- [ ] Review schemas, dependencies, README, release workflows and DocFX generation.

## Stage 5 — Validation

- [ ] Test persistence failure, backup compatibility, migrations and concurrent operations.
- [ ] Profile startup, catalog search, generation and saving.
- [ ] Run device regressions and second senior review before release candidate.

## Checkpoint — playback and catalog regression

- Baseline CI at `0df2aca`: Android compilation and offline 3D tests passed; managed regression failed on the historical 2.5 MB catalog size limit (21 passed, 1 failed).
- Catalog: retain the imageBase64 prohibition, add a data:image/ check and maintain a separate 4.5 MB byte budget against the approved ~3.77 MB asset. No exercise content changed.
- Playback: add isolated xUnit coverage for startup, uninterrupted recovery timing, directional intervals, transitions, terminal states and invalid indices. Initialize the recovery timer in Core and reject empty starts/invalid transition indices.
- Pending: verify all CI jobs; continue extracting tick accounting, lifecycle and persistence coordination. Do not mark the overall stage complete yet.

## Checkpoint — playback tick accounting

- Extract active-time accounting and countdown calculation to Core; keep audio, lifecycle, persistence and visual refresh in MAUI.
- Preserve callback-based standard timing and monotonic recovery countdown, including guided duration. Ignore invalid index/status/phase without mutating state.
- Add 16 isolated tick test cases. CI verification pending; no claim of stage completion.

## Checkpoint — playback lifecycle and checkpoint serialization

- Extract transient foreground/background, explicit-resume, recovery interruption and exit flags into Core's WorkoutPlaybackLifecycle; retain existing exercise-day policy and MAUI audio/navigation ownership.
- Serialize standalone player checkpoint saves through AppState's mutation gate, keeping internal transaction saves on the existing file gate to avoid recursive lock acquisition.
- Observe lifecycle checkpoint failures through tracing instead of unobserved fire-and-forget faults. Foreground saves still surface errors through the existing UI paths.
- Add six lifecycle regression cases; CI/device verification pending. Full transactional rollback of player transitions remains open.

## Checkpoint — playback transaction rollback

- Use one shared reward rollback transaction for item completion, workout completion and Pass redemption; preserve live item references and restore the cursor and directional target on failure.
- Advance expired preparation/transition/directional countdowns within a serialized persistence operation; restore the previous phase, cursor and timer if the save fails. MAUI blocks other user actions while the transition is being persisted.
- Add six failure/retry/rejection regression cases. CI verification pending; full UI event serialization and lifecycle persistence validation remain open.

## Checkpoint — pause/resume command safety

- Serialize pause/resume UI commands with the existing busy flag; pause before persistence and resume only after successful checkpoint and lifecycle revalidation.
- Introduce a transient interruption version so a pending resume cannot override a newer background, disappear or exit event, even after foreground return.
- Handle failed final recovery persistence by restarting the uninterrupted block and observing checkpoint failure; validate live status and item index before resolution.
- Add six isolated interruption/version tests. Device verification and CI remain pending; broader MVVM and lifecycle concurrency audit remain open.

## Checkpoint — playback presentation projection

- Introduce a read-only, platform-independent WorkoutPlaybackPresentation for display cursor, countdown mode, resolution controls, progress and recovery ring fraction. The MAUI page still owns localization, layout and guide rendering.
- Reject invalid cursors, unknown phases and impossible final transitions without indexing outside the workout. Hide resolution controls for already resolved items.
- Add 13 projection test cases (including no mutation, recovery, progress and invalid cursors). This is an incremental MVVM step, not a complete binding migration. CI/device validation pending.

## Checkpoint — localized player presentation

- Extract localized headline, metadata, directional countdown labels, equipment cues, phase/progress text and exercise instruction formatting into WorkoutPlaybackText. Reuse the displayed exercise definition and preserve the existing localization and snapshot fallback behavior.
- Add six regression cases for Hungarian/English transitions, directional labels, instruction deduplication and missing historical definitions. Isolate tests that change process-wide localization from parallel tests.
- MAUI continues to own layout, timer rendering and WebView integration. CI/device validation and guide selection extraction remain open.

## Checkpoint — repetition guide and WebView ownership

- Extract transient repetition direction selection, validation and animation timing into RepetitionGuideSelection. Keep picker rendering in MAUI and never credit repetitions through animation.
- Guard asynchronous WebView initialization and rig/timing delivery with navigation version and instance identity; obsolete completions cannot mark a replacement view ready or fail it.
- Add six direction-selection regression cases. CI/device validation and real WebView navigation tests remain pending.

## Checkpoint — workout guide wire contract

- Extract JavaScript command construction, language normalization, UTF-8/Base64 payload encoding and success response parsing into WorkoutGuideBridge. Keep the existing offline JavaScript API and WebView ownership intact.
- Allow rig loading to finish if a new timing refresh arrives during clear, preventing repeated refreshes from starving the initial load; retain stale WebView checks and suppress superseded timing delivery.
- Add 13 wire-contract regression cases. CI and device integration verification are still pending.

## Checkpoint — P1 review fixes

- Zero-second countdown retries no longer add active seconds; repetition timing remains unchanged.
- Serialize recovery reset and persistence behind completion/rollback, preserving successfully committed completion and rejecting queued completion after interruption. Interrupted reset remains in memory on write failure and is retried on foreground entry.
- Keep cutoff checking alive while progress is paused after persistence errors; retry failed expiry after its error dialog. Add six Core regression cases. Actual device lifecycle integration and CI remain pending.

## Checkpoint — instruction refresh optimization

- Confirmed combined CI for `a8541bc`: Android compilation successful, offline 3D 124/124, managed tests 112/112 (run 49582879459).
- Introduce a one-entry, per-player instruction cache, invalidated by item/definition identity, definition revision, language, preview/active mode and stored fallback instruction. Avoid repeated regex, string construction and redundant UI writes on timer callbacks.
- Five cache regression cases. No timing benchmark or device profiling performed; the new commit and P1 fixes require CI validation. Broader MVVM, actual lifecycle/WebView device testing remain open.

## Checkpoint — catalog query projection

- Extract source, category, area/detail, text, favorite and equipment filters into a platform-independent catalog query index. Sort and build searchable metadata once per library revision/language/culture; keep live favorite and equipment checks and the existing virtualized prefix reconciliation.
- Clear search text with the other filters; guard picker bounds. Add 13 query regression cases covering existing matching semantics and combinations.
- No changes to the approved built-in catalog or its permissions. Device performance measurement, editor/domain protection audit and current CI validation remain open.

## Checkpoint — custom editing protection and catalog snapshot identity

- Validate protected canonical IDs and superseded IDs before target normalization; prepare custom drafts on detached copies. MAUI mutation entry points reject archived bundled IDs as well as approved IDs (including IDs with user- prefix).
- Detail editing eligibility uses the same protected-ID policy and excludes archived user entries. Catalog query snapshots now invalidate on replacement of LocalData even if its revision number is unchanged (rollback or restore).
- Add six protection regressions. Canonical and effective read models still expose mutable Exercise references internally; full type-level immutability is not claimed. CI and device checks pending. No bundled content changes.

## Checkpoint — custom exercise editor validation

- Extract raw target parsing, total time limits, region selection checks and activation error section selection to ExerciseEditorValidation. Preserve incomplete drafts and hidden-mode inputs; failed parsing returns no partial targets.
- Hold the save guard before validation dialogs through persistence/navigation; reject competing save and leave requests. Gate 3D editor navigation during save and reject non-editable existing definitions before cloning.
- Add 14 regression cases. Combined CI for d905524 passed; latest commits require CI. Full editor binding migration, persistence failure/device tests and type-level catalog immutability remain open.

## Checkpoint — editor session and library transaction rollback

- Combined CI for 3c79d70: Android compile passed, managed 163/163 and offline 3D 124/124 (run 49589510092). Editor session changes are now committed, including the IReadOnlyList FindIndex compilation fix.
- Introduce LibraryChangeTransaction to restore original entry definitions, statuses, timestamps, exclusion/favorite/override lists, revision and today's workout references after mutation or persistence failure, without replacing LocalData or unrelated live workout objects.
- Validate imported custom IDs against canonical and archived bundled definitions before applying changes. Preserve existing append/merge/replace semantics.
- Add four rollback/retry regression cases. Transaction scope assumes commands replace definitions rather than mutate existing definitions in place; full backup restoration, import validation and device-level concurrency remain open. New CI pending.

## Checkpoint — import, backup and persistence safety

- Shared custom entry validation protects canonical and superseded IDs, inactive entries and backup restores. MAUI also checks bundled archive IDs. Append/merge/replace semantics preserved.
- Detach completion, award, challenge and workout history during backup merge. Restore validates and writes the candidate before publication; preserve valid freeze inventory on pristine reinstall recovery. Serialize exports with the mutation gate.
- Stage recovery copies before replacement and clean temporary files on failure. Verified combined CI bbc69dc: 189/189 managed, 124/124 offline 3D, Android compilation successful (49613396808). Later atomic-write tests require combined CI.

## Checkpoint — standalone rig editor/viewer lifecycle

- Introduce RigDraftPolling and RigViewLifetime to invalidate stale draft captures and viewer requests. Serialize viewer loads and prevent competing editor initialization/navigation commands.
- Centralize editor bridge encoding, response decoding, health validation and command construction, preserving authored phases on editor load and display-specific phases on viewer load.
- Stop animation loops, disconnect resize observer and remove document listeners on final release. Request native WebView cleanup on final page removal, not temporary disappearance. Ensure renderer cleanup is attempted even when gesture cleanup fails.
- Add 24 managed regression cases for draft polling, viewer generations and editor bridge. Latest combined CI not yet verified. Actual Android/iOS handler lifetime, WebGL teardown and memory measurements remain open; no measured performance gain claimed.
- Pending: verify latest CI before further large batches; device navigation/restore scenarios, broader MVVM, catalog immutability, dependency boundaries, analyzers and documentation remain open.

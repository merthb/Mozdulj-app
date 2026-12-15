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

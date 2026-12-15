# Architecture and development standards

## Project boundaries

- **Mozdulj.Core**: platform-independent domain models, planning, progression, catalog, localization and serialization rules.
- **Mozdulj.Maui**: application orchestration, persistence adapters, native UI and platform integration.
- **Mozdulj.Tests**: regression tests organized by feature.

Keep dependencies directed toward Core. Introduce interfaces at genuine boundaries, not for every class.

## Refactoring priorities

1. Organize Core by feature; split multi-type model files without changing serialized property names, order, defaults or attributes.
2. Separate AppState persistence, catalog management, workout lifecycle and progression responsibilities behind a stable facade.
3. Separate page rendering from state and commands; extract reusable controls and navigation.
4. Organize rigging and regression tests by responsibility.
5. Generate English API reference from XML documentation with DocFX; keep generated output outside version control.

## Coding standards

Use English identifiers and XML documentation. Document public types and members, non-obvious invariants, parameters, return values and exceptions where applicable. Prefer inheritdoc for inherited contracts. Avoid comments that merely repeat identifiers.

Use regions for coherent groups in larger types (Fields, Constructors, Properties, Public methods, Private methods); do not use regions to conceal oversized classes. Prefer one principal type per file and feature-aligned namespaces. Preserve resource lookup names and platform entry points when moving files.

## Compatibility and validation

Preserve the 269 approved exercises, historical IDs, archive mappings, backup signatures, serialization contracts and existing workout rules. Keep application ID, signing and release version unchanged during refactoring. Run the existing Android branch CI and regression suite after each coherent change. Device testing remains necessary for UI and 3D behavior.

## Documentation lifecycle

Keep current architecture, build instructions and compatibility contracts. Remove obsolete editorial reports only after checking references and retaining relevant limitations. Treat schemas as compatibility contracts until their consumers and supported formats are verified.

## Current layout

Core models are grouped under Models by feature. MAUI pages are grouped by feature, with shared controls and navigation flows in separate directories. Regression tests follow the same feature boundaries. Namespaces remain stable during physical moves; namespace migration is a separate change.

## Localization invariants

The explicit hu/en preference belongs to LocalData, independent of OS language and workout preference snapshots. Null is omitted for legacy signed backups; migration follows signature verification. Existing choices persist. Use AppLocalization.Text/Format and paired AppStrings resources. Translate display values, never persisted IDs or business-rule date formats.

## 3D illustration limitations

Sampled geometry checks do not prove continuous collision freedom, exact contact, balance or anatomical accuracy. Models are illustrative. Device review of support contacts and close-up foot views remains necessary; clinical accuracy is not established.

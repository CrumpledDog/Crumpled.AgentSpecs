# Copilot / Agent Instructions — Crumpled.AgentSpecs

See what AI agents receive for a page: an Agent Specs workspace view requests a content item's front-end URL with Accept: text/markdown via a Management API proxy. See [README.md](../README.md) for the feature overview and
[CONTRIBUTING.md](../CONTRIBUTING.md) for the full branching strategy.

## Merge Forward to v2 — Check This Every Time

There are two lines, each in its own git worktree:

| Branch | Umbraco | Worktree |
|---|---|---|
| `develop/v1` | 17 (.NET 10) | this clone - all development happens here |
| `develop/v2` | 19 (.NET 11) | `../Crumpled.AgentSpecs-v2` |

**A change is not finished until it is on both.** Whenever anything lands on `develop/v1` (your own push or a merged
pull request), merge it into `develop/v2` before considering the task complete. The default is that everything carries
forward - code, docs, workflows and tests; skip it only for something genuinely specific to Umbraco 17, and say so to
the user. If you cannot merge yet (for example the pull request is still open), tell the user v2 is outstanding.

In the v2 worktree:

1. `git pull`, then `git fetch origin` and `git merge origin/develop/v1` (never cherry-pick; the local `develop/v1`
   may be out of date).
2. Check `git diff origin/develop/v1 HEAD --stat`. Only the version files listed below should differ. A missing
   setting or package in them breaks the build, and `merge=ours` does not protect a file that only `develop/v1` has
   changed.
3. Build, test and `dotnet format --verify-no-changes`. If `Client/src/**` changed, rebuild the client, regenerating
   it first against the v2 DemoSite if the API changed.
4. Push, and wait for CI on both lines. The Setup job's *Semantic Release* log must show `2.x` on v2 and `1.x` on v1.

Push `develop/v1` first. Fast-forward a `release/vN` branch only when actually cutting that release. Validate any
edited workflow YAML with a parser before pushing - a malformed `.github/workflows/*.yml` is rejected outright and
silently skips CI on every branch it reaches.

Commit messages drive the version. **Never start a line of a commit body with the words `BREAKING CHANGE`** unless
the change is genuinely breaking: the parser treats any such line (colon or not) as a breaking note, which forces a
major release on that branch and can only be undone by rewording and force-pushing.

## Repo shape

```
src/
  Crumpled.AgentSpecs/            - the whole package: Management API, Composers, and (if generated
                                          with a backoffice UI) the embedded Client/ (Lit/TS)
  Crumpled.AgentSpecs.DemoSite/   - minimal Umbraco site (17 on v1, 19 on v2), CI-only fixture (no starter kit)
tests/
  Crumpled.AgentSpecs.Tests/
```

Single packable project, generated from Umbraco's own `umbraco-extension` dotnet template (not a
hand-rolled Core/Client split) - the Client folder lives inside the same `.csproj`, not a separate one.

## Two Umbraco majors, one repo

`develop/v1`/`release/v1` (Umbraco 17, package `1.x`) is where all development happens. `develop/v2`/`release/v2`
(Umbraco 19, package `2.x`) only ever receives merges *from* v1: never branch features directly against it. Don't
switch branches in the v1 clone; use the v2 worktree, so `node_modules`, `bin`/`obj` and the local SQLite databases
never mix between majors. Run `git config merge.ours.driver true` once per clone (its worktrees share it). See
CONTRIBUTING.md's "Umbraco version branch lines" section for the full workflow.

The version files are marked `merge=ours` in `.gitattributes` and differ on purpose: `Directory.Packages.props`,
`Directory.Build.props`, `global.json`, `.releaserc`, `openapi-route.txt` and `Client/package.json` + lockfile.
`<TargetFramework>` lives in `Directory.Build.props`, not in the project files. A dependency update or new package
has to be made in these files on each line by hand.

`.github/workflows/*.yml` are **shared**, not `merge=ours`: change them on `develop/v1` and merge forward, and keep
anything that touches an Umbraco-version-specific URL working on both majors (e.g. the health check polls both
`/umbraco/swagger/<name>/swagger.json` and `/umbraco/openapi/<name>.json`).

The one genuine code-level difference between majors (Swashbuckle vs native OpenAPI document registration)
lives in `Composers/OpenApiRegistration.Umbraco17.cs`/`.Umbraco19.cs`, conditionally compiled via
`$(UmbracoTargetMajor)` from the repo-root `Directory.Build.props`. Everything else in the Composers/
Controllers is version-agnostic and merges cleanly across the two branches.

## Formatting

`dotnet format --verify-no-changes` must pass in CI. Run `dotnet format` before committing.

## Settings schema

The package's `Crumpled:...` options are described in `src/Crumpled.AgentSpecs/appsettings-schema.Crumpled.AgentSpecs.json`
(shipped at the package root and registered through `buildTransitive/`, so consuming sites get appsettings
IntelliSense). Whenever you add, rename or remove an option, update that file (type, default, description) in the
same change. It's un-ignored in `.gitignore`; the other `appsettings-schema*.json` files are generated by Umbraco
in the DemoSite and stay ignored.

## API changes & codegen

If you change any Management API controller (routes, request/response models), regenerate the TypeScript
client: start `Crumpled.AgentSpecs.DemoSite` (`dotnet run`, `https://localhost:44336`), then
`cd src/Crumpled.AgentSpecs/Client && npm run generate-client`. Never hand-edit `src/api/*.gen.ts` -
it's gitignored and CI always regenerates it. Never use raw `fetch()` in Client code - always the generated
SDK functions from `src/api/index.js`.

## Versioning

No hardcoded versions in the `.csproj` — semantic-release computes the version from Conventional Commits
and injects it at pack time via `/p:PackageVersion=`. Don't hand-edit version numbers anywhere.

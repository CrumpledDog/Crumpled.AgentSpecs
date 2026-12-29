# Contributing

## Formatting

```bash
# Format all C# code (REQUIRED before committing)
dotnet format

# Verify formatting (used in CI)
dotnet format --verify-no-changes
```

All PRs must pass `dotnet format --verify-no-changes` in CI or they will be rejected.

### Anti-Patterns to Avoid

- Don't commit code that fails `dotnet format`
- Don't use real credentials or organization names in examples/docs
- Don't add features without updating documentation
- Don't use tabs for indentation
- Don't ignore logger warnings

## Branching Strategy

This project uses Git Flow with version-specific branches, one pair per supported Umbraco major version.

### Main Branches

- **`develop/v1`** - Main development branch for Umbraco 17, package `1.x` (protected, default branch)
- **`release/v1`** - Stable release branch for Umbraco 17 production releases (protected)
- **`beta/v1`** - Beta releases (protected, created only once actually needed)
- **`develop/v2`** / **`release/v2`** - The Umbraco 19 line (.NET 11), package `2.x`. Merge-only: see
  "Umbraco version branch lines" below

### Supporting Branches

- **`feature/v1/<feature-name>`** - New features
  - Branch from: `develop/v1`
  - Merge back into: `develop/v1`
  - Example: `feature/v1/add-thing`

- **`hotfix/v1/<fix-name>`** - Urgent production fixes
  - Branch from: `release/v1`
  - Merge back into: `release/v1` and `develop/v1`
  - Example: `hotfix/v1/fix-null-reference`

### Branching Workflow

```bash
# Create a feature branch
git checkout develop/v1
git pull origin develop/v1
git checkout -b feature/v1/my-new-feature

# Work on your feature, commit regularly
git add .
git commit -m "feat: add new feature"

# Push your branch
git push -u origin feature/v1/my-new-feature

# Create a pull request to develop/v1
# Once it is merged, merge develop/v1 forward into develop/v2 (see below)
```

### Umbraco version branch lines (v1, v2) and git worktrees

This repo supports two Umbraco CMS majors from parallel branch lines:

- `develop/v1` / `release/v1` — Umbraco 17 on .NET 10 (package `1.x`). **All feature and bugfix development happens
  here.**
- `develop/v2` / `release/v2` — Umbraco 19 on .NET 11 (package `2.x`).

`v2` is merge-only — never branch a feature or hotfix directly off it; changes only arrive there via
`git merge origin/develop/v1` (never `git cherry-pick`, so the same change doesn't get re-flagged as a conflict on
every later merge). Umbraco 18 is not supported.

#### Merge every change forward to v2

**A change on `develop/v1` is not done until it is on `develop/v2` too.** After a push or a merged pull request, from
the `develop/v1` clone:

```bash
cd ../Crumpled.AgentSpecs-v2
git pull && git fetch origin
git merge origin/develop/v1
git diff origin/develop/v1 HEAD --stat     # only the version files should differ
# build, test, format check; rebuild the client if Client/src/** or the API changed
git push
```

Then check CI on both. `release/v2` is promoted from `develop/v2` only when cutting that release (the same way
`release/v1` is from `develop/v1`). Workflow files are shared across the lines (not `merge=ours`), so edit them on
`develop/v1` and keep them working for both Umbraco majors.

A hotfix made on `release/v1` reaches v2 the same way: merge it back into `develop/v1` first, then merge forward.

Each CI run's Setup job logs `The next release version is ...`: `develop/v2` must stay `2.x` and `develop/v1` must
stay `1.x`. If v1 shows `2.0.0`, a commit message there was read as a breaking change (see "Commit Messages") and
needs rewording before any v1 release.

Only stable releases of the Umbraco LTS line are marked "Latest" on GitHub (`LTS_RELEASE_BRANCH` in `release.yml`).

#### Setting up the v2 worktree

Switching between the lines with a plain `git checkout` in one working copy leaves stale artifacts behind:
`node_modules` installed against the wrong `@umbraco-cms/backoffice` version, `bin`/`obj` build output from the other
major, and a local runtime database migrated by the wrong Umbraco major. A
[git worktree](https://git-scm.com/docs/git-worktree) avoids this entirely, so keep one per line.

One-time setup, from the `develop/v1` clone (v2 needs the .NET 11 SDK):

```bash
git config merge.ours.driver true            # once per clone, shared by its worktrees - required before the first merge
git fetch origin
git worktree add ../Crumpled.AgentSpecs-v2 develop/v2
cd ../Crumpled.AgentSpecs-v2/src/Crumpled.AgentSpecs/Client && npm ci
```

Generated output (`Client/src/api/**` and the built bundle under `src/Crumpled.AgentSpecs/wwwroot/`) is
gitignored, so **each worktree builds its own**: start the DemoSite (`dotnet run` in
`src/Crumpled.AgentSpecs.DemoSite`), then run `npm run generate-client && npm run build` in the Client folder.
The OpenAPI discovery route differs between Umbraco 17 and 19, so regenerate in each worktree rather than copying
generated files between them. The generated SDK names are the same on both lines (the Umbraco 17 composer reuses
Umbraco's own `OperationIdHandler` naming, scoped by `[MapToApi]`, which relies on the Umbraco 17.7.0 minimum).

Useful commands:
```bash
git worktree list           # see every worktree and which branch it has checked out
git worktree remove <path>  # remove one you no longer need (must be clean - commit or stash first)
git worktree prune          # forget worktrees whose folder you deleted by hand
```

Things to know:

- A branch can only be checked out in **one** worktree at a time, so `git checkout develop/v2` in the v1 clone will
  refuse. Don't try to work around it - `cd` to the other worktree instead.
- Each worktree has its own `bin`/`obj`, `node_modules` and local SQLite database (`umbraco/Data`), so they never
  interfere with each other. Open each folder in its own editor window.
- Both DemoSites use `https://localhost:44336`, so run one at a time (or start the second with `--urls`).

#### Files that differ between the lines

These are marked `merge=ours` in `/.gitattributes`, so a merge keeps the line's own version:

- `Directory.Packages.props` — package version pins
- `Directory.Build.props` — `<UmbracoTargetMajor>` and `<TargetFramework>`
- `global.json` — the .NET SDK
- `.releaserc` — the line's own semantic-release branches
- `openapi-route.txt` — `/umbraco/swagger/<name>/swagger.json` on 17, `/umbraco/openapi/<name>.json` on 19
- `Client/package.json` and `package-lock.json` — the `@umbraco-cms/backoffice` version

A deliberate change to any of them (a dependency update, a new package, a new `.releaserc` rule) has to be made on
**each** line by hand. `merge=ours` only applies when both sides have changed a file: if only `develop/v1` has, the
merge takes v1's version, so check the diff after merging.

The one code-level difference between majors, OpenAPI document registration (Swashbuckle on 17, ASP.NET Core's
native OpenAPI on 19), is isolated into `Composers/OpenApiRegistration.Umbraco17.cs`/`.Umbraco19.cs` and selected by
`$(UmbracoTargetMajor)` in the `.csproj`. If a merge hits a genuine breaking-API conflict elsewhere, resolve it file
by file rather than adding more conditional compilation.

## Commit Messages

This project uses [Conventional Commits](https://www.conventionalcommits.org/) for automated versioning and
changelog generation via semantic-release.

Format: `<type>[optional scope]: <description>`

Common types: `feat` (minor bump), `fix` (patch bump), `chore`/`refactor`/`style`/`test`/`build`/`ci`/`docs`/`perf`/`deps`
(patch bump). A `BREAKING CHANGE:` footer (or `!` after the type) triggers a major bump.

**Never start a line of a commit body with the words `BREAKING CHANGE`** unless the change really is breaking. The
parser treats *any* line beginning `BREAKING CHANGE` (with or without a colon) as a breaking-change note, so even a
sentence like "BREAKING CHANGE footers are now recognised" in a body forces a major release and adds a bogus
"BREAKING CHANGES" section to the release notes. Mention it mid-sentence or in the subject instead (e.g. "treat
breaking changes as major releases"). Once such a commit is pushed it can only be fixed by rewording it and
force-pushing, which is why it's worth checking the message before you push.

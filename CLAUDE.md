# Elekto.XsltApply

A .NET tool (`Elekto.XsltApply` on NuGet, command `elekto-xslt-apply`) that applies `NAME.<configuration>.xslt` to the
file `NAME` beside it, in place, and can then delete the `.xslt` files. Written in C# (.NET 10), MIT.

## Language

Everything in this repository is in English: code, comments, test names, commit messages, documentation and the text
the tool writes. This holds even when the conversation with the maintainer is in Portuguese.

Do not use en or em dashes in prose written for this repository; use commas, colons, parentheses or separate sentences.

## Line endings

LF everywhere (`.gitattributes`: `* text=auto eol=lf`). Never introduce CRLF. The CRLF the tool writes lives in strings
in the code and in the tests, never in a file of the repository.

## Layout

- `src/CommandLine.cs`: the arguments, the help, the exit codes, and where each message goes. Errors go to the standard
  error and everything else, warnings included, to the standard output, because builds fail a step on anything written
  to the standard error.
- `src/XsltApplier.cs`: the run over each directory: the transforms, then the deletion with the `--keep` masks.
- `src/Transformer.cs`: one transform on one file: the placeholder that keeps the blank lines, the expansion of
  `my:replaceWith` and `my:replace`, and the output format.
- `src/KeepMask.cs`: the mask syntax.

## Compatibility is the product

Builds depend on the bytes this tool writes. It writes a file as the original was (its encoding, a byte order mark, a
line break at the end and an XML declaration only if it had them, and the line break of its first line), indents by two
spaces whatever the original used (a decision, not an oversight), and keeps the blank lines as they are. On a real tree of configuration files, version 1.0.0 writes what the
program it replaced wrote, but for the byte order mark that program always added and the line break at the end it always
dropped. A change in the output is a breaking change: it needs a major version and a line in the changelog, even when
the old behavior looks wrong.

The transforms load with `XsltSettings.Default` and no resolver, and run with no resolver: no scripts, no `document()`,
no `xsl:include` or `xsl:import`. `SECURITY.md` promises this; the tests in `TransformerTests` hold it.

## Tests

```bash
dotnet build -c Release
dotnet test --no-build -c Release
```

The expected outputs in `tests/Samples.cs` and `tests/TransformerTests.cs` came from the program this tool replaced,
changed only where this tool writes a file as it was; do not change them to make a test pass. Tests that touch the file system work in a `TempDirectory` of their own.

## Dependencies

The tool references no package; only the tests do. Package versions are locked: `Directory.Build.props` turns on
`RestorePackagesWithLockFile`, and each project keeps its `packages.lock.json`. CI and the publish workflow restore with
`--locked-mode`, so they fail when a lock file does not match its project. After changing a `PackageReference`, run
`dotnet restore` and commit the lock files with it; never edit them by hand. `nuget.config` maps every package to
nuget.org.

## Workflows

- Actions are pinned by full commit SHA, with the release in a comment (`# v7.0.1`); never by tag. Dependabot
  (`.github/dependabot.yml`) proposes updates for actions and NuGet packages, held back a week.
- Restore, build and test run only in jobs with read-only permissions and no secrets. The jobs that can publish
  (`id-token: write`, which logs in to nuget.org, and `contents: write`) run no code from the repository or from NuGet:
  they work from the package the build job made.
- Every job gets the least permissions it needs; the default for both workflows is `contents: read`.
- Secrets reach a command through `env`, never interpolated with `${{ }}` into its text.
- `.github/scripts/verify-package.sh` checks the packed `.nupkg` the same way in CI and at release.

## Work on main

The maintainers commit to `main` directly; contributors from outside send pull requests. Releases come from `main`
only: the publish workflow refuses a tag that `main` does not hold.

## Releases

1. Add a `## X.Y.Z - YYYY-MM-DD` section at the top of `CHANGELOG.md`; it becomes the GitHub Release notes, and the
   publish workflow refuses a version without one.
2. Set `<Version>` in `src/Elekto.XsltApply.csproj`; it must equal the tag.
3. Commit as `chore(release): X.Y.Z`, push, and wait for CI on `main` to pass.
4. Push the annotated tag: `git tag -a vX.Y.Z -m "X.Y.Z" && git push origin vX.Y.Z`.

The tag runs `.github/workflows/publish.yml`: a build job tests and packs with no credentials and hands the `.nupkg` to
a publish job, in the environment `nuget`, which attests its build provenance and pushes it to nuget.org through Trusted
Publishing, as the nuget.org user that the variable `NUGET_USER` names. No key is stored, so when that login fails,
nothing is published. Then comes the GitHub Release, with the package attached. Releases are immutable, and tags
`v*.*.*` cannot be moved or deleted.

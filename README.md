# Elekto.XsltApply

[![NuGet](https://img.shields.io/nuget/v/Elekto.XsltApply.svg)](https://www.nuget.org/packages/Elekto.XsltApply)
[![CI](https://github.com/elekto-com-br/elekto-xslt-apply/actions/workflows/ci.yml/badge.svg)](https://github.com/elekto-com-br/elekto-xslt-apply/actions/workflows/ci.yml)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](https://github.com/elekto-com-br/elekto-xslt-apply/blob/main/LICENSE)

A .NET tool that applies XSLT transforms to XML configuration files in place, by naming convention: under the
directories given, each `NAME.<configuration>.xslt` transforms the file `NAME` beside it. It keeps the blank lines of
the original file, adds a small extension for repeated blocks, and can then delete the `.xslt` files, so that the tree
that is built and shipped carries none.

It is made to turn one source tree into the configuration of one customer or environment right before a build:

```text
Service/
  App.config
  App.config.CustomerA.xslt
  App.config.CustomerB.xslt
  log4net.config
  log4net.config.CustomerA.xslt
```

```shell
elekto-xslt-apply CustomerA 1 Service
```

transforms `App.config` and `log4net.config` with the transforms of `CustomerA`, and deletes all three `.xslt` files.

Elekto has built its own software this way since 2012; this is the tool it uses, published.

## Install

As a global tool:

```shell
dotnet tool install -g Elekto.XsltApply
```

In a build, prefer a local tool: the version is pinned in the repository, and each commit builds with the version it
names.

```shell
dotnet new tool-manifest
dotnet tool install Elekto.XsltApply
```

The build then restores it and runs it through `dotnet`:

```shell
dotnet tool restore
dotnet elekto-xslt-apply CustomerA 1 .
```

It needs the .NET 10 runtime, or a later one.

## Usage

```text
elekto-xslt-apply <configuration> <delete> <directory>... [--keep <mask>]... [--dry-run]
```

| Argument | Meaning |
| -------- | ------- |
| `<configuration>` | The configuration whose transforms are applied, such as `Release` or a customer's name. |
| `<delete>` | `1` deletes every `.xslt` file under the directories after the transforms, of every configuration; `0` keeps them. |
| `<directory>` | A directory searched, with its subdirectories. Repeat it for more than one. |
| `--keep <mask>` | An `.xslt` file that is not deleted, by its path relative to the directory. Repeat it for more than one. |
| `--dry-run` | Reports what would be transformed and deleted, and changes nothing. |
| `--version` | Shows the version. |
| `--help` | Shows the help. |

The first two arguments come first, in this order; the directories and the options follow in any order.

For each directory, in the order given, the tool:

1. finds every file named `NAME.<configuration>.xslt`, at any depth, and applies it to the file `NAME` in the same
   folder, writing the result over it (`Web.config.Release.xslt` transforms `Web.config`); a transform whose file does
   not exist is skipped;
2. with `<delete>` set to `1`, deletes every `.xslt` file under the directory, but those that a `--keep` mask matches.

Files are taken in the ordinal order of their paths, the same on every platform. Each file transformed is reported as
`Transformed: <path>`, each `.xslt` kept as `Kept: <path>`, and then the number deleted.

### Keep masks

A mask is matched against the whole path of the file relative to the directory searched. It takes `/` or `\` as
separator and ignores case.

| Pattern | Matches |
| ------- | ------- |
| `*` | Any characters within a name, but no separator. |
| `?` | One character, but no separator. |
| `**/` | Any number of folders, including none. |
| `**` at the end | Everything below. |

`--keep "Samples/**"` keeps every `.xslt` file below `Samples`, and `--keep "**/Fixture.xslt"` keeps `Fixture.xslt`
wherever it is. A mask that matches no file is reported with a warning, which is not an error: it was mistyped, or is no
longer needed.

### Exit codes

| Code | Meaning |
| ---- | ------- |
| 0 | Done. |
| 1 | A transform failed, or a directory could not be read. The run stops there: the files transformed before keep their new content, and no `.xslt` file of that directory, or of the ones after it, is deleted. |
| 2 | The command line is wrong. Nothing was changed. |

Errors go to the standard error; everything else, warnings included, to the standard output. A build step that fails
on anything written to the standard error fails only on an error.

## The output

A transformed file is written as the original was:

- in its encoding, with a byte order mark only if it had one;
- with the line break of its first line, CRLF or LF (CRLF when it has a single line);
- with a line break after the last line only if it had one;
- with the XML declaration only if it had one. The declaration written always names the encoding
  (`<?xml version="1.0" encoding="utf-8"?>`).

The tool reads UTF-8, and UTF-16 or UTF-32 with a byte order mark. A file in any other encoding stops the run with an
error, and is left as it was, instead of being written back with its characters replaced. Whatever the original used,
the output is indented by two spaces.

An XSLT processor drops the blank lines that separate groups of settings. The tool keeps them: a blank line of the
original stays in the output, but never two in a row and never one right before a closing tag, so that removing an
element leaves no gap behind.

The rest is what the transform writes. The usual one copies everything and changes only what its own templates match:

```xml
<xsl:stylesheet version="1.0" xmlns:xsl="http://www.w3.org/1999/XSL/Transform">

  <!-- Copies every node as it is -->
  <xsl:template match="@*|node()">
    <xsl:copy>
      <xsl:apply-templates select="@*|node()" />
    </xsl:copy>
  </xsl:template>

  <!-- Then changes one value, and removes one attribute -->
  <xsl:template match="appSettings/add[@key='Environment']/@value">
    <xsl:attribute name="value">Production</xsl:attribute>
  </xsl:template>
  <xsl:template match="system.web/compilation/@debug" />

</xsl:stylesheet>
```

## Repeated blocks: my:replaceWith and my:replace

A transform can define a block once and insert it in several places, with up to two parameters. The block is a
`my:replaceWith` element, anywhere in the stylesheet, named by its `name` attribute. Each `my:replace` element is
replaced by the content of the block its `replaceWithName` attribute names, with `$Param1` and `$Param2` replaced by the
values of its `Param1` and `Param2` attributes. Both elements are in the namespace `http://elekto.com.br/XmlTransform`,
and are expanded before the stylesheet is compiled.

```xml
<xsl:stylesheet version="1.0" xmlns:xsl="http://www.w3.org/1999/XSL/Transform"
                xmlns:my="http://elekto.com.br/XmlTransform" exclude-result-prefixes="my">

  <my:replaceWith name="setting">
    <add key="$Param1" value="$Param2" />
  </my:replaceWith>

  <xsl:template match="@*|node()">
    <xsl:copy>
      <xsl:apply-templates select="@*|node()" />
    </xsl:copy>
  </xsl:template>

  <xsl:template match="appSettings">
    <appSettings>
      <my:replace replaceWithName="setting" Param1="Url" Param2="https://example.com" />
      <my:replace replaceWithName="setting" Param1="Timeout" Param2="30" />
    </appSettings>
  </xsl:template>

</xsl:stylesheet>
```

writes

```xml
  <appSettings>
    <add key="Url" value="https://example.com" />
    <add key="Timeout" value="30" />
  </appSettings>
```

- The attribute names `name` and `replaceWithName` are case sensitive; `Param1` and `Param2`, and the placeholders
  `$Param1` and `$Param2`, are not.
- A `my:replaceWith` without a `name`, a `my:replace` without a `replaceWithName`, and a `my:replace` that names a block
  not defined are errors.
- The values are inserted into the markup of the block as they are, so they cannot hold `<`, `&`, or the quote that
  delimits the attribute they land in.
- `exclude-result-prefixes="my"` keeps the namespace declaration out of the output.

## Security

The tool rewrites files and deletes `.xslt` files in the directories it is given, and trusts the transforms it finds
there: run it on trees you mean to change, and use `--dry-run` to see what it would do. The transforms cannot reach
anything else: they run with no embedded scripts, no `document()` function, and no `xsl:include` or `xsl:import`, so a
transform reads only the file it transforms.

Each release is built by GitHub Actions from a tag on `main`, with every action pinned by commit and every package
locked by content hash. The package names the commit it was built from, and its build provenance is attested: verify the
copy attached to the [GitHub Release](https://github.com/elekto-com-br/elekto-xslt-apply/releases) with

```shell
gh attestation verify Elekto.XsltApply.1.0.0.nupkg --repo elekto-com-br/elekto-xslt-apply
```

(nuget.org adds its own signature to the package it serves, which changes its bytes.) Releases are immutable: once
published, neither the package attached nor the tag can change.

To report a vulnerability, see the
[security policy](https://github.com/elekto-com-br/elekto-xslt-apply/blob/main/SECURITY.md).

## Building

```shell
dotnet build -c Release
dotnet test --no-build -c Release
```

Pull requests are welcome. What changed in each version is in the
[changelog](https://github.com/elekto-com-br/elekto-xslt-apply/blob/main/CHANGELOG.md).

## License

[MIT](https://github.com/elekto-com-br/elekto-xslt-apply/blob/main/LICENSE), by Elekto Produtos Financeiros.

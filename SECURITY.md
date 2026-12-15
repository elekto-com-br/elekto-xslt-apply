# Security Policy

Elekto.XsltApply rewrites XML files and deletes `.xslt` files, and does so only within the directories it is given. Its
transforms read nothing but the file they transform: no embedded scripts, no `document()` function, no `xsl:include` or
`xsl:import`. A way around either promise is a vulnerability, and we want to hear about it.

## Reporting a vulnerability

Report it privately, through either:

- [GitHub's private vulnerability reporting](https://github.com/elekto-com-br/elekto-xslt-apply/security/advisories/new);
- an email to sysad@elekto.com.br.

Please do not open a public issue or pull request for it. Say which version you ran (`elekto-xslt-apply --version` shows
it), on which operating system, and which command line, with which files, shows the problem.

## What happens next

We confirm that the report arrived, then fix the problem and release the fix, working on it with you if you wish. Then we
publish a [security advisory](https://github.com/elekto-com-br/elekto-xslt-apply/security/advisories), which credits you
unless you prefer otherwise. Please keep the problem private until the advisory is out.

## Supported versions

Security fixes go into a new release; earlier releases are not patched. Update the global tool with
`dotnet tool update -g Elekto.XsltApply`, or the version in your tool manifest.

## Scope

These are vulnerabilities in this tool:

- a file written or deleted outside the directories given, other than through a symbolic link or a junction inside them;
- a file other than an `.xslt` deleted;
- a transform that reads a file other than the one it transforms, or reaches the network, or runs code;
- a package on nuget.org, or attached to a GitHub Release, that was not built by this repository's workflow from a tag on
  `main`.

These are not:

- what a transform does to the file it transforms: the tool trusts the transforms it is given, and whoever can change
  them controls the output;
- the `.xslt` files of every configuration being deleted when `<delete>` is `1`, which is what it is for; `--dry-run`
  shows them first;
- flaws in .NET or in its XSLT processor, unless this tool is what makes them reachable; report those to Microsoft.

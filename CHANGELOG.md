# Changelog

What changed in each version of Elekto.XsltApply, the newest first. Each section is also the text of that version's
[GitHub Release](https://github.com/elekto-com-br/elekto-xslt-apply/releases).

## 1.0.0 - 2026-12-15

The first public release, as a .NET tool, of the program Elekto has used in its builds since 2012. The transforms and
the command line are those of the program. On Elekto's own configuration files, the output differs from the program's
only in the byte order mark and in the line break at the end, as the first row below says. The differences:

| Change | Before |
| ------ | ------ |
| A file is written as it was: in its encoding, with a byte order mark, a line break at the end and an XML declaration only if it had them, and with the line break of its first line | Always in UTF-8 with a byte order mark and an XML declaration, with CRLF and no line break at the end |
| A file that is not valid UTF-8, nor UTF-16 or UTF-32 with a byte order mark, stops the run and is left as it was | Read as UTF-8, with the invalid bytes replaced |
| A `my:replaceWith` block of several nodes is inserted in its order | In reverse order |
| `xsl:include` and `xsl:import` are refused explicitly, as are embedded scripts and the `document()` function | Refused by the defaults of .NET |
| Each file transformed is reported, and then the number of `.xslt` files deleted | Only the files kept were |
| `--dry-run` reports what would be transformed and deleted, and changes nothing | No such option |
| `--help` and `--version` | No such options |
| An error is one line on the standard error, with exit code 1; a wrong command line exits with 2 | An unhandled exception, or -1 |
| Files are taken in the ordinal order of their paths, on every platform | In the order the file system listed them |
| Messages in English | In Portuguese |

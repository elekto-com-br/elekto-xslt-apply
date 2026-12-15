// Copyright (c) 2012-2026 Elekto Produtos Financeiros. Licensed under the MIT License.
// See the LICENSE file for the full license text.

using System.Text;

namespace Elekto.XsltApply.Tests;

/// <summary>
/// Files and transforms shared by the tests, and the way to read what the tool wrote.
/// </summary>
/// <remarks>
/// The expected outputs were written by the executable this tool replaces, from the same inputs, and then changed only where
/// this tool writes a file as it was, and that executable did not: the byte order mark, the line break, the line break at
/// the end and the XML declaration.
/// </remarks>
internal static class Samples
{
    /// <summary>
    /// The transform that copies everything as it is, but the elements named.
    /// </summary>
    /// <param name="removed">The names of the elements removed.</param>
    public static string IdentityRemoving(params string[] removed) =>
        """
        <xsl:stylesheet version="1.0" xmlns:xsl="http://www.w3.org/1999/XSL/Transform">
          <xsl:template match="@*|node()"><xsl:copy><xsl:apply-templates select="@*|node()"/></xsl:copy></xsl:template>
        """
        + string.Concat(removed.Select(r => $"\n  <xsl:template match=\"{r}\"/>"))
        + "\n</xsl:stylesheet>\n";

    /// <summary>
    /// A configuration file with CRLF line breaks, a run of two blank lines and a blank line before a closing tag.
    /// </summary>
    public const string ConfigWithBlankLines =
        "<?xml version=\"1.0\" encoding=\"utf-8\"?>\r\n" +
        "<configuration>\r\n" +
        "  <a x=\"1\" />\r\n" +
        "\r\n" +
        "\r\n" +
        "  <b />\r\n" +
        "\r\n" +
        "  <c>\r\n" +
        "    <d />\r\n" +
        "\r\n" +
        "  </c>\r\n" +
        "</configuration>\r\n";

    /// <summary>
    /// <see cref="ConfigWithBlankLines"/> without the element b, as the tool writes it.
    /// </summary>
    public const string ConfigWithBlankLinesWithoutB =
        "<?xml version=\"1.0\" encoding=\"utf-8\"?>\r\n" +
        "<configuration>\r\n" +
        "  <a x=\"1\" />\r\n" +
        "\r\n" +
        "  <c>\r\n" +
        "    <d />\r\n" +
        "  </c>\r\n" +
        "</configuration>\r\n";

    /// <summary>
    /// Reads a file the tool wrote.
    /// </summary>
    /// <returns>Whether it starts with the UTF-8 byte order mark, and its text after it.</returns>
    public static (bool HasByteOrderMark, string Text) ReadOutput(string path)
    {
        var bytes = File.ReadAllBytes(path);
        var hasByteOrderMark = bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF;
        var start = hasByteOrderMark ? 3 : 0;
        return (hasByteOrderMark, Encoding.UTF8.GetString(bytes, start, bytes.Length - start));
    }
}

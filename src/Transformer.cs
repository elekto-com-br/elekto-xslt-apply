// Copyright (c) 2012-2026 Elekto Produtos Financeiros. Licensed under the MIT License.
// See the LICENSE file for the full license text.

using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Xsl;

namespace Elekto.XsltApply;

/// <summary>
/// Applies one transform to one XML file, keeping its blank lines and expanding the <c>my:replaceWith</c> and
/// <c>my:replace</c> elements of the transform.
/// </summary>
internal static class Transformer
{
    /// <summary>
    /// The namespace of the <c>my:replaceWith</c> and <c>my:replace</c> elements.
    /// </summary>
    public const string ExtensionNamespace = "http://elekto.com.br/XmlTransform";

    /// <remarks>
    /// The placeholder line cannot be an XML comment, or a blank line inside a comment would become a comment within a comment.
    /// </remarks>
    private static readonly string EmptyLineElementString = $"<x-newline-placeholder-{Guid.NewGuid()} />";

    /// <summary>
    /// The encodings recognized by their byte order marks. The longer marks come first, so that UTF-32 LE is not taken for
    /// UTF-16 LE.
    /// </summary>
    /// <remarks>
    /// Every encoding here, and <see cref="Utf8WithoutByteOrderMark"/>, fails on invalid bytes instead of replacing them, so
    /// that a file in another encoding stops the run instead of being written back with its accents lost.
    /// </remarks>
    private static readonly Encoding[] EncodingsWithByteOrderMark =
    [
        new UTF32Encoding(bigEndian: false, byteOrderMark: true, throwOnInvalidCharacters: true),
        new UTF32Encoding(bigEndian: true, byteOrderMark: true, throwOnInvalidCharacters: true),
        new UTF8Encoding(encoderShouldEmitUTF8Identifier: true, throwOnInvalidBytes: true),
        new UnicodeEncoding(bigEndian: false, byteOrderMark: true, throwOnInvalidBytes: true),
        new UnicodeEncoding(bigEndian: true, byteOrderMark: true, throwOnInvalidBytes: true)
    ];

    /// <summary>
    /// The encoding of a file without a byte order mark.
    /// </summary>
    private static readonly Encoding Utf8WithoutByteOrderMark =
        new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    /// <summary>
    /// Applies the transform to the XML file and returns the document to write in its place.
    /// </summary>
    /// <param name="file">The XML file transformed.</param>
    /// <param name="xsltFile">The transform.</param>
    /// <returns>The transformed document, indented by two spaces and otherwise written as the file was: in its encoding,
    ///     with a byte order mark and an XML declaration only if it had them, with the line break of its first line, and
    ///     with a line break at the end only if it had one.</returns>
    /// <exception cref="ApplicationException">The file is not valid in the encoding of its byte order mark, or in UTF-8
    ///     when it has none.</exception>
    public static TransformedDocument Apply(string file, string xsltFile)
    {
        // input
        var (text, encoding) = ReadText(file);
        var newLine = GetNewLine(text);
        var adjustedFileString = GetAdjustedXmlFile(text);
        var xmlDocument = new XmlDocument();
        xmlDocument.LoadXml(adjustedFileString);

        // xslt: no embedded script, no document() function, and no resolver, so xsl:include and xsl:import are refused and
        // the transform reads nothing but the file transformed
        var adjustedXsltFile = GetAdjustedXsltFile(xsltFile);
        var transform = new XslCompiledTransform();
        transform.Load(adjustedXsltFile, XsltSettings.Default, stylesheetResolver: null);

        // output, written as the file was
        var settings = new XmlWriterSettings
        {
            Encoding = encoding,
            OmitXmlDeclaration = xmlDocument.FirstChild is not XmlDeclaration,
            Indent = true,
            IndentChars = "  ",
            NewLineChars = newLine,
            NewLineHandling = NewLineHandling.None
        };

        using var stream = new MemoryStream();
        using (var writer = XmlWriter.Create(stream, settings))
        {
            transform.Transform(xmlDocument, arguments: null, writer, documentResolver: null);
        }

        stream.Position = 0;
        using var reader = new StreamReader(stream, encoding);
        var result = GetAdjustedResult(reader, newLine);
        return new TransformedDocument(text.EndsWith('\n') ? result + newLine : result, encoding);
    }

    /// <summary>
    /// Reads the text of the file in the encoding its byte order mark names, or in UTF-8 when it has none.
    /// </summary>
    /// <returns>The text, without the byte order mark, and the encoding, which writes the mark only if the file had it.</returns>
    /// <exception cref="ApplicationException">The file is not valid in that encoding.</exception>
    private static (string Text, Encoding Encoding) ReadText(string file)
    {
        var bytes = File.ReadAllBytes(file);
        var encoding = EncodingsWithByteOrderMark.FirstOrDefault(e => bytes.AsSpan().StartsWith(e.Preamble))
            ?? Utf8WithoutByteOrderMark;
        var preambleLength = encoding.Preamble.Length;

        try
        {
            return (encoding.GetString(bytes, preambleLength, bytes.Length - preambleLength), encoding);
        }
        catch (DecoderFallbackException ex)
        {
            throw new ApplicationException(
                $"The file is not valid {encoding.WebName}: {ex.Message.TrimEnd('.')}. The tool reads UTF-8, and UTF-16 or UTF-32 with a byte order mark.",
                ex);
        }
    }

    /// <summary>
    /// The line break of the file: that of its first line, or CRLF when it has a single line.
    /// </summary>
    private static string GetNewLine(string text)
    {
        var index = text.IndexOf('\n');
        if (index < 0) return "\r\n";
        return index > 0 && text[index - 1] == '\r' ? "\r\n" : "\n";
    }

    /// <summary>
    /// Returns the text of the original XML file, with each blank line (from the root on) replaced by a placeholder element.
    /// </summary>
    /// <remarks>
    /// A hack, so that the XmlDocument keeps the blank lines, which were probably put there to make the XML easier to read.
    /// The placeholders are removed at the end of the process.
    ///
    /// The placeholder must be a valid XML element. It cannot be an XML comment: a blank line inside a comment would then put
    ///     a comment within a comment, which XML does not allow.
    ///
    /// The replacement starts only after the start of the root element; before it, the file would end up with two roots.
    /// </remarks>
    private static string GetAdjustedXmlFile(string fileString)
    {
        var xmlDocument = new XmlDocument();
        xmlDocument.LoadXml(fileString);

        var rootName = xmlDocument.DocumentElement?.Name;
        var rootStartIndex = Regex.Match(fileString, $"<\\s*{rootName}", RegexOptions.Compiled | RegexOptions.Multiline).Index;
        var start = fileString.Substring(0, rootStartIndex);

        var emptyLineRegex = new Regex(@"^\s*$", RegexOptions.Compiled | RegexOptions.Multiline);
        var end = emptyLineRegex.Replace(fileString.Substring(rootStartIndex).Trim(), EmptyLineElementString);
        return start + end;
    }

    /// <summary>
    /// Loads the transform, replacing each <c>my:replace</c> element with the content of the <c>my:replaceWith</c> it names.
    /// </summary>
    private static XmlDocument GetAdjustedXsltFile(string xsltFile)
    {
        var correctXslFile = new XmlDocument();
        correctXslFile.Load(xsltFile);

        var namespaceManager = new XmlNamespaceManager(correctXslFile.NameTable);
        namespaceManager.AddNamespace("my", ExtensionNamespace);

        // Keeps the nodes with the groups defined
        var replaceWithByName = new Dictionary<string, XmlNode>();
        var replaceWithNodes = correctXslFile.SelectNodes("//my:replaceWith", namespaceManager);
        if (replaceWithNodes != null && replaceWithNodes.Count > 0)
        {
            foreach (XmlNode replaceWithNode in replaceWithNodes)
            {
                var nameAttribute = replaceWithNode.Attributes?["name"];
                if (nameAttribute == null)
                {
                    throw new ApplicationException(
                        $"A my:replaceWith element must have a 'name' attribute (case sensitive): <my:replaceWith name=\"example\">. Found: {replaceWithNode.Value}");
                }
                var replaceWithName = nameAttribute.Value;
                replaceWithByName.Add(replaceWithName, replaceWithNode);

                // Removes the node with the group
                replaceWithNode.ParentNode?.RemoveChild(replaceWithNode);
            }
        }

        var replaceNodes = correctXslFile.SelectNodes("//my:replace", namespaceManager);
        if (replaceNodes != null && replaceNodes.Count > 0)
        {
            foreach (XmlNode replaceNode in replaceNodes)
            {
                var replaceWithNameAttribute = replaceNode.Attributes?["replaceWithName"];
                if (replaceWithNameAttribute == null)
                {
                    throw new ApplicationException(
                        $"A my:replace element must have a 'replaceWithName' attribute (case sensitive): <my:replace replaceWithName=\"example\">. Found: {replaceNode.Value}");
                }
                var replaceWithName = replaceWithNameAttribute.Value;

                if (!replaceWithByName.TryGetValue(replaceWithName, out var replaceWithNode))
                {
                    throw new ApplicationException($"A my:replace element names an undefined my:replaceWith ('{replaceWithName}').");
                }

                var resultNode = replaceWithNode.CloneNode(true);
                var param1Attribute = replaceNode.Attributes?.Cast<XmlAttribute>().SingleOrDefault(x => x.Name.Equals("Param1", StringComparison.InvariantCultureIgnoreCase));
                if (param1Attribute != null)
                {
                    resultNode.InnerXml = Regex.Replace(resultNode.InnerXml, "\\$Param1", param1Attribute.Value, RegexOptions.IgnoreCase);
                }

                var param2Attribute = replaceNode.Attributes?.Cast<XmlAttribute>().SingleOrDefault(x => x.Name.Equals("Param2", StringComparison.InvariantCultureIgnoreCase));
                if (param2Attribute != null)
                {
                    resultNode.InnerXml = Regex.Replace(resultNode.InnerXml, "\\$Param2", param2Attribute.Value, RegexOptions.IgnoreCase);
                }

                // Inserts the adjusted nodes after the node that applies the group, each after the one before, in the order
                // of the group
                var parentNode = replaceNode.ParentNode;
                XmlNode previousNode = replaceNode;
                foreach (XmlNode childNode in resultNode.ChildNodes)
                {
                    var nodeToInsert = childNode.CloneNode(true);
                    parentNode?.InsertAfter(nodeToInsert, previousNode);
                    previousNode = nodeToInsert;
                }

                // Removes the node that applies the group
                parentNode?.RemoveChild(replaceNode);
            }
        }

        return correctXslFile;
    }

    /// <summary>
    /// Returns the text of the transformed XML, with the lines that hold the placeholder element turned back into blank lines.
    /// </summary>
    /// <remarks>
    /// Never writes two blank lines in a row, so that the regions the transform removed from the original XML leave no large
    ///     gaps behind.
    /// </remarks>
    /// <param name="reader">The transformed XML.</param>
    /// <param name="newLine">The line break written between the lines.</param>
    private static string GetAdjustedResult(TextReader reader, string newLine)
    {
        var newLineRegex = new Regex($@"^\s*{EmptyLineElementString}\s*$", RegexOptions.Compiled);

        var lines = new List<string>();
        string? previousAdjustedLine = null;
        while (reader.ReadLine() is { } line)
        {
            var adjustedLine = newLineRegex.Replace(line, string.Empty);

            if (string.IsNullOrWhiteSpace(previousAdjustedLine))
            {
                // Does not write two blank lines in a row
                if (string.IsNullOrWhiteSpace(adjustedLine)) continue;

                // A line that starts by closing an element cannot follow a blank line
                if (adjustedLine.Trim().StartsWith("</"))
                {
                    lines.RemoveAt(lines.Count - 1);
                }
            }

            lines.Add(adjustedLine);
            previousAdjustedLine = adjustedLine;
        }

        return string.Join(newLine, lines);
    }
}

// Copyright (c) 2012-2026 Elekto Produtos Financeiros. Licensed under the MIT License.
// See the LICENSE file for the full license text.

using System.Text;

namespace Elekto.XsltApply;

/// <summary>
/// A transformed document, and the encoding it is written in.
/// </summary>
/// <param name="text">The text of the document, without a byte order mark.</param>
/// <param name="encoding">The encoding of the file transformed, which writes a byte order mark only if that file had one.</param>
internal sealed class TransformedDocument(string text, Encoding encoding)
{
    public string Text { get; } = text;

    public Encoding Encoding { get; } = encoding;

    /// <summary>
    /// Writes the document to the file, in place of its content.
    /// </summary>
    public void WriteTo(string path) => File.WriteAllText(path, Text, Encoding);
}

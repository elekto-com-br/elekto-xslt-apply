// Copyright (c) 2012-2026 Elekto Produtos Financeiros. Licensed under the MIT License.
// See the LICENSE file for the full license text.

using System.Text;

namespace Elekto.XsltApply.Tests;

/// <summary>
/// A directory of its own under the system's temporary folder, deleted with everything in it when disposed.
/// </summary>
internal sealed class TempDirectory : IDisposable
{
    public TempDirectory()
    {
        Root = Path.Combine(Path.GetTempPath(), "elekto-xslt-apply-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Root);
    }

    /// <summary>
    /// The full path of the directory.
    /// </summary>
    public string Root { get; }

    /// <summary>
    /// The full path of a file in the directory.
    /// </summary>
    /// <param name="relativePath">The path relative to the directory, with '/' as separator.</param>
    public string PathOf(string relativePath) =>
        Path.Combine(Root, relativePath.Replace('/', Path.DirectorySeparatorChar));

    /// <summary>
    /// Writes a file in UTF-8 without a byte order mark, creating its folders.
    /// </summary>
    /// <param name="relativePath">The path relative to the directory, with '/' as separator.</param>
    /// <param name="content">The text of the file.</param>
    /// <returns>The full path of the file.</returns>
    public string Write(string relativePath, string content) =>
        Write(relativePath, content, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));

    /// <summary>
    /// Writes a file in the encoding given, with the byte order mark that encoding writes, creating its folders.
    /// </summary>
    /// <param name="relativePath">The path relative to the directory, with '/' as separator.</param>
    /// <param name="content">The text of the file.</param>
    /// <param name="encoding">The encoding of the file.</param>
    /// <returns>The full path of the file.</returns>
    public string Write(string relativePath, string content, Encoding encoding)
    {
        var path = PathOf(relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content, encoding);
        return path;
    }

    /// <summary>
    /// The files in the directory, at any depth, by their paths relative to it with '/' as separator, in ordinal order.
    /// </summary>
    public IReadOnlyList<string> Files() =>
        Directory.EnumerateFiles(Root, "*", SearchOption.AllDirectories)
            .Select(f => Path.GetRelativePath(Root, f).Replace('\\', '/'))
            .Order(StringComparer.Ordinal)
            .ToList();

    public void Dispose()
    {
        if (Directory.Exists(Root))
        {
            Directory.Delete(Root, recursive: true);
        }
    }
}

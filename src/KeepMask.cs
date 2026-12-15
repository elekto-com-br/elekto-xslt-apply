// Copyright (c) 2012-2026 Elekto Produtos Financeiros. Licensed under the MIT License.
// See the LICENSE file for the full license text.

using System.Text;
using System.Text.RegularExpressions;

namespace Elekto.XsltApply;

/// <summary>
/// A <c>--keep</c> mask: an <c>.xslt</c> file that is not deleted, by its path relative to the directory searched.
/// </summary>
/// <remarks>
/// The mask takes '/' or '\' as separator and ignores case. '*' and '?' match within a name, and '**' matches any number of
///     folders: 'Folder/**' takes everything below Folder, and '**/*.xslt' the .xslt files at any depth.
/// </remarks>
internal sealed class KeepMask
{
    private readonly Regex _regex;

    /// <param name="mask">The mask as given on the command line.</param>
    public KeepMask(string mask)
    {
        Mask = mask;
        _regex = ToRegex(mask);
    }

    /// <summary>
    /// The mask as given on the command line.
    /// </summary>
    public string Mask { get; }

    /// <summary>
    /// Whether the mask matches a file.
    /// </summary>
    /// <param name="relativePath">The path of the file relative to the directory searched, with '/' as separator.</param>
    public bool IsMatch(string relativePath) => _regex.IsMatch(relativePath);

    /// <summary>
    /// Converts the mask into the regular expression that compares it with the path relative to the directory.
    /// </summary>
    private static Regex ToRegex(string mask)
    {
        var normalized = mask.Replace('\\', '/').TrimStart('/');
        var pattern = new StringBuilder("^");
        for (var i = 0; i < normalized.Length; i++)
        {
            var c = normalized[i];
            if (c == '*' && i + 1 < normalized.Length && normalized[i + 1] == '*')
            {
                i++;
                if (i + 1 < normalized.Length && normalized[i + 1] == '/')
                {
                    i++;
                    pattern.Append("(?:.*/)?");
                }
                else
                {
                    pattern.Append(".*");
                }
            }
            else if (c == '*')
            {
                pattern.Append("[^/]*");
            }
            else if (c == '?')
            {
                pattern.Append("[^/]");
            }
            else
            {
                pattern.Append(Regex.Escape(c.ToString()));
            }
        }

        return new Regex(pattern.Append('$').ToString(), RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    }
}

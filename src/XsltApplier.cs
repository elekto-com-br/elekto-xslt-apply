// Copyright (c) 2012-2026 Elekto Produtos Financeiros. Licensed under the MIT License.
// See the LICENSE file for the full license text.

namespace Elekto.XsltApply;

/// <summary>
/// Applies the transforms of a configuration under each directory and then, when asked, deletes the <c>.xslt</c> files.
/// </summary>
/// <param name="output">Where the progress, the files kept and the warnings are written.</param>
internal sealed class XsltApplier(TextWriter output)
{
    /// <summary>
    /// Does what the options ask.
    /// </summary>
    /// <exception cref="ApplicationException">A transform failed. The files transformed before it keep their new content, and
    ///     no <c>.xslt</c> file of its directory, or of the ones after it, is deleted.</exception>
    public void Run(Options options)
    {
        var matchedMasks = new HashSet<string>();
        var deletedCount = 0;

        foreach (var root in options.Roots)
        {
            foreach (var xsltFile in FindFiles(root, $"*.{options.Configuration}.xslt"))
            {
                // NAME.Release.xslt transforms the file NAME beside it
                var file = Path.Combine(Path.GetDirectoryName(xsltFile) ?? string.Empty,
                    Path.GetFileNameWithoutExtension(Path.GetFileNameWithoutExtension(xsltFile)));
                if (!File.Exists(file)) continue;

                try
                {
                    var result = Transformer.Apply(file, xsltFile);
                    if (!options.DryRun)
                    {
                        result.WriteTo(file);
                    }
                }
                catch (Exception ex)
                {
                    throw new ApplicationException($"Error processing file '{file}': {ex.Message}", ex);
                }

                output.WriteLine($"{(options.DryRun ? "Would transform" : "Transformed")}: {GetRelativePath(root, file)}");
            }

            if (!options.DeleteXslt) continue;

            // Deletes every transform file, but those that match a --keep mask
            foreach (var file in FindFiles(root, "*.xslt"))
            {
                var relativePath = GetRelativePath(root, file);
                var masks = options.KeepMasks.Where(k => k.IsMatch(relativePath)).Select(k => k.Mask).ToList();
                if (masks.Count > 0)
                {
                    matchedMasks.UnionWith(masks);
                    output.WriteLine($"Kept: {relativePath}");
                    continue;
                }

                if (options.DryRun)
                {
                    output.WriteLine($"Would delete: {relativePath}");
                }
                else
                {
                    File.Delete(file);
                }
                deletedCount++;
            }
        }

        if (!options.DeleteXslt) return;

        output.WriteLine($"{(options.DryRun ? "Would delete" : "Deleted")} {deletedCount} .xslt file(s).");

        // A mask that matches nothing was mistyped, or is no longer needed: a warning, not an error
        foreach (var mask in options.KeepMasks.Select(k => k.Mask).Distinct().Where(m => !matchedMasks.Contains(m)))
        {
            output.WriteLine($"Warning: the --keep mask '{mask}' matched no .xslt file.");
        }
    }

    /// <summary>
    /// The files under the directory, at any depth, whose names match the pattern, in the ordinal order of their relative
    /// paths with '/' as separator, so that the output is the same on every platform.
    /// </summary>
    private static List<string> FindFiles(string root, string pattern) =>
        Directory.EnumerateFiles(root, pattern, SearchOption.AllDirectories)
            .OrderBy(file => GetRelativePath(root, file), StringComparer.Ordinal)
            .ToList();

    /// <summary>
    /// The path of the file relative to the directory searched, with '/' as separator on every platform.
    /// </summary>
    private static string GetRelativePath(string root, string file) => Path.GetRelativePath(root, file).Replace('\\', '/');
}

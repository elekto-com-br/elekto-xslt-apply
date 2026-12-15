// Copyright (c) 2012-2026 Elekto Produtos Financeiros. Licensed under the MIT License.
// See the LICENSE file for the full license text.

namespace Elekto.XsltApply;

/// <summary>
/// What the command line asks for.
/// </summary>
/// <param name="configuration">The configuration whose transforms are applied: <c>Release</c> applies every
///     <c>NAME.Release.xslt</c> to the file <c>NAME</c> beside it.</param>
/// <param name="deleteXslt">Whether every <c>.xslt</c> file under the directories is deleted after the transforms, but those
///     that a <c>--keep</c> mask matches.</param>
/// <param name="roots">The directories searched, each with its subdirectories.</param>
/// <param name="keepMasks">The <c>.xslt</c> files that are not deleted.</param>
/// <param name="dryRun">Whether the tool only reports what it would transform and delete, and changes nothing.</param>
internal sealed class Options(
    string configuration,
    bool deleteXslt,
    IReadOnlyList<string> roots,
    IReadOnlyList<KeepMask> keepMasks,
    bool dryRun)
{
    public string Configuration { get; } = configuration;

    public bool DeleteXslt { get; } = deleteXslt;

    public IReadOnlyList<string> Roots { get; } = roots;

    public IReadOnlyList<KeepMask> KeepMasks { get; } = keepMasks;

    public bool DryRun { get; } = dryRun;
}

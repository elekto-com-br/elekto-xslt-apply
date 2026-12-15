// Copyright (c) 2012-2026 Elekto Produtos Financeiros. Licensed under the MIT License.
// See the LICENSE file for the full license text.

using System.Diagnostics.CodeAnalysis;
using System.Reflection;

namespace Elekto.XsltApply;

/// <summary>
/// Reads the command line, runs the tool and turns the outcome into an exit code.
/// </summary>
internal static class CommandLine
{
    /// <summary>
    /// The tool did what it was asked.
    /// </summary>
    public const int Success = 0;

    /// <summary>
    /// A transform failed, or a directory could not be read. The run stopped there: the files transformed before keep their
    /// new content, and no <c>.xslt</c> file of that directory, or of the ones after it, was deleted.
    /// </summary>
    public const int Failure = 1;

    /// <summary>
    /// The command line is wrong. Nothing was changed.
    /// </summary>
    public const int UsageError = 2;

    /// <summary>
    /// The command that runs the tool, as the package installs it.
    /// </summary>
    public const string CommandName = "elekto-xslt-apply";

    /// <summary>
    /// Runs the tool.
    /// </summary>
    /// <param name="args">The command line.</param>
    /// <param name="output">Where the help, the progress and the warnings go.</param>
    /// <param name="error">Where the errors go.</param>
    /// <returns><see cref="Success"/>, <see cref="Failure"/> or <see cref="UsageError"/>.</returns>
    public static int Run(string[] args, TextWriter output, TextWriter error)
    {
        if (args.Any(a => a is "--help" or "-h" or "-?" or "/?"))
        {
            WriteUsage(output);
            return Success;
        }

        if (args.Any(a => a == "--version"))
        {
            output.WriteLine($"{CommandName} {GetVersion()}");
            return Success;
        }

        if (!TryParse(args, out var options, out var message))
        {
            error.WriteLine($"error: {message}");
            error.WriteLine($"Run '{CommandName} --help' for usage.");
            return UsageError;
        }

        try
        {
            new XsltApplier(output).Run(options);
            return Success;
        }
        catch (Exception ex)
        {
            error.WriteLine($"error: {ex.Message}");
            return Failure;
        }
    }

    /// <summary>
    /// Reads the command line: the configuration, 0 or 1, and then directories, <c>--keep</c> masks and <c>--dry-run</c>, in any
    /// order.
    /// </summary>
    /// <param name="args">The command line.</param>
    /// <param name="options">What it asks for, when it is right.</param>
    /// <param name="message">What is wrong with it, when it is not.</param>
    /// <returns>Whether the command line is right.</returns>
    internal static bool TryParse(string[] args,
        [NotNullWhen(true)] out Options? options,
        [NotNullWhen(false)] out string? message)
    {
        options = null;

        if (args.Length < 3)
        {
            message = "expected a configuration, 0 or 1, and at least one directory.";
            return false;
        }

        bool deleteXslt;
        switch (args[1].Trim())
        {
            case "0":
                deleteXslt = false;
                break;
            case "1":
                deleteXslt = true;
                break;
            default:
                message = $"the second argument must be 1, to delete the .xslt files, or 0, to keep them, not '{args[1]}'.";
                return false;
        }

        var roots = new List<string>();
        var keepMasks = new List<KeepMask>();
        var dryRun = false;
        for (var i = 2; i < args.Length; i++)
        {
            if (args[i].Equals("--dry-run", StringComparison.OrdinalIgnoreCase))
            {
                dryRun = true;
                continue;
            }

            if (!args[i].Equals("--keep", StringComparison.OrdinalIgnoreCase))
            {
                roots.Add(args[i]);
                continue;
            }

            if (++i == args.Length)
            {
                message = "--keep needs a mask after it.";
                return false;
            }
            keepMasks.Add(new KeepMask(args[i]));
        }

        if (roots.Count == 0)
        {
            message = "no directory given.";
            return false;
        }

        options = new Options(args[0], deleteXslt, roots, keepMasks, dryRun);
        message = null;
        return true;
    }

    /// <summary>
    /// The version of the package, with the commit it was built from when the build knew it.
    /// </summary>
    private static string GetVersion() =>
        typeof(CommandLine).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
        ?? typeof(CommandLine).Assembly.GetName().Version?.ToString()
        ?? "unknown";

    private static void WriteUsage(TextWriter output)
    {
        output.WriteLine($"""
            Usage: {CommandName} <configuration> <delete> <directory>... [--keep <mask>]... [--dry-run]

            Applies every NAME.<configuration>.xslt found under the directories to the file NAME beside it, in place.

            Arguments:
              <configuration>  The configuration whose transforms are applied, such as Release or a customer's name.
              <delete>         1 deletes every .xslt file under the directories after the transforms; 0 keeps them.
              <directory>      A directory searched, with its subdirectories. Repeat it for more than one.

            Options:
              --keep <mask>    An .xslt file that is not deleted, by its path relative to the directory. '*' and '?'
                               match within a name, and '**' any number of folders. Repeat it for more than one.
                               Example: --keep "Samples/**" --keep "**/Fixture.xslt"
              --dry-run        Reports what would be transformed and deleted, and changes nothing.
              --version        Shows the version.
              --help           Shows this help.

            Exit codes: 0 success, 1 a transform or a directory failed, 2 a wrong command line.
            """);
    }
}

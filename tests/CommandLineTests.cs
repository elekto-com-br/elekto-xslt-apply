// Copyright (c) 2012-2026 Elekto Produtos Financeiros. Licensed under the MIT License.
// See the LICENSE file for the full license text.

namespace Elekto.XsltApply.Tests;

/// <summary>
/// The command line: what it accepts, the exit codes and where the messages go.
/// </summary>
[TestFixture]
public class CommandLineTests
{
    [TestCase("--help")]
    [TestCase("-h")]
    [TestCase("-?")]
    public void Help_GoesToTheOutput_AndSucceeds(string option)
    {
        var (exitCode, output, error) = Run("Release", "1", option);

        Assert.That(exitCode, Is.EqualTo(CommandLine.Success));
        Assert.That(output, Does.StartWith("Usage: elekto-xslt-apply <configuration> <delete> <directory>..."));
        Assert.That(error, Is.Empty);
    }

    [Test]
    public void Version_NamesTheCommand_AndSucceeds()
    {
        var (exitCode, output, _) = Run("--version");

        Assert.That(exitCode, Is.EqualTo(CommandLine.Success));
        Assert.That(output, Does.Match(@"^elekto-xslt-apply \d+\.\d+\.\d+"));
    }

    [TestCase(new string[0], "expected a configuration")]
    [TestCase(new[] { "Release", "1" }, "expected a configuration")]
    [TestCase(new[] { "Release", "yes", "dir" }, "the second argument must be 1, to delete the .xslt files, or 0, to keep them, not 'yes'")]
    [TestCase(new[] { "Release", "1", "dir", "--keep" }, "--keep needs a mask")]
    [TestCase(new[] { "Release", "1", "--dry-run" }, "no directory given")]
    [TestCase(new[] { "Release", "0", "--keep", "a/**" }, "no directory given")]
    public void AWrongCommandLine_IsAUsageError_OnTheErrorStream(string[] args, string message)
    {
        var (exitCode, output, error) = Run(args);

        Assert.That(exitCode, Is.EqualTo(CommandLine.UsageError));
        Assert.That(output, Is.Empty);
        Assert.That(error, Does.StartWith($"error: {message}"));
        Assert.That(error, Does.Contain("--help"));
    }

    [Test]
    public void DirectoriesMasksAndDryRun_ComeInAnyOrder()
    {
        var parsed = CommandLine.TryParse(
            ["Contoso", " 1 ", "--KEEP", "a/**", "one", "--dry-run", "two", "--keep", "**/b.xslt"], out var options, out var message);

        Assert.That(parsed, Is.True, message);
        Assert.That(options!.Configuration, Is.EqualTo("Contoso"));
        Assert.That(options.DeleteXslt, Is.True);
        Assert.That(options.Roots, Is.EqualTo(new[] { "one", "two" }));
        Assert.That(options.KeepMasks.Select(k => k.Mask), Is.EqualTo(new[] { "a/**", "**/b.xslt" }));
        Assert.That(options.DryRun, Is.True);
    }

    [Test]
    public void AMissingDirectory_IsAFailure_OnTheErrorStream()
    {
        using var directory = new TempDirectory();
        var missing = directory.PathOf("missing");

        var (exitCode, _, error) = Run("Release", "1", missing);

        Assert.That(exitCode, Is.EqualTo(CommandLine.Failure));
        Assert.That(error, Does.StartWith("error: ").And.Contain("missing"));
    }

    [Test]
    public void AFailedTransform_IsAFailure_NamingTheFile()
    {
        using var directory = new TempDirectory();
        directory.Write("a.config", "<configuration />");
        directory.Write("a.config.Release.xslt", "<not-a-stylesheet />");

        var (exitCode, _, error) = Run("Release", "1", directory.Root);

        Assert.That(exitCode, Is.EqualTo(CommandLine.Failure));
        Assert.That(error, Does.StartWith($"error: Error processing file '{directory.PathOf("a.config")}'"));
    }

    [Test]
    public void ASuccessfulRun_WritesNothingToTheErrorStream()
    {
        using var directory = new TempDirectory();
        directory.Write("app.config", Samples.ConfigWithBlankLines);
        directory.Write("app.config.Release.xslt", Samples.IdentityRemoving("b"));
        directory.Write("Samples/one.xslt", Samples.IdentityRemoving());

        var (exitCode, output, error) = Run("Release", "1", directory.Root, "--keep", "Samples/**", "--keep", "None/**");

        Assert.That(exitCode, Is.EqualTo(CommandLine.Success));
        Assert.That(error, Is.Empty, "A build step that fails on anything written to stderr must pass, warnings included.");
        Assert.That(output, Does.Contain("Transformed: app.config").And.Contain("Warning: the --keep mask 'None/**'"));
        Assert.That(directory.Files(), Is.EqualTo(new[] { "Samples/one.xslt", "app.config" }));
    }

    private static (int ExitCode, string Output, string Error) Run(params string[] args)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var exitCode = CommandLine.Run(args, output, error);
        return (exitCode, output.ToString(), error.ToString());
    }
}

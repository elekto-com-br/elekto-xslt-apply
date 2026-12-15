// Copyright (c) 2012-2026 Elekto Produtos Financeiros. Licensed under the MIT License.
// See the LICENSE file for the full license text.

using System.Text;

namespace Elekto.XsltApply.Tests;

/// <summary>
/// A run over a directory tree: which files are transformed, which .xslt files are deleted, and what the tool reports.
/// </summary>
[TestFixture]
public class XsltApplierTests
{
    private TempDirectory _directory = null!;
    private StringWriter _output = null!;

    [SetUp]
    public void SetUp()
    {
        _directory = new TempDirectory();
        _output = new StringWriter { NewLine = "\n" };
    }

    [TearDown]
    public void TearDown()
    {
        _output.Dispose();
        _directory.Dispose();
    }

    [Test]
    public void AppliesOnlyTheTransformsOfTheConfigurationAsked()
    {
        _directory.Write("app.config", Samples.ConfigWithBlankLines);
        _directory.Write("app.config.Test.xslt", Samples.IdentityRemoving("b"));
        _directory.Write("app.config.Other.xslt", Samples.IdentityRemoving("a", "c"));

        Run("Test", deleteXslt: false);

        var (hasByteOrderMark, text) = Samples.ReadOutput(_directory.PathOf("app.config"));
        Assert.That(hasByteOrderMark, Is.False, "The file had no byte order mark.");
        Assert.That(text, Is.EqualTo(Samples.ConfigWithBlankLinesWithoutB));
        Assert.That(Lines(), Is.EqualTo(new[] { "Transformed: app.config" }));
    }

    [Test]
    public void AFileWithAByteOrderMark_KeepsIt()
    {
        _directory.Write("app.config", Samples.ConfigWithBlankLines, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
        _directory.Write("app.config.Test.xslt", Samples.IdentityRemoving("b"));

        Run("Test", deleteXslt: false);

        var (hasByteOrderMark, text) = Samples.ReadOutput(_directory.PathOf("app.config"));
        Assert.That(hasByteOrderMark, Is.True, "The file had a byte order mark.");
        Assert.That(text, Is.EqualTo(Samples.ConfigWithBlankLinesWithoutB));
    }

    /// <remarks>
    /// UTF-32 LE comes in too because its byte order mark starts with that of UTF-16 LE.
    /// </remarks>
    [TestCase("utf-16")]
    [TestCase("utf-16BE")]
    [TestCase("utf-32")]
    [TestCase("utf-32BE")]
    public void AFileInUtf16OrUtf32_StaysInItsEncoding(string name)
    {
        var encoding = Encoding.GetEncoding(name);
        var declaration = $"<?xml version=\"1.0\" encoding=\"{encoding.WebName}\"?>\r\n";
        _directory.Write("app.config",
            declaration + "<configuration>\r\n  <a x=\"ação\" />\r\n  <b />\r\n</configuration>\r\n", encoding);
        _directory.Write("app.config.Test.xslt", Samples.IdentityRemoving("b"));

        Run("Test", deleteXslt: false);

        var expected = encoding.GetPreamble().Concat(encoding.GetBytes(
            declaration + "<configuration>\r\n  <a x=\"ação\" />\r\n</configuration>\r\n"));
        Assert.That(File.ReadAllBytes(_directory.PathOf("app.config")), Is.EqualTo(expected));
    }

    [Test]
    public void AFileNotInUtf8_StopsTheRun_AndIsLeftAsItWas()
    {
        var file = _directory.Write("app.config",
            "<?xml version=\"1.0\" encoding=\"iso-8859-1\"?>\r\n<configuration>\r\n  <a x=\"ação\" />\r\n</configuration>\r\n",
            Encoding.Latin1);
        var original = File.ReadAllBytes(file);
        _directory.Write("app.config.Test.xslt", Samples.IdentityRemoving());

        Assert.That(() => Run("Test", deleteXslt: true),
            Throws.TypeOf<ApplicationException>().With.Message.Contains("is not valid utf-8"));
        Assert.That(File.ReadAllBytes(file), Is.EqualTo(original));
        Assert.That(_directory.Files(), Is.EqualTo(new[] { "app.config", "app.config.Test.xslt" }));
    }

    [Test]
    public void SearchesEverySubdirectory_OfEveryDirectoryGiven()
    {
        using var other = new TempDirectory();
        _directory.Write("deep/er/app.config", Samples.ConfigWithBlankLines);
        _directory.Write("deep/er/app.config.Test.xslt", Samples.IdentityRemoving("b"));
        other.Write("web.config", Samples.ConfigWithBlankLines);
        other.Write("web.config.Test.xslt", Samples.IdentityRemoving("b"));

        new XsltApplier(_output).Run(new Options("Test", false, [_directory.Root, other.Root], [], dryRun: false));

        Assert.That(Samples.ReadOutput(_directory.PathOf("deep/er/app.config")).Text, Is.EqualTo(Samples.ConfigWithBlankLinesWithoutB));
        Assert.That(Samples.ReadOutput(other.PathOf("web.config")).Text, Is.EqualTo(Samples.ConfigWithBlankLinesWithoutB));
        Assert.That(Lines(), Is.EqualTo(new[] { "Transformed: deep/er/app.config", "Transformed: web.config" }));
    }

    [Test]
    public void ATransformWithoutItsFile_IsSkipped()
    {
        _directory.Write("missing.config.Test.xslt", Samples.IdentityRemoving("b"));

        Run("Test", deleteXslt: false);

        Assert.That(_directory.Files(), Is.EqualTo(new[] { "missing.config.Test.xslt" }));
        Assert.That(Lines(), Is.Empty);
    }

    [Test]
    public void Deleting_RemovesEveryXslt_OfEveryConfiguration_ButThoseKept()
    {
        _directory.Write("app.config", Samples.ConfigWithBlankLines);
        _directory.Write("app.config.Test.xslt", Samples.IdentityRemoving("b"));
        _directory.Write("app.config.Other.xslt", Samples.IdentityRemoving("a"));
        _directory.Write("tools/report.xslt", Samples.IdentityRemoving());
        _directory.Write("Samples/one.xslt", Samples.IdentityRemoving());
        _directory.Write("Samples/more/two.xslt", Samples.IdentityRemoving());
        _directory.Write("tests/Fixture.xslt", Samples.IdentityRemoving());

        Run("Test", deleteXslt: true, "Samples/**", "**/Fixture.xslt");

        Assert.That(_directory.Files(), Is.EqualTo(new[]
        {
            "Samples/more/two.xslt", "Samples/one.xslt", "app.config", "tests/Fixture.xslt"
        }));
        Assert.That(Lines(), Is.EqualTo(new[]
        {
            "Transformed: app.config",
            "Kept: Samples/more/two.xslt",
            "Kept: Samples/one.xslt",
            "Kept: tests/Fixture.xslt",
            "Deleted 3 .xslt file(s)."
        }));
    }

    [Test]
    public void NotDeleting_KeepsEveryXslt_AndReportsNoDeletion()
    {
        _directory.Write("app.config", Samples.ConfigWithBlankLines);
        _directory.Write("app.config.Test.xslt", Samples.IdentityRemoving("b"));
        _directory.Write("tools/report.xslt", Samples.IdentityRemoving());

        Run("Test", deleteXslt: false, "nothing/**");

        Assert.That(_directory.Files(), Is.EqualTo(new[] { "app.config", "app.config.Test.xslt", "tools/report.xslt" }));
        Assert.That(Lines(), Is.EqualTo(new[] { "Transformed: app.config" }));
    }

    [Test]
    public void AMaskThatMatchesNothing_IsAWarning_NotAnError()
    {
        _directory.Write("Samples/one.xslt", Samples.IdentityRemoving());

        Run("Test", deleteXslt: true, "Samples/**", "Sampels/**");

        Assert.That(Lines(), Is.EqualTo(new[]
        {
            "Kept: Samples/one.xslt",
            "Deleted 0 .xslt file(s).",
            "Warning: the --keep mask 'Sampels/**' matched no .xslt file."
        }));
    }

    [Test]
    public void ADryRun_ChangesNothing_AndReportsWhatItWouldDo()
    {
        _directory.Write("app.config", Samples.ConfigWithBlankLines);
        _directory.Write("app.config.Test.xslt", Samples.IdentityRemoving("b"));
        _directory.Write("Samples/one.xslt", Samples.IdentityRemoving());

        new XsltApplier(_output).Run(new Options("Test", true, [_directory.Root], [new KeepMask("Samples/**")], dryRun: true));

        Assert.That(_directory.Files(), Is.EqualTo(new[] { "Samples/one.xslt", "app.config", "app.config.Test.xslt" }));
        Assert.That(File.ReadAllText(_directory.PathOf("app.config")), Is.EqualTo(Samples.ConfigWithBlankLines));
        Assert.That(Lines(), Is.EqualTo(new[]
        {
            "Would transform: app.config",
            "Kept: Samples/one.xslt",
            "Would delete: app.config.Test.xslt",
            "Would delete 1 .xslt file(s)."
        }));
    }

    [Test]
    public void AFailedTransform_StopsTheRun_BeforeAnyDeletion()
    {
        _directory.Write("a.config", "<configuration />");
        _directory.Write("a.config.Test.xslt", "<not-a-stylesheet />");
        _directory.Write("b.config", "<configuration />");
        _directory.Write("b.config.Test.xslt", Samples.IdentityRemoving());

        Assert.That(() => Run("Test", deleteXslt: true),
            Throws.TypeOf<ApplicationException>().With.Message.Contains(_directory.PathOf("a.config")));
        Assert.That(_directory.Files(), Is.EqualTo(new[] { "a.config", "a.config.Test.xslt", "b.config", "b.config.Test.xslt" }));
    }

    private void Run(string configuration, bool deleteXslt, params string[] keepMasks) =>
        new XsltApplier(_output).Run(new Options(configuration, deleteXslt, [_directory.Root],
            keepMasks.Select(m => new KeepMask(m)).ToList(), dryRun: false));

    private string[] Lines() =>
        _output.ToString().Split('\n', StringSplitOptions.RemoveEmptyEntries);
}

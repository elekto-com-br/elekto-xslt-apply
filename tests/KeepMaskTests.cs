// Copyright (c) 2012-2026 Elekto Produtos Financeiros. Licensed under the MIT License.
// See the LICENSE file for the full license text.

namespace Elekto.XsltApply.Tests;

/// <summary>
/// The syntax of the --keep masks, against paths relative to the directory searched.
/// </summary>
[TestFixture]
public class KeepMaskTests
{
    [TestCase("Samples/**", "Samples/a.xslt", true)]
    [TestCase("Samples/**", "Samples/deep/er/a.xslt", true)]
    [TestCase("Samples/**", "Other/a.xslt", false)]
    [TestCase("Samples/**", "Other/Samples/a.xslt", false)]
    [TestCase("**/Fixture.xslt", "Fixture.xslt", true)]
    [TestCase("**/Fixture.xslt", "a/b/Fixture.xslt", true)]
    [TestCase("**/Fixture.xslt", "a/b/OtherFixture.xslt", false)]
    [TestCase("**/*.xslt", "a/b/c.xslt", true)]
    [TestCase("*.xslt", "c.xslt", true)]
    [TestCase("*.xslt", "a/c.xslt", false)]
    [TestCase("Samples/*/a.xslt", "Samples/x/a.xslt", true)]
    [TestCase("Samples/*/a.xslt", "Samples/x/y/a.xslt", false)]
    [TestCase("a?.xslt", "ab.xslt", true)]
    [TestCase("a?.xslt", "a/.xslt", false)]
    [TestCase("a?.xslt", "abc.xslt", false)]
    public void Wildcards(string mask, string path, bool expected) =>
        Assert.That(new KeepMask(mask).IsMatch(path), Is.EqualTo(expected));

    [TestCase(@"Samples\**", "Samples/a.xslt")]
    [TestCase("/Samples/**", "Samples/a.xslt")]
    [TestCase("SAMPLES/**", "samples/A.XSLT")]
    public void BackslashesLeadingSlashAndCaseDoNotMatter(string mask, string path) =>
        Assert.That(new KeepMask(mask).IsMatch(path), Is.True);

    [TestCase("a+b.xslt", "a+b.xslt", true)]
    [TestCase("a+b.xslt", "aab.xslt", false)]
    [TestCase("(x).xslt", "(x).xslt", true)]
    [TestCase("a.xslt", "abxslt", false)]
    public void OtherCharactersAreLiteral(string mask, string path, bool expected) =>
        Assert.That(new KeepMask(mask).IsMatch(path), Is.EqualTo(expected));

    [Test]
    public void TheWholePathMustMatch() =>
        Assert.That(new KeepMask("a.xslt").IsMatch("folder/a.xslt"), Is.False);
}

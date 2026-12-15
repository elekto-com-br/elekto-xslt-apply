// Copyright (c) 2012-2026 Elekto Produtos Financeiros. Licensed under the MIT License.
// See the LICENSE file for the full license text.

namespace Elekto.XsltApply.Tests;

/// <summary>
/// One transform applied to one file: the blank lines kept, the formatting written, and the my:replaceWith extension.
/// </summary>
[TestFixture]
public class TransformerTests
{
    private TempDirectory _directory = null!;

    [SetUp]
    public void SetUp() => _directory = new TempDirectory();

    [TearDown]
    public void TearDown() => _directory.Dispose();

    [Test]
    public void KeepsBlankLines_ButNeverTwoInARow_NorOneBeforeAClosingTag()
    {
        var file = _directory.Write("app.config", Samples.ConfigWithBlankLines);
        var xslt = _directory.Write("app.config.Test.xslt", Samples.IdentityRemoving("b"));

        Assert.That(Transformer.Apply(file, xslt).Text, Is.EqualTo(Samples.ConfigWithBlankLinesWithoutB));
    }

    [Test]
    public void IndentsByTwoSpaces_WhateverTheFileUsed()
    {
        var file = _directory.Write("plain.xml", "<settings>\n<keep/>\n    <drop />\n\n</settings>");
        var xslt = _directory.Write("plain.xml.Test.xslt", Samples.IdentityRemoving("drop"));

        Assert.That(Transformer.Apply(file, xslt).Text, Is.EqualTo(
            "<settings>\n" +
            "  <keep />\n" +
            "</settings>"));
    }

    [TestCase("\r\n")]
    [TestCase("\n")]
    public void BreaksLinesAsTheFileDid(string newLine)
    {
        var file = _directory.Write("a.config", $"<configuration>{newLine}  <a />{newLine}  <b />{newLine}</configuration>");
        var xslt = _directory.Write("a.config.Test.xslt", Samples.IdentityRemoving("b"));

        Assert.That(Transformer.Apply(file, xslt).Text, Is.EqualTo($"<configuration>{newLine}  <a />{newLine}</configuration>"));
    }

    [Test]
    public void AFileOfASingleLine_IsBrokenWithCrlf()
    {
        var file = _directory.Write("a.config", "<configuration><a /><b /></configuration>");
        var xslt = _directory.Write("a.config.Test.xslt", Samples.IdentityRemoving("b"));

        Assert.That(Transformer.Apply(file, xslt).Text, Is.EqualTo("<configuration>\r\n  <a />\r\n</configuration>"));
    }

    [TestCase("\r\n")]
    [TestCase("\n")]
    [TestCase("")]
    public void EndsWithALineBreak_OnlyIfTheFileDid(string end)
    {
        var file = _directory.Write("a.config", "<configuration>\r\n  <a />\r\n</configuration>" + end);
        var xslt = _directory.Write("a.config.Test.xslt", Samples.IdentityRemoving());

        Assert.That(Transformer.Apply(file, xslt).Text,
            Is.EqualTo("<configuration>\r\n  <a />\r\n</configuration>" + (end == "" ? "" : "\r\n")));
    }

    [TestCase("<?xml version=\"1.0\"?>\r\n", "<?xml version=\"1.0\" encoding=\"utf-8\"?>\r\n")]
    [TestCase("<?xml version=\"1.0\" encoding=\"UTF-8\"?>\r\n", "<?xml version=\"1.0\" encoding=\"utf-8\"?>\r\n")]
    [TestCase("", "")]
    public void WritesTheDeclaration_OnlyIfTheFileHadOne(string declaration, string expectedDeclaration)
    {
        var file = _directory.Write("a.config", declaration + "<configuration>\r\n  <a />\r\n</configuration>");
        var xslt = _directory.Write("a.config.Test.xslt", Samples.IdentityRemoving());

        Assert.That(Transformer.Apply(file, xslt).Text,
            Is.EqualTo(expectedDeclaration + "<configuration>\r\n  <a />\r\n</configuration>"));
    }

    [Test]
    public void ReplaceInsertsTheGroupItNames_WithItsParameters()
    {
        var file = _directory.Write("web.config", """
            <configuration>
              <appSettings>
                <add key="Old" value="1" />
              </appSettings>
            </configuration>
            """.ReplaceLineEndings("\r\n"));
        var xslt = _directory.Write("web.config.Test.xslt", """
            <xsl:stylesheet version="1.0" xmlns:xsl="http://www.w3.org/1999/XSL/Transform"
                            xmlns:my="http://elekto.com.br/XmlTransform" exclude-result-prefixes="my">
              <my:replaceWith name="setting">
                <add key="$Param1" value="$Param2" />
              </my:replaceWith>
              <xsl:template match="@*|node()"><xsl:copy><xsl:apply-templates select="@*|node()"/></xsl:copy></xsl:template>
              <xsl:template match="appSettings">
                <appSettings>
                  <my:replace replaceWithName="setting" Param1="Url" Param2="https://example.com" />
                  <my:replace replaceWithName="setting" param1="Timeout" PARAM2="30" />
                </appSettings>
              </xsl:template>
            </xsl:stylesheet>
            """);

        Assert.That(Transformer.Apply(file, xslt).Text, Is.EqualTo(
            "<configuration>\r\n" +
            "  <appSettings>\r\n" +
            "    <add key=\"Url\" value=\"https://example.com\" />\r\n" +
            "    <add key=\"Timeout\" value=\"30\" />\r\n" +
            "  </appSettings>\r\n" +
            "</configuration>"));
    }

    [Test]
    public void AGroupOfSeveralNodes_IsInsertedInItsOrder()
    {
        var file = _directory.Write("a.config", "<configuration><here /></configuration>");
        var xslt = _directory.Write("a.config.Test.xslt", """
            <xsl:stylesheet version="1.0" xmlns:xsl="http://www.w3.org/1999/XSL/Transform"
                            xmlns:my="http://elekto.com.br/XmlTransform" exclude-result-prefixes="my">
              <my:replaceWith name="three"><first /><second /><third /></my:replaceWith>
              <xsl:template match="@*|node()"><xsl:copy><xsl:apply-templates select="@*|node()"/></xsl:copy></xsl:template>
              <xsl:template match="here"><my:replace replaceWithName="three" /></xsl:template>
            </xsl:stylesheet>
            """);

        Assert.That(Transformer.Apply(file, xslt).Text, Is.EqualTo(
            "<configuration>\r\n" +
            "  <first />\r\n" +
            "  <second />\r\n" +
            "  <third />\r\n" +
            "</configuration>"));
    }

    [Test]
    public void ReplaceWithWithoutName_Fails()
    {
        var file = _directory.Write("a.config", "<configuration />");
        var xslt = _directory.Write("a.config.Test.xslt", """
            <xsl:stylesheet version="1.0" xmlns:xsl="http://www.w3.org/1999/XSL/Transform" xmlns:my="http://elekto.com.br/XmlTransform">
              <my:replaceWith><x /></my:replaceWith>
            </xsl:stylesheet>
            """);

        Assert.That(() => Transformer.Apply(file, xslt),
            Throws.TypeOf<ApplicationException>().With.Message.Contains("'name' attribute"));
    }

    [Test]
    public void ReplaceWithoutReplaceWithName_Fails()
    {
        var file = _directory.Write("a.config", "<configuration />");
        var xslt = _directory.Write("a.config.Test.xslt", """
            <xsl:stylesheet version="1.0" xmlns:xsl="http://www.w3.org/1999/XSL/Transform" xmlns:my="http://elekto.com.br/XmlTransform">
              <xsl:template match="/"><r><my:replace /></r></xsl:template>
            </xsl:stylesheet>
            """);

        Assert.That(() => Transformer.Apply(file, xslt),
            Throws.TypeOf<ApplicationException>().With.Message.Contains("'replaceWithName' attribute"));
    }

    [Test]
    public void ReplaceNamingAnUndefinedGroup_Fails()
    {
        var file = _directory.Write("a.config", "<configuration />");
        var xslt = _directory.Write("a.config.Test.xslt", """
            <xsl:stylesheet version="1.0" xmlns:xsl="http://www.w3.org/1999/XSL/Transform" xmlns:my="http://elekto.com.br/XmlTransform">
              <xsl:template match="/"><r><my:replace replaceWithName="missing" /></r></xsl:template>
            </xsl:stylesheet>
            """);

        Assert.That(() => Transformer.Apply(file, xslt),
            Throws.TypeOf<ApplicationException>().With.Message.Contains("'missing'"));
    }

    /// <remarks>
    /// Modern .NET does not compile embedded scripts at all, whatever the settings; the tool also loads every transform with
    /// scripts disabled.
    /// </remarks>
    [Test]
    public void AScriptInTheTransform_IsRefused()
    {
        var file = _directory.Write("a.config", "<configuration />");
        var xslt = _directory.Write("a.config.Test.xslt", """
            <xsl:stylesheet version="1.0" xmlns:xsl="http://www.w3.org/1999/XSL/Transform"
                            xmlns:msxsl="urn:schemas-microsoft-com:xslt" xmlns:user="urn:user">
              <msxsl:script language="C#" implements-prefix="user">public string Hello() { return "hi"; }</msxsl:script>
              <xsl:template match="/"><r><xsl:value-of select="user:Hello()" /></r></xsl:template>
            </xsl:stylesheet>
            """);

        Assert.That(() => Transformer.Apply(file, xslt), Throws.Exception);
    }

    [TestCase("include")]
    [TestCase("import")]
    public void IncludingAnotherStylesheet_IsRefused(string element)
    {
        _directory.Write("other.xsl", """
            <xsl:stylesheet version="1.0" xmlns:xsl="http://www.w3.org/1999/XSL/Transform">
              <xsl:template match="configuration"><included /></xsl:template>
            </xsl:stylesheet>
            """);
        var file = _directory.Write("a.config", "<configuration />");
        var xslt = _directory.Write("a.config.Test.xslt", $"""
            <xsl:stylesheet version="1.0" xmlns:xsl="http://www.w3.org/1999/XSL/Transform">
              <xsl:{element} href="other.xsl" />
            </xsl:stylesheet>
            """);

        Assert.That(() => Transformer.Apply(file, xslt), Throws.Exception);
    }

    /// <remarks>
    /// Refused twice: the function is disabled when the transform is loaded, and no resolver is given when it runs.
    /// </remarks>
    [Test]
    public void TheDocumentFunction_IsRefused()
    {
        _directory.Write("secret.xml", "<secret>value</secret>");
        var file = _directory.Write("a.config", "<configuration />");
        var xslt = _directory.Write("a.config.Test.xslt", """
            <xsl:stylesheet version="1.0" xmlns:xsl="http://www.w3.org/1999/XSL/Transform">
              <xsl:template match="/"><r><xsl:value-of select="document('secret.xml')/secret" /></r></xsl:template>
            </xsl:stylesheet>
            """);

        Assert.That(() => Transformer.Apply(file, xslt), Throws.Exception);
    }
}

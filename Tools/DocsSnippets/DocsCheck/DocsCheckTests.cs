using System;
using System.IO;
using NUnit.Framework;
using PubNub.Unity.DocsSnippets.Support;
using DocsChecker = PubNub.Unity.DocsSnippets.Support.DocsCheck;

namespace PubNub.Unity.DocsSnippets.DocsCheck;

/// <summary>
/// The docs check. It needs a docs checkout in DOCS_CHECK_ROOT (docs/sdks/unity.md and docs/sdks/unity/),
/// so it is not an offline test. DOCS_CHECK_REPORT_ONLY=1 prints the report without failing.
/// </summary>
[TestFixture]
public sealed class DocsCheckTests
{
    /// <summary>Every Unity embed of the docs is covered, and every ref is refs/heads/master.</summary>
    [Test]
    public void EveryCSharpEmbedIsCoveredAndOnMaster()
    {
        var docsRoot = System.Environment.GetEnvironmentVariable("DOCS_CHECK_ROOT");
        if (string.IsNullOrWhiteSpace(docsRoot))
        {
            Assert.Fail("DOCS_CHECK_ROOT is not set. Run docs-snippets.sh docs-check <docs repo> [--ref <git ref>] to set it.");
        }

        if (!File.Exists(Path.Combine(docsRoot!, "docs", "sdks", "unity.md")))
        {
            Assert.Fail($"DOCS_CHECK_ROOT has no docs/sdks/unity.md: {docsRoot}");
        }

        var report = DocsChecker.Run(docsRoot!, Equivalence.RepoRoot(), Equivalence.ProjectFolder());
        TestContext.Progress.WriteLine(DocsChecker.Format(report));

        var notCovered = 0;
        var refs = 0;
        foreach (var line in report.Problems)
        {
            if (line.Status == "NOT COVERED")
            {
                notCovered++;
            }
            else if (line.Status == "REF")
            {
                refs++;
            }
        }

        var reportOnly = System.Environment.GetEnvironmentVariable("DOCS_CHECK_REPORT_ONLY") == "1";
        if ((notCovered > 0 || refs > 0) && !reportOnly)
        {
            Assert.Fail($"docs check: {notCovered} NOT COVERED and {refs} REF (see the report above). "
                + "Set DOCS_CHECK_REPORT_ONLY=1 to report without failing.");
        }
    }
}

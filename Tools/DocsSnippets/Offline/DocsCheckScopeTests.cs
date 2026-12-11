using System;
using System.IO;
using System.Text;
using NUnit.Framework;
using PubNub.Unity.DocsSnippets.Support;
using DocsChecker = PubNub.Unity.DocsSnippets.Support.DocsCheck;

namespace PubNub.Unity.DocsSnippets.Offline;

/// <summary>
/// The docs check's page scope on a temporary docs tree. The check reads the pages under docs/ and not only the Unity
/// pages, and it counts a tag only when its url points at pubnub/unity.
/// </summary>
[TestFixture]
public sealed class DocsCheckScopeTests
{
    private const string SamplePath = "PubNubUnity/Assets/DocsSnippets/Samples/Area/Shared.cs";
    private const string SampleText = "namespace Sample;\n// snippet.a\nvar value = 1;\n// snippet.end\n";
    private const string PartialPage = "docs/partials/sdks/unity/_embed.md";
    private const string OtherPage = "docs/pub-sub/embed.mdx";

    /// <summary>A tag on a page outside docs/sdks/unity is checked, and a tag of pubnub/unity-chat is not counted.</summary>
    [Test]
    public void PageOutsideSdksUnityIsCheckedAndOtherRepositoriesAreNot()
    {
        using var fixture = new TempDocs();
        fixture.WriteDocsPage(PartialPage, Tag("https://raw.githubusercontent.com/pubnub/unity/refs/heads/master/" + SamplePath, "a"));
        fixture.WriteDocsPage(OtherPage, Tag("https://raw.githubusercontent.com/pubnub/unity-chat/refs/heads/master/" + SamplePath, "a"));
        fixture.WriteRepoFile(SamplePath, SampleText);

        var report = fixture.Run();

        Assert.That(report.Pages, Is.EqualTo(2), DocsChecker.Format(report));
        Assert.That(report.Tags, Is.EqualTo(1), DocsChecker.Format(report));
        Assert.That(report.OtherUrlTags, Is.EqualTo(1), DocsChecker.Format(report));
        Assert.That(report.Counts["live"], Is.EqualTo(1), DocsChecker.Format(report));
        Assert.That(report.Problems, Is.Empty, DocsChecker.Format(report));
    }

    /// <summary>An uncovered id on a page outside docs/sdks/unity is reported at that page.</summary>
    [Test]
    public void UncoveredIdOnPageOutsideSdksUnityIsReported()
    {
        using var fixture = new TempDocs();
        fixture.WriteDocsPage(PartialPage, Tag("https://raw.githubusercontent.com/pubnub/unity/refs/heads/master/" + SamplePath, "b"));
        fixture.WriteRepoFile(SamplePath, SampleText);

        var report = fixture.Run();

        Assert.That(report.Counts["NOT COVERED"], Is.EqualTo(1), DocsChecker.Format(report));
        Assert.That(report.Problems[0].Location, Is.EqualTo(PartialPage + ":1"), DocsChecker.Format(report));
    }

    private static string Tag(string url, string id)
    {
        return "<EmbeddedCode url={'" + url + "'} language={'csharp'} snippets={['" + id + "']} showLineNumbers={true} />\n";
    }

    /// <summary>A temporary docs root, project folder and repository. The coverage lists only the id "a" of the sample.</summary>
    private sealed class TempDocs : IDisposable
    {
        private readonly string root;
        private readonly string repoRoot;
        private readonly string projectFolder;

        public TempDocs()
        {
            root = Path.Combine(Path.GetTempPath(), "docs-check-scope-" + Guid.NewGuid().ToString("N"));
            repoRoot = Path.Combine(root, "repo");
            projectFolder = Path.Combine(root, "project");
            Directory.CreateDirectory(repoRoot);
            Directory.CreateDirectory(projectFolder);

            WriteText(Path.Combine(projectFolder, "coverage.json"),
                "{ \"snippets\": [ { \"path\": \"" + SamplePath + "\", \"id\": \"a\", \"mode\": \"live\" } ], \"files\": [] }");
            WriteText(Path.Combine(projectFolder, "snippet-exceptions.json"), "{ \"exceptions\": [] }");
            WriteText(Path.Combine(projectFolder, "repoint.json"), "{ \"entries\": [], \"wholeFiles\": [] }");
        }

        /// <summary>Writes a page under the docs folder of the temporary docs root.</summary>
        public void WriteDocsPage(string docsPath, string text)
        {
            WriteText(Path.Combine(root, docsPath.Replace('/', Path.DirectorySeparatorChar)), text);
        }

        /// <summary>Writes a file into the temporary repository working tree.</summary>
        public void WriteRepoFile(string repoPath, string text)
        {
            WriteText(Path.Combine(repoRoot, repoPath.Replace('/', Path.DirectorySeparatorChar)), text);
        }

        /// <summary>Runs the docs check on the temporary folders.</summary>
        public DocsCheckReport Run()
        {
            return DocsChecker.Run(root, repoRoot, projectFolder);
        }

        public void Dispose()
        {
            if (Directory.Exists(root))
            {
                Directory.Delete(root, recursive: true);
            }
        }

        private static void WriteText(string path, string text)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, text, new UTF8Encoding(false));
        }
    }
}

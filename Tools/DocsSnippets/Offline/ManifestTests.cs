using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using NUnit.Framework;
using PubNub.Unity.DocsSnippets.Support;

namespace PubNub.Unity.DocsSnippets.Offline;

/// <summary>
/// The coverage manifest. ManifestIsCurrent compares coverage.json with the scan. With LIVE_MANIFEST_WRITE=1 it writes
/// the file instead, which is what docs-snippets.sh manifest does. The other tests check the role and mode rules on a
/// temporary tree and the shape of snippet-exceptions.json.
/// </summary>
[TestFixture]
public class ManifestTests
{
    [Test]
    public void ManifestIsCurrent()
    {
        var root = Equivalence.RepoRoot();
        Assert.That(root, Is.Not.Null, "the repository root holding PubNubUnity/Assets/PubNub/package.json was not found");

        var generated = Manifest.Build(root!);
        var path = Path.Combine(SnippetScan.ToolsDir(root!), Manifest.CoverageFile);
        if (string.Equals(System.Environment.GetEnvironmentVariable("LIVE_MANIFEST_WRITE"), "1", StringComparison.Ordinal))
        {
            File.WriteAllText(path, generated, new System.Text.UTF8Encoding(false));
            TestContext.Progress.WriteLine("wrote " + Manifest.CoverageFile);
            return;
        }

        var committed = File.Exists(path) ? File.ReadAllText(path) : "";
        // A CRLF copy differs from the generated LF text in every line, so name the cause instead of "stale".
        Assert.That(committed.Contains('\r'), Is.False,
            "coverage.json has CRLF line endings. The docs fetch LF, so check out Tools/DocsSnippets again with the .gitattributes of this repository.");
        Assert.That(StripOneNewline(committed), Is.EqualTo(StripOneNewline(generated)),
            "coverage.json is stale. Run: docs-snippets.sh manifest");
    }

    [Test]
    public void ManifestTakesRoleModeAndGroupFromTheScan()
    {
        var root = NewTempRoot();
        try
        {
            var dir = Path.Combine(SnippetScan.SourceDir(root), "Live", "Manifest");
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "RoleDocsTests.cs"), RoleFixture);
            File.WriteAllText(Path.Combine(dir, "SkippedDocsTests.cs"), ExceptionFixture);
            var projectDir = SnippetScan.ToolsDir(root);
            File.WriteAllText(Path.Combine(projectDir, Manifest.GroupsFile),
                """{ "groups": [ { "name": "messaging", "roles": ["open", "pam"], "classes": ["PubNub.Unity.DocsSnippets.Live.Manifest.RoleDocsTests"] } ] }""");
            File.WriteAllText(Path.Combine(projectDir, Manifest.ExceptionsFile),
                """{ "exceptions": [ { "path": "PubNubUnity/Assets/DocsSnippets/Live/Manifest/SkippedDocsTests.cs", "ids": ["skipped_region"], "reason": "fixture" } ] }""");

            var json = Manifest.Build(root);
            using var document = JsonDocument.Parse(json);
            var snippets = document.RootElement.GetProperty("snippets").EnumerateArray().ToList();
            Assert.That(snippets.Count, Is.EqualTo(2));

            var role = snippets.Single(item => item.GetProperty("id").GetString() == "role_region");
            Assert.That(role.GetProperty("role").GetString(), Is.EqualTo("pam"), "the first role of the test method wins");
            Assert.That(role.GetProperty("group").GetString(), Is.EqualTo("messaging"));
            Assert.That(role.GetProperty("class").GetString(),
                Is.EqualTo("PubNub.Unity.DocsSnippets.Live.Manifest.RoleDocsTests"));
            Assert.That(role.GetProperty("test").GetString(),
                Is.EqualTo("PubNub.Unity.DocsSnippets.Live.Manifest.RoleDocsTests.RoleRegion"));
            Assert.That(role.GetProperty("mode").GetString(), Is.EqualTo("live"));

            var skipped = snippets.Single(item => item.GetProperty("id").GetString() == "skipped_region");
            Assert.That(skipped.GetProperty("mode").GetString(), Is.EqualTo("exception"), "the exception wins");
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    [Test]
    public void ManifestWritesCompileOnlyForAMethodRegion()
    {
        var root = NewTempRoot();
        try
        {
            var dir = Path.Combine(SnippetScan.SourceDir(root), "Live", "Manifest");
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "CompileOnlyDocsTests.cs"), CompileOnlyFixture);

            var json = Manifest.Build(root);
            using var document = JsonDocument.Parse(json);
            var region = document.RootElement.GetProperty("snippets").EnumerateArray()
                .Single(item => item.GetProperty("id").GetString() == "helper_region");
            Assert.That(region.GetProperty("mode").GetString(), Is.EqualTo("compile-only"),
                "a region in a method without [Test] with a compile-only comment is compile-only");
            Assert.That(region.GetProperty("test").GetString(), Is.EqualTo(""),
                "a compile-only region names no test method");
            Assert.That(region.GetProperty("class").GetString(),
                Is.EqualTo("PubNub.Unity.DocsSnippets.Live.Manifest.CompileOnlyDocsTests"));
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    [Test]
    public void ExceptionsFileHasTheShape()
    {
        var root = Equivalence.RepoRoot();
        Assert.That(root, Is.Not.Null, "the repository root holding PubNubUnity/Assets/PubNub/package.json was not found");

        var path = Path.Combine(SnippetScan.ToolsDir(root!), Manifest.ExceptionsFile);
        Assert.That(File.Exists(path), Is.True, "snippet-exceptions.json is missing");
        using var document = JsonDocument.Parse(File.ReadAllText(path));
        var items = document.RootElement.GetProperty("exceptions").EnumerateArray().ToList();
        foreach (var item in items)
        {
            var entryPath = item.TryGetProperty("path", out var pathValue) ? pathValue.GetString() : null;
            var reason = item.TryGetProperty("reason", out var reasonValue) ? reasonValue.GetString() : null;
            Assert.That(entryPath, Is.Not.Null.And.Not.Empty, "an exception has no path");
            Assert.That(reason, Is.Not.Null.And.Not.Empty, $"the exception for {entryPath} has no reason");
        }
    }

    private static string StripOneNewline(string text) =>
        text.EndsWith("\n", StringComparison.Ordinal) ? text.Substring(0, text.Length - 1) : text;

    private static string NewTempRoot()
    {
        var root = Path.Combine(Path.GetTempPath(), "docs-manifest-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        Directory.CreateDirectory(SnippetScan.SourceDir(root));
        Directory.CreateDirectory(SnippetScan.ToolsDir(root));
        return root;
    }

    private const string RoleFixture = """
        namespace PubNub.Unity.DocsSnippets.Live.Manifest;

        public sealed class RoleDocsTests
        {
            [UnityTest]
            public IEnumerator RoleRegion()
            {
                var recorder = DocsClients.Recording(Role.Pam, "user");
                // snippet.role_region
                var a = 1;
                // snippet.end
                Assertions.NoError(a, "after");
                var other = Role.Open;
            }
        }
        """;

    private const string ExceptionFixture = """
        namespace PubNub.Unity.DocsSnippets.Live.Manifest;

        public sealed class SkippedDocsTests
        {
            [Test]
            public async Task SkippedRegion()
            {
                // snippet.skipped_region
                var a = 1;
                // snippet.end
                Assertions.NoError(a, "after");
            }
        }
        """;

    private const string CompileOnlyFixture = """
        namespace PubNub.Unity.DocsSnippets.Live.Manifest;

        public sealed class CompileOnlyDocsTests
        {
            public void HelperRegion()
            {
                // snippet.helper_region
                var a = 1;
                // snippet.end
                // lint: compile-only fixture helper that no test of its own runs
            }

            [Test]
            public void NoRegion()
            {
            }
        }
        """;
}

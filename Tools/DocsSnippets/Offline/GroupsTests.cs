using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using PubNub.Unity.DocsSnippets.Support;

namespace PubNub.Unity.DocsSnippets.Offline;

/// <summary>
/// The groups check. RealTreeGroupsAreConsistent checks groups.json against the test classes under Live. The other
/// tests feed the check in-memory data, one failure each.
/// </summary>
[TestFixture]
public class GroupsTests
{
    private static readonly GroupDef Messaging = new("messaging", new[] { "open" },
        new[] { "NS.PublishDocsTests" });

    private static readonly GroupDef Datasync = new("datasync", new[] { "datasync" },
        new[] { "NS.DataSyncDocsTests" });

    [Test]
    public void RealTreeGroupsAreConsistent()
    {
        var root = Equivalence.RepoRoot();
        Assert.That(root, Is.Not.Null, "the repository root holding PubNubUnity/Assets/PubNub/package.json was not found");

        var projectDir = SnippetScan.ToolsDir(root!);
        var groupsPath = Path.Combine(projectDir, Manifest.GroupsFile);
        Assert.That(File.Exists(groupsPath), Is.True, "groups.json is missing");
        var groups = GroupsCheck.ReadGroups(File.ReadAllText(groupsPath));
        var classes = SnippetScan.Scan(root!).TestClasses;

        var problems = GroupsCheck.Check(groups, classes);
        Assert.That(problems, Is.Empty, string.Join("\n", problems));
    }

    [Test]
    public void ValidConfigurationPasses()
    {
        var classes = new[]
        {
            new TestClassInfo("NS.PublishDocsTests", "a.cs", new[] { "open" }),
            new TestClassInfo("NS.DataSyncDocsTests", "b.cs", new[] { "datasync" }),
        };
        var problems = GroupsCheck.Check(new[] { Messaging, Datasync }, classes);
        Assert.That(problems, Is.Empty, string.Join("\n", problems));
    }

    [Test]
    public void ClassInNoGroupFails()
    {
        var classes = new[] { new TestClassInfo("NS.Orphan", "a.cs", new[] { "open" }) };
        var problems = GroupsCheck.Check(new[] { Messaging }, classes);
        AssertContains(problems, "NS.Orphan is in no group");
    }

    [Test]
    public void ClassInTwoGroupsFails()
    {
        var groups = new[]
        {
            Messaging,
            new GroupDef("other", new[] { "open" }, new[] { "NS.PublishDocsTests" }),
        };
        var classes = new[] { new TestClassInfo("NS.PublishDocsTests", "a.cs", new[] { "open" }) };
        var problems = GroupsCheck.Check(groups, classes);
        AssertContains(problems, "NS.PublishDocsTests is in two groups");
    }

    [Test]
    public void ListedClassThatDoesNotExistFails()
    {
        var classes = new[] { new TestClassInfo("NS.PublishDocsTests", "a.cs", new[] { "open" }) };
        var problems = GroupsCheck.Check(new[] { Messaging, Datasync }, classes);
        AssertContains(problems, "groups.json lists NS.DataSyncDocsTests in group datasync");
    }

    [Test]
    public void UndeclaredRoleFails()
    {
        var classes = new[] { new TestClassInfo("NS.PublishDocsTests", "a.cs", new[] { "open", "pam" }) };
        var problems = GroupsCheck.Check(new[] { Messaging }, classes);
        AssertContains(problems, "uses the role pam, which group messaging does not list");
    }

    [Test]
    public void GroupNamedAllFails()
    {
        var groups = new[] { new GroupDef("all", new[] { "open" }, new[] { "NS.PublishDocsTests" }) };
        var classes = new[] { new TestClassInfo("NS.PublishDocsTests", "a.cs", new[] { "open" }) };
        var problems = GroupsCheck.Check(groups, classes);
        AssertContains(problems, "group name all is reserved");
    }

    [Test]
    public void EmptyGroupFails()
    {
        var groups = new[] { Messaging, new GroupDef("empty", new[] { "open" }, Array.Empty<string>()) };
        var classes = new[] { new TestClassInfo("NS.PublishDocsTests", "a.cs", new[] { "open" }) };
        var problems = GroupsCheck.Check(groups, classes);
        AssertContains(problems, "group empty has no test classes");
    }

    private static void AssertContains(IReadOnlyList<string> problems, string expected)
    {
        var found = problems.Any(problem => problem.Contains(expected, StringComparison.Ordinal));
        Assert.That(found, Is.True, $"expected a problem containing: {expected}; got: {string.Join(" | ", problems)}");
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace PubNub.Unity.DocsSnippets.Support;

/// <summary>One group of groups.json: its name, the roles it runs with, and the test classes it holds.</summary>
public sealed record GroupDef(string Name, IReadOnlyList<string> Roles, IReadOnlyList<string> Classes);

/// <summary>
/// Checks groups.json against the test classes under Live. Every test class is in exactly one group, every listed
/// class exists, every role a class uses is listed by its group, every group holds at least one class, and no group
/// takes the name all, which docs-snippets.sh run uses for every group at once.
/// </summary>
internal static class GroupsCheck
{
    /// <summary>The group name that selects the classes of every group in docs-snippets.sh run.</summary>
    public const string AllGroups = "all";

    /// <summary>Reads the groups of a groups.json text.</summary>
    public static IReadOnlyList<GroupDef> ReadGroups(string json)
    {
        using var document = JsonDocument.Parse(json);
        var result = new List<GroupDef>();
        if (!document.RootElement.TryGetProperty("groups", out var groups))
        {
            return result;
        }

        foreach (var item in groups.EnumerateArray())
        {
            var name = item.GetProperty("name").GetString() ?? "";
            var roles = Strings(item, "roles");
            var classes = Strings(item, "classes");
            result.Add(new GroupDef(name, roles, classes));
        }

        return result;
    }

    /// <summary>
    /// Runs every groups rule. Returns one message per problem, empty when the groups are consistent.
    /// </summary>
    public static IReadOnlyList<string> Check(IReadOnlyList<GroupDef> groups, IReadOnlyList<TestClassInfo> classes)
    {
        var problems = new List<string>();
        var classNames = new HashSet<string>(classes.Select(cls => cls.Fqn), StringComparer.Ordinal);

        foreach (var cls in classes)
        {
            var memberships = groups.Where(group => group.Classes.Contains(cls.Fqn, StringComparer.Ordinal)).ToList();
            if (memberships.Count == 0)
            {
                problems.Add($"test class {cls.Fqn} is in no group of groups.json");
                continue;
            }

            if (memberships.Count > 1)
            {
                problems.Add(
                    $"test class {cls.Fqn} is in two groups: {string.Join(", ", memberships.Select(group => group.Name))}");
            }

            foreach (var group in memberships)
            {
                var missing = cls.Roles.Where(role => !group.Roles.Contains(role, StringComparer.Ordinal)).ToList();
                if (missing.Count > 0)
                {
                    problems.Add(
                        $"test class {cls.Fqn} uses the role {string.Join(", ", missing)}, which group {group.Name} does not list");
                }
            }
        }

        foreach (var group in groups)
        {
            if (group.Name == AllGroups)
            {
                problems.Add($"group name {AllGroups} is reserved, docs-snippets.sh run {AllGroups} runs every group");
            }

            if (group.Classes.Count == 0)
            {
                problems.Add($"group {group.Name} has no test classes");
            }

            foreach (var name in group.Classes.Where(name => !classNames.Contains(name)))
            {
                problems.Add($"groups.json lists {name} in group {group.Name}, but no test class has that name");
            }
        }

        return problems;
    }

    private static List<string> Strings(JsonElement item, string property)
    {
        if (!item.TryGetProperty(property, out var values))
        {
            return new List<string>();
        }

        return values.EnumerateArray().Select(value => value.GetString() ?? "").ToList();
    }
}

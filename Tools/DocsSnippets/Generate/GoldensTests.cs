using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using NUnit.Framework;
using PubNub.Unity.DocsSnippets.Support;

namespace PubNub.Unity.DocsSnippets.Generate;

/// <summary>
/// Writes Fixtures/goldens.json: the text the docs show for each (path, id) embed, extracted with SnippetExtractor from the
/// files at one git ref, and the whole-file goldens of the repoint wholeFiles entries. It runs only through
/// docs-snippets.sh goldens, which sets LIVE_GOLDENS_WRITE=1,
/// GOLDENS_PAIRS (a TSV with repo_file and id columns), GOLDENS_SOURCE_ROOT (a folder with the files at the ref),
/// GOLDENS_REF and GOLDENS_COMMIT. Without LIVE_GOLDENS_WRITE the test passes without writing anything.
/// </summary>
[TestFixture]
public sealed class GoldensTests
{
    [Test]
    public void WriteGoldens()
    {
        if (!string.Equals(Environment.GetEnvironmentVariable("LIVE_GOLDENS_WRITE"), "1", StringComparison.Ordinal))
        {
            return;
        }

        var pairsPath = RequiredVariable("GOLDENS_PAIRS");
        var sourceRoot = RequiredVariable("GOLDENS_SOURCE_ROOT");
        var pairs = ReadPairs(pairsPath);
        var failures = new List<string>();
        var entries = new List<(string Path, string Id, string Text)>();
        foreach (var (repoPath, id) in pairs)
        {
            var text = Equivalence.ReadRepoText(sourceRoot, repoPath);
            var refusal = Equivalence.RefuseCarriageReturn(repoPath, text);
            if (refusal != null)
            {
                failures.Add(refusal);
                continue;
            }

            var resolved = SnippetExtractor.ResolveSnippet(text, new SnippetOptions { Snippets = new[] { id } });
            if (resolved.MissingIds.Count > 0)
            {
                failures.Add($"{repoPath}#{id}: the id is not found at {Environment.GetEnvironmentVariable("GOLDENS_REF")}");
                continue;
            }

            entries.Add((repoPath, id, resolved.Content));
        }

        // A repoint entry without a pair would lose its golden, so the pairs must cover every entry.
        var repoint = Equivalence.LoadRepoint(Path.Combine(Equivalence.ProjectFolder(), "repoint.json"));
        var pairSet = pairs.ToHashSet();
        foreach (var entry in repoint.Entries.Where(e => !pairSet.Contains((e.OldPath, e.OldId))))
        {
            failures.Add($"{entry.OldPath}#{entry.OldId}: the repoint entry has no pair, add it to the pairs file");
        }

        // The whole-file goldens are the files of the repoint wholeFiles entries, read at the same ref, with their
        // remove patterns applied as the equivalence check applies them to the new file.
        var wholeFiles = new List<(string Path, IReadOnlyList<string> Remove, string Text)>();
        foreach (var entry in repoint.WholeFiles)
        {
            if (!File.Exists(Path.Combine(sourceRoot, entry.OldPath.Replace('/', Path.DirectorySeparatorChar))))
            {
                failures.Add($"{entry.OldPath}: the whole file is not found at {Environment.GetEnvironmentVariable("GOLDENS_REF")}");
                continue;
            }

            var text = Equivalence.ReadRepoText(sourceRoot, entry.OldPath);
            var refusal = Equivalence.RefuseCarriageReturn(entry.OldPath, text);
            if (refusal != null)
            {
                failures.Add(refusal);
                continue;
            }

            wholeFiles.Add((entry.OldPath, entry.Remove, SnippetExtractor.ApplyRemove(text, entry.Remove)));
        }

        Assert.That(failures, Is.Empty, string.Join("\n", failures));

        var target = Path.Combine(Equivalence.ProjectFolder(), "Fixtures", "goldens.json");
        File.WriteAllText(target, Render(entries, wholeFiles), new UTF8Encoding(false));
        TestContext.Progress.WriteLine($"wrote {Path.GetFileName(target)} with {entries.Count} snippets and {wholeFiles.Count} whole files");
    }

    private static string RequiredVariable(string name)
    {
        var value = Environment.GetEnvironmentVariable(name);
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new InvalidOperationException($"{name} is not set. Run docs-snippets.sh goldens <pairs.tsv>.");
        }

        return value;
    }

    /// <summary>The unique (repo_file, id) pairs of the pairs file, sorted by path and then id.</summary>
    private static IReadOnlyList<(string Path, string Id)> ReadPairs(string tsvPath)
    {
        var lines = File.ReadAllText(tsvPath, new UTF8Encoding(false)).Replace("\r\n", "\n").Split('\n');
        var header = lines[0].Split('\t');
        var pathColumn = Array.IndexOf(header, "repo_file");
        var idColumn = Array.IndexOf(header, "id");
        if (pathColumn < 0 || idColumn < 0)
        {
            throw new FormatException("the pairs file needs repo_file and id columns");
        }

        return lines.Skip(1)
            .Where(line => line.Length > 0)
            .Select(line => line.Split('\t'))
            .Select(columns => (Path: columns[pathColumn], Id: columns[idColumn]))
            .Distinct()
            .OrderBy(pair => pair.Path, StringComparer.Ordinal)
            .ThenBy(pair => pair.Id, StringComparer.Ordinal)
            .ToList();
    }

    private static string Render(
        IReadOnlyList<(string Path, string Id, string Text)> entries,
        IReadOnlyList<(string Path, IReadOnlyList<string> Remove, string Text)> wholeFiles)
    {
        var options = new JsonWriterOptions { Indented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream, options))
        {
            writer.WriteStartObject();
            writer.WriteStartObject("source");
            writer.WriteString("ref", Environment.GetEnvironmentVariable("GOLDENS_REF"));
            writer.WriteString("commit", Environment.GetEnvironmentVariable("GOLDENS_COMMIT"));
            writer.WriteEndObject();
            writer.WriteStartArray("snippets");
            foreach (var entry in entries)
            {
                writer.WriteStartObject();
                writer.WriteString("path", entry.Path);
                writer.WriteString("id", entry.Id);
                writer.WriteBoolean("found", true);
                writer.WriteString("text", entry.Text);
                writer.WriteEndObject();
            }

            writer.WriteEndArray();
            writer.WriteStartArray("wholeFiles");
            foreach (var file in wholeFiles)
            {
                writer.WriteStartObject();
                writer.WriteString("path", file.Path);
                writer.WriteStartArray("remove");
                foreach (var pattern in file.Remove)
                {
                    writer.WriteStringValue(pattern);
                }

                writer.WriteEndArray();
                writer.WriteString("text", file.Text);
                writer.WriteEndObject();
            }

            writer.WriteEndArray();
            writer.WriteEndObject();
        }

        var json = Encoding.UTF8.GetString(stream.ToArray());
        return json.Replace("\r\n", "\n") + "\n";
    }
}

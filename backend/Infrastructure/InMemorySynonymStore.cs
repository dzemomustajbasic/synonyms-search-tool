using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading;
using SynonymsSearchTool.Api.Core;

namespace SynonymsSearchTool.Api.Infrastructure;

/// <summary>
/// Thread-safe in-memory store for an undirected synonym graph. No database is used (spec); the graph fits naturally as
/// adjacency lists: each normalized word maps to its direct neighbors. <see cref="Dictionary{TKey,TValue}"/> provides keyed lookup;
/// <see cref="HashSet{T}"/> deduplicates edges and yields O(1) add/contains for neighbor sets.
/// </summary>
public sealed class InMemorySynonymStore : ISynonymStore
{
    // Single rule for allowed characters: keeps stored tokens safe for UI/API and blocks injection of punctuation or symbols.
    private static readonly Regex ValidWordRegex = new(@"^[a-zA-Z\s\-']+$", RegexOptions.Compiled);

    private readonly Dictionary<string, HashSet<string>> _graph = new();

    // ReaderWriterLockSlim: reads (lookups) far outnumber writes; multiple threads can hold the read lock concurrently,
    // while the write lock serializes graph updates so adjacency updates stay atomic and consistent.
    private readonly ReaderWriterLockSlim _lock = new(LockRecursionPolicy.NoRecursion);

    public void AddSynonyms(string word, IEnumerable<string> synonyms)
    {
        if (word is null)
        {
            throw new ArgumentNullException(nameof(word));
        }

        if (synonyms is null)
        {
            throw new ArgumentNullException(nameof(synonyms));
        }

        var normalizedWord = Normalize(word);
        if (string.IsNullOrWhiteSpace(normalizedWord))
        {
            throw new ArgumentException("Word cannot be empty or whitespace.");
        }

        ValidateWordCharacters(normalizedWord);

        var normalizedSynonyms = new HashSet<string>(StringComparer.Ordinal);

        foreach (var synonym in synonyms)
        {
            if (synonym is null)
            {
                continue;
            }

            var normalized = Normalize(synonym);
            if (string.IsNullOrWhiteSpace(normalized))
            {
                continue;
            }

            ValidateWordCharacters(normalized);

            if (string.Equals(normalizedWord, normalized, StringComparison.Ordinal))
            {
                continue;
            }

            normalizedSynonyms.Add(normalized);
        }

        if (normalizedSynonyms.Count == 0)
        {
            throw new ArgumentException("At least one valid synonym is required.");
        }

        _lock.EnterWriteLock();
        try
        {
            EnsureNodeExists(normalizedWord);

            foreach (var synonym in normalizedSynonyms)
            {
                EnsureNodeExists(synonym);

                _graph[normalizedWord].Add(synonym);
                _graph[synonym].Add(normalizedWord);
            }
        }
        finally
        {
            _lock.ExitWriteLock();
        }
    }

    public IReadOnlyCollection<string> GetDirectSynonyms(string word)
    {
        if (word is null)
        {
            throw new ArgumentNullException(nameof(word));
        }

        var normalizedWord = Normalize(word);
        if (string.IsNullOrWhiteSpace(normalizedWord))
        {
            throw new ArgumentException("Word cannot be empty or whitespace.");
        }

        ValidateWordCharacters(normalizedWord);

        _lock.EnterReadLock();
        try
        {
            if (!_graph.TryGetValue(normalizedWord, out var neighbors) || neighbors.Count == 0)
            {
                return Array.Empty<string>();
            }

            var result = new List<string>(neighbors);
            result.Sort(StringComparer.OrdinalIgnoreCase);
            return result;
        }
        finally
        {
            _lock.ExitReadLock();
        }
    }

    public IReadOnlyCollection<string> GetTransitiveSynonyms(string word)
    {
        if (word is null)
        {
            throw new ArgumentNullException(nameof(word));
        }

        var normalizedWord = Normalize(word);
        if (string.IsNullOrWhiteSpace(normalizedWord))
        {
            throw new ArgumentException("Word cannot be empty or whitespace.");
        }

        ValidateWordCharacters(normalizedWord);

        _lock.EnterReadLock();
        try
        {
            if (!_graph.ContainsKey(normalizedWord))
            {
                return Array.Empty<string>();
            }

            // BFS over the undirected graph: queue expands one hop at a time. visited records nodes already seen so cycles
            // do not cause infinite loops; the start word is removed from the result set afterward.
            var visited = new HashSet<string>(StringComparer.Ordinal) { normalizedWord };
            var queue = new Queue<string>();
            queue.Enqueue(normalizedWord);

            while (queue.Count > 0)
            {
                var current = queue.Dequeue();

                if (!_graph.TryGetValue(current, out var neighbors))
                {
                    continue;
                }

                foreach (var neighbor in neighbors)
                {
                    if (visited.Add(neighbor))
                    {
                        queue.Enqueue(neighbor);
                    }
                }
            }

            visited.Remove(normalizedWord);

            if (visited.Count == 0)
            {
                return Array.Empty<string>();
            }

            var result = new List<string>(visited);
            result.Sort(StringComparer.OrdinalIgnoreCase);
            return result;
        }
        finally
        {
            _lock.ExitReadLock();
        }
    }

    public bool ContainsWord(string word)
    {
        if (word is null)
        {
            throw new ArgumentNullException(nameof(word));
        }

        var normalizedWord = Normalize(word);
        if (string.IsNullOrWhiteSpace(normalizedWord))
        {
            throw new ArgumentException("Word cannot be empty or whitespace.");
        }

        ValidateWordCharacters(normalizedWord);

        _lock.EnterReadLock();
        try
        {
            return _graph.ContainsKey(normalizedWord);
        }
        finally
        {
            _lock.ExitReadLock();
        }
    }

    private static string Normalize(string value)
    {
        return value.Trim().ToLowerInvariant();
    }

    private static void ValidateWordCharacters(string normalized)
    {
        if (!ValidWordRegex.IsMatch(normalized))
        {
            throw new ArgumentException("Only letters, spaces, hyphens and apostrophes are allowed.");
        }
    }

    private void EnsureNodeExists(string word)
    {
        if (!_graph.TryGetValue(word, out var neighbors))
        {
            neighbors = new HashSet<string>(StringComparer.Ordinal);
            _graph[word] = neighbors;
        }
    }
}

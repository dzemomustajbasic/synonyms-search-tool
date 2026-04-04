using System.Collections.Generic;

namespace SynonymsSearchTool.Api.Services;

/// <summary>
/// Application-layer facade over <see cref="Core.ISynonymStore"/>; keeps HTTP concerns out of storage.
/// </summary>
public interface ISynonymService
{
    void AddSynonyms(string word, IEnumerable<string> synonyms);

    IReadOnlyCollection<string> GetSynonyms(string word, bool transitive);

    bool ContainsWord(string word);
}

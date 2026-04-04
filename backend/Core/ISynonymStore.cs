using System.Collections.Generic;

namespace SynonymsSearchTool.Api.Core;

/// <summary>
/// Persistence abstraction for the synonym graph. Implementation is in-memory only (no database) per requirements.
/// </summary>
public interface ISynonymStore
{
    void AddSynonyms(string word, IEnumerable<string> synonyms);

    IReadOnlyCollection<string> GetDirectSynonyms(string word);

    IReadOnlyCollection<string> GetTransitiveSynonyms(string word);

    bool ContainsWord(string word);
}

using System.Collections.Generic;

namespace SynonymsSearchTool.Api.Core;

public interface ISynonymStore
{
    void AddSynonyms(string word, IEnumerable<string> synonyms);

    IReadOnlyCollection<string> GetDirectSynonyms(string word);

    IReadOnlyCollection<string> GetTransitiveSynonyms(string word);

    bool ContainsWord(string word);
}


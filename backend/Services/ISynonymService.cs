using System.Collections.Generic;

namespace SynonymsSearchTool.Services;

public interface ISynonymService
{
    void AddSynonyms(string word, IEnumerable<string> synonyms);

    IReadOnlyCollection<string> GetSynonyms(string word, bool transitive);

    bool ContainsWord(string word);
}



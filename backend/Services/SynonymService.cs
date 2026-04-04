using System.Collections.Generic;
using SynonymsSearchTool.Api.Core;

namespace SynonymsSearchTool.Api.Services;

/// <summary>
/// Delegates to <see cref="ISynonymStore"/> after null-guards; normalization and validation live in the store.
/// </summary>
public class SynonymService : ISynonymService
{
    private readonly ISynonymStore _store;

    public SynonymService(ISynonymStore store)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
    }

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

        _store.AddSynonyms(word, synonyms);
    }

    public IReadOnlyCollection<string> GetSynonyms(string word, bool transitive)
    {
        if (word is null)
        {
            throw new ArgumentNullException(nameof(word));
        }

        return transitive
            ? _store.GetTransitiveSynonyms(word)
            : _store.GetDirectSynonyms(word);
    }

    public bool ContainsWord(string word)
    {
        if (word is null)
        {
            throw new ArgumentNullException(nameof(word));
        }

        return _store.ContainsWord(word);
    }
}

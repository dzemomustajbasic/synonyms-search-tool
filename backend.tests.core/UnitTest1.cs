using SynonymsSearchTool.Api.Core;
using SynonymsSearchTool.Api.Infrastructure;
using SynonymsSearchTool.Api.Services;

namespace SynonymsSearchTool.CoreTests;

public class InMemorySynonymStoreTests
{
    [Fact]
    public void AddSynonyms_CreatesBidirectionalRelationships()
    {
        var store = new InMemorySynonymStore();

        store.AddSynonyms("clean", new[] { "wash" });

        var cleanSynonyms = store.GetDirectSynonyms("clean");
        var washSynonyms = store.GetDirectSynonyms("wash");

        Assert.Contains("wash", cleanSynonyms);
        Assert.Contains("clean", washSynonyms);
    }

    [Fact]
    public void AddSynonyms_HandlesMultipleSynonyms()
    {
        var store = new InMemorySynonymStore();

        store.AddSynonyms("clean", new[] { "wash", "rinse" });

        var cleanSynonyms = store.GetDirectSynonyms("clean");

        Assert.Contains("wash", cleanSynonyms);
        Assert.Contains("rinse", cleanSynonyms);
    }

    [Fact]
    public void AddSynonyms_IgnoresDuplicatesAndSelfSynonyms()
    {
        var store = new InMemorySynonymStore();

        store.AddSynonyms("clean", new[] { "wash", "wash", "clean", " CLEAN " });

        var cleanSynonyms = store.GetDirectSynonyms("clean");

        Assert.Single(cleanSynonyms);
        Assert.Contains("wash", cleanSynonyms);
    }

    [Fact]
    public void AddSynonyms_NormalizesInput()
    {
        var store = new InMemorySynonymStore();

        store.AddSynonyms(" Clean ", new[] { " Wash " });

        var cleanSynonyms = store.GetDirectSynonyms("clean");
        var washSynonyms = store.GetDirectSynonyms("wash");

        Assert.Contains("wash", cleanSynonyms);
        Assert.Contains("clean", washSynonyms);
    }

    [Fact]
    public void GetTransitiveSynonyms_ReturnsAllConnectedWords()
    {
        var store = new InMemorySynonymStore();

        store.AddSynonyms("clean", new[] { "wash" });
        store.AddSynonyms("wash", new[] { "rinse" });

        var transitive = store.GetTransitiveSynonyms("clean");

        Assert.Equal(2, transitive.Count);
        Assert.Contains("wash", transitive);
        Assert.Contains("rinse", transitive);
    }

    [Fact]
    public void AddSynonyms_ThrowsForInvalidWord()
    {
        var store = new InMemorySynonymStore();

        Assert.Throws<ArgumentException>(() => store.AddSynonyms("   ", new[] { "wash" }));
    }

    [Fact]
    public void AddSynonyms_ThrowsWhenNoValidSynonymsRemain()
    {
        var store = new InMemorySynonymStore();

        Assert.Throws<ArgumentException>(() => store.AddSynonyms("clean", new[] { "   ", "clean" }));
    }

    [Fact]
    public void AddSynonyms_ThrowsForWordWithInvalidCharacters()
    {
        var store = new InMemorySynonymStore();

        Assert.Throws<ArgumentException>(() => store.AddSynonyms("clean!", new[] { "wash" }));
    }

    [Fact]
    public void AddSynonyms_ThrowsForSynonymWithInvalidCharacters()
    {
        var store = new InMemorySynonymStore();

        Assert.Throws<ArgumentException>(() => store.AddSynonyms("clean", new[] { "wash@bad" }));
    }

    [Fact]
    public void AddSynonyms_AllowsLettersSpacesHyphensAndApostrophes()
    {
        var store = new InMemorySynonymStore();

        store.AddSynonyms("well-known", new[] { "don't", "tidy up" });

        var synonyms = store.GetDirectSynonyms("well-known");
        Assert.Contains("don't", synonyms);
        Assert.Contains("tidy up", synonyms);
    }

    [Fact]
    public void GetDirectSynonyms_ThrowsForInvalidWordPattern()
    {
        var store = new InMemorySynonymStore();

        Assert.Throws<ArgumentException>(() => store.GetDirectSynonyms("no#way"));
    }

    [Fact]
    public void AddSynonyms_IsThreadSafeUnderConcurrentWrites()
    {
        var store = new InMemorySynonymStore();

        var words = new[] { "clean", "wash", "rinse", "scrub" };

        Parallel.ForEach(words, word =>
        {
            foreach (var other in words)
            {
                if (!string.Equals(word, other, StringComparison.Ordinal))
                {
                    store.AddSynonyms(word, new[] { other });
                }
            }
        });

        foreach (var word in words)
        {
            var synonyms = store.GetDirectSynonyms(word);

            // Each word should be connected to all others (complete graph minus self)
            Assert.Equal(words.Length - 1, synonyms.Count);

            foreach (var other in words.Where(w => !string.Equals(w, word, StringComparison.Ordinal)))
            {
                Assert.Contains(other, synonyms);
                var reverse = store.GetDirectSynonyms(other);
                Assert.Contains(word, reverse);
            }
        }
    }
}

public class SynonymServiceTests
{
    [Fact]
    public void AddSynonyms_DelegatesToStore()
    {
        var store = new InMemorySynonymStore();
        var service = new SynonymService(store);

        service.AddSynonyms("clean", new[] { "wash" });

        var cleanSynonyms = store.GetDirectSynonyms("clean");
        Assert.Contains("wash", cleanSynonyms);
    }

    [Fact]
    public void GetSynonyms_UsesDirectOrTransitiveLookup()
    {
        var store = new InMemorySynonymStore();
        var service = new SynonymService(store);

        service.AddSynonyms("clean", new[] { "wash" });
        service.AddSynonyms("wash", new[] { "rinse" });

        var direct = service.GetSynonyms("clean", transitive: false);
        var transitive = service.GetSynonyms("clean", transitive: true);

        Assert.Single(direct);
        Assert.Contains("wash", direct);

        Assert.Equal(2, transitive.Count);
        Assert.Contains("wash", transitive);
        Assert.Contains("rinse", transitive);
    }

    [Fact]
    public void ContainsWord_ReturnsTrueWhenWordExists()
    {
        var store = new InMemorySynonymStore();
        var service = new SynonymService(store);

        service.AddSynonyms("clean", new[] { "wash" });

        Assert.True(service.ContainsWord("clean"));
        Assert.True(service.ContainsWord("wash"));
        Assert.False(service.ContainsWord("unknown"));
    }
}


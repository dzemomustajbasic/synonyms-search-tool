import { type FormEvent, useState } from 'react'
import './App.css'

type LookupMode = 'direct' | 'transitive'

type SynonymsResponse = {
  word: string
  lookupMode: LookupMode
  synonyms: string[]
}

type ApiError = {
  code?: string
  message: string
}

const API_BASE_URL = 'http://localhost:8080/api'

function App() {
  const [addWord, setAddWord] = useState('')
  const [addSynonyms, setAddSynonyms] = useState('')
  const [searchWord, setSearchWord] = useState('')
  const [transitive, setTransitive] = useState(false)

  const [loadingAdd, setLoadingAdd] = useState(false)
  const [loadingSearch, setLoadingSearch] = useState(false)

  const [result, setResult] = useState<SynonymsResponse | null>(null)
  const [error, setError] = useState<ApiError | null>(null)
  const [successMessage, setSuccessMessage] = useState<string | null>(null)

  const handleAddSubmit = async (event: FormEvent) => {
    event.preventDefault()
    setError(null)
    setSuccessMessage(null)

    const trimmedWord = addWord.trim()
    const synonyms = addSynonyms
      .split(',')
      .map((s) => s.trim())
      .filter(Boolean)

    if (!trimmedWord || synonyms.length === 0) {
      setError({ message: 'Please provide a word and at least one synonym.' })
      return
    }

    setLoadingAdd(true)
    try {
      const response = await fetch(`${API_BASE_URL}/synonyms`, {
        method: 'POST',
        headers: {
          'Content-Type': 'application/json',
        },
        body: JSON.stringify({
          word: trimmedWord,
          synonyms,
        }),
      })

      if (!response.ok) {
        const data = (await response.json().catch(() => null)) as ApiError | null
        setError({
          code: data?.code,
          message: data?.message ?? 'Failed to add synonyms.',
        })
        return
      }

      setAddWord('')
      setAddSynonyms('')
      setSuccessMessage('Synonyms added successfully.')
    } catch {
      setError({ message: 'Network error while adding synonyms.' })
    } finally {
      setLoadingAdd(false)
    }
  }

  const handleSearchSubmit = async (event: FormEvent) => {
    event.preventDefault()
    setError(null)
    setSuccessMessage(null)
    setResult(null)

    const trimmedWord = searchWord.trim()
    if (!trimmedWord) {
      setError({ message: 'Please enter a word to search.' })
      return
    }

    setLoadingSearch(true)
    try {
      const url = new URL(`${API_BASE_URL}/synonyms/${encodeURIComponent(trimmedWord)}`, window.location.origin)
      if (transitive) {
        url.searchParams.set('transitive', 'true')
      }

      const response = await fetch(url.toString())

      if (!response.ok) {
        const data = (await response.json().catch(() => null)) as ApiError | null
        setError({
          code: data?.code,
          message: data?.message ?? 'Search failed.',
        })
        return
      }

      const data = (await response.json()) as SynonymsResponse
      setResult(data)
    } catch {
      setError({ message: 'Network error while searching.' })
    } finally {
      setLoadingSearch(false)
    }
  }

  const isLoading = loadingAdd || loadingSearch

  return (
    <div className="app">
      <header className="app-header">
        <h1>Synonyms Search Tool</h1>
        <p>Manage and explore synonyms with direct and transitive search.</p>
      </header>

      <main className="layout">
        <section className="card">
          <h2>Add synonyms</h2>
          <form onSubmit={handleAddSubmit} className="form">
            <label className="field">
              <span>Word</span>
              <input
                type="text"
                value={addWord}
                onChange={(e) => setAddWord(e.target.value)}
                placeholder="e.g. clean"
              />
            </label>

            <label className="field">
              <span>Synonyms (comma-separated)</span>
              <input
                type="text"
                value={addSynonyms}
                onChange={(e) => setAddSynonyms(e.target.value)}
                placeholder="e.g. wash, rinse"
              />
            </label>

            <button type="submit" disabled={loadingAdd}>
              {loadingAdd ? 'Adding…' : 'Add synonyms'}
            </button>
          </form>
          {successMessage && !loadingAdd && (
            <div className="status">{successMessage}</div>
          )}
        </section>

        <section className="card">
          <h2>Search synonyms</h2>
          <form onSubmit={handleSearchSubmit} className="form">
            <label className="field">
              <span>Word</span>
              <input
                type="text"
                value={searchWord}
                onChange={(e) => setSearchWord(e.target.value)}
                placeholder="e.g. clean"
              />
            </label>

            <label className="checkbox">
              <input
                type="checkbox"
                checked={transitive}
                onChange={(e) => setTransitive(e.target.checked)}
              />
              <span>Transitive search</span>
            </label>

            <button type="submit" disabled={loadingSearch}>
              {loadingSearch ? 'Searching…' : 'Search'}
            </button>
          </form>

          <div className="results">
            {isLoading && <div className="status">Loading…</div>}

            {error && !isLoading && (
              <div className="error">
                {error.code && <strong>{error.code}</strong>} {error.message}
              </div>
            )}

            {result && !isLoading && !error && (
              <>
                <div className="result-header">
                  <span className="result-word">
                    Synonyms for &quot;{result.word}&quot; ({result.lookupMode} lookup)
                  </span>
                  <span className="lookup-mode">
                    {result.synonyms.length} {result.synonyms.length === 1 ? 'synonym' : 'synonyms'}
                  </span>
                </div>
                {result.synonyms.length === 0 ? (
                  <div className="empty-state">No synonyms found for this word.</div>
                ) : (
                  <ul className="badges">
                    {result.synonyms.map((s) => (
                      <li key={s} className="badge">
                        {s}
                      </li>
                    ))}
                  </ul>
                )}
              </>
            )}

            {!result && !error && !isLoading && (
              <div className="empty-state">Search for a word to see its synonyms.</div>
            )}
          </div>
        </section>
      </main>
    </div>
  )
}

export default App

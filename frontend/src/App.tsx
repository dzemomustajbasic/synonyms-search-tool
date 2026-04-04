import { type FormEvent, useState } from 'react'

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

const API_BASE_URL = import.meta.env.DEV
  ? 'http://localhost:8080/api'
  : '/api'

function Spinner({ className = 'h-5 w-5' }: { className?: string }) {
  return (
    <svg
      className={`animate-spin text-white ${className}`}
      xmlns="http://www.w3.org/2000/svg"
      fill="none"
      viewBox="0 0 24 24"
      aria-hidden
    >
      <circle
        className="opacity-25"
        cx="12"
        cy="12"
        r="10"
        stroke="currentColor"
        strokeWidth="4"
      />
      <path
        className="opacity-75"
        fill="currentColor"
        d="M4 12a8 8 0 018-8V0C5.373 0 0 5.373 0 12h4zm2 5.291A7.962 7.962 0 014 12H0c0 3.042 1.135 5.824 3 7.938l3-2.647z"
      />
    </svg>
  )
}

const inputClass =
  'mt-1.5 w-full rounded-xl border border-slate-600/80 bg-[#030712] px-4 py-3 text-sm font-medium text-[#ffffff] shadow-inner transition-all duration-200 placeholder:text-[#64748b] focus:border-blue-500/60 focus:outline-none focus:ring-2 focus:ring-blue-500/45 focus:ring-offset-0 disabled:opacity-60'

const labelClass =
  'block text-xs font-semibold uppercase tracking-wider text-[#cbd5f5]'

const cardClass =
  'rounded-2xl border border-gray-700 bg-[#1e293b] p-6 shadow-card backdrop-blur-sm transition-all duration-200 hover:bg-[#243548] hover:shadow-card-hover'

function App() {
  const [addWord, setAddWord] = useState('')
  const [addSynonyms, setAddSynonyms] = useState('')
  const [searchWord, setSearchWord] = useState('')
  const [transitive, setTransitive] = useState(false)

  const [loadingAdd, setLoadingAdd] = useState(false)
  const [loadingSearch, setLoadingSearch] = useState(false)

  const [result, setResult] = useState<SynonymsResponse | null>(null)
  const [addError, setAddError] = useState<ApiError | null>(null)
  const [searchError, setSearchError] = useState<ApiError | null>(null)
  const [successMessage, setSuccessMessage] = useState<string | null>(null)

  const handleAddSubmit = async (event: FormEvent) => {
    event.preventDefault()
    setAddError(null)
    setSuccessMessage(null)

    const trimmedWord = addWord.trim()
    const synonyms = addSynonyms
      .split(',')
      .map((s) => s.trim())
      .filter(Boolean)

    if (!trimmedWord || synonyms.length === 0) {
      setAddError({ message: 'Please provide a word and at least one synonym.' })
      return
    }

    setLoadingAdd(true)
    try {
      const response = await fetch(`${API_BASE_URL}/synonyms`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ word: trimmedWord, synonyms }),
      })

      if (!response.ok) {
        const data = (await response.json().catch(() => null)) as ApiError | null
        setAddError({
          code: data?.code,
          message: data?.message ?? 'Failed to add synonyms.',
        })
        return
      }

      setAddWord('')
      setAddSynonyms('')
      setSuccessMessage('Synonyms added successfully.')
    } catch {
      setAddError({ message: 'Network error while adding synonyms.' })
    } finally {
      setLoadingAdd(false)
    }
  }

  const handleSearchSubmit = async (event: FormEvent) => {
    event.preventDefault()
    setSearchError(null)
    setSuccessMessage(null)
    setResult(null)

    const trimmedWord = searchWord.trim()
    if (!trimmedWord) {
      setSearchError({ message: 'Please enter a word to search.' })
      return
    }

    setLoadingSearch(true)
    try {
      const url = new URL(
        `${API_BASE_URL}/synonyms/${encodeURIComponent(trimmedWord)}`,
        window.location.origin,
      )
      if (transitive) url.searchParams.set('transitive', 'true')

      const response = await fetch(url.toString())

      if (!response.ok) {
        const data = (await response.json().catch(() => null)) as ApiError | null
        setSearchError({
          code: data?.code,
          message: data?.message ?? 'Search failed.',
        })
        return
      }

      const data = (await response.json()) as SynonymsResponse
      setResult(data)
    } catch {
      setSearchError({ message: 'Network error while searching.' })
    } finally {
      setLoadingSearch(false)
    }
  }

  return (
    <div className="min-h-screen bg-gradient-page">
      <div className="mx-auto max-w-6xl px-3 py-5 sm:px-5 sm:py-6 lg:px-6">
        <header className="mb-5 text-center sm:mb-6">
          <p className="mb-1 text-xs font-semibold uppercase tracking-[0.2em] text-violet-300/95">
            Synonyms
          </p>
          <h1 className="bg-gradient-to-r from-[#ffffff] via-[#e0e7ff] to-[#ede9fe] bg-clip-text text-4xl font-semibold tracking-tight text-transparent sm:text-5xl">
            Synonyms Search
          </h1>
          <p className="mx-auto mt-2 max-w-xl text-sm leading-relaxed text-[#94a3b8]">
            Add related words and explore connections with direct or transitive lookup.
          </p>
          <p className="mx-auto mt-3 max-w-xl text-xs leading-relaxed text-[#94a3b8]">
            Only letters, spaces, hyphens and apostrophes are allowed
          </p>
        </header>

        <div className="grid gap-4 lg:grid-cols-2">
          {/* Add synonyms card */}
          <section className={cardClass}>
            <div className="mb-4 flex items-center gap-3">
              <span className="flex h-9 w-9 items-center justify-center rounded-lg bg-gradient-accent text-sm font-bold text-white shadow-btn-glow transition-all duration-200 hover:scale-105 hover:bg-gradient-accent-hover hover:shadow-btn-glow-hover">
                +
              </span>
              <div>
                <h2 className="text-lg font-semibold text-white">Add synonyms</h2>
                <p className="text-xs text-[#cbd5f5]">Link a word to related terms</p>
              </div>
            </div>

            <form onSubmit={handleAddSubmit} className="space-y-3.5">
              <div>
                <label htmlFor="add-word" className={labelClass}>
                  Word
                </label>
                <input
                  id="add-word"
                  type="text"
                  value={addWord}
                  onChange={(e) => setAddWord(e.target.value)}
                  placeholder="e.g. clean"
                  className={inputClass}
                  disabled={loadingAdd}
                />
              </div>
              <div>
                <label htmlFor="add-synonyms" className={labelClass}>
                  Synonyms (comma-separated)
                </label>
                <input
                  id="add-synonyms"
                  type="text"
                  value={addSynonyms}
                  onChange={(e) => setAddSynonyms(e.target.value)}
                  placeholder="e.g. wash, rinse"
                  className={inputClass}
                  disabled={loadingAdd}
                />
              </div>

              {addError && (
                <div
                  role="alert"
                  className="flex flex-col gap-1 rounded-xl border border-red-400/35 bg-red-950/70 px-4 py-3 text-sm font-medium text-red-100"
                >
                  {addError.code && (
                    <span className="font-mono text-xs uppercase tracking-wide text-red-300">
                      {addError.code}
                    </span>
                  )}
                  <span>{addError.message}</span>
                </div>
              )}

              {successMessage && !loadingAdd && (
                <div
                  role="status"
                  className="rounded-xl border border-emerald-400/35 bg-emerald-950/70 px-4 py-3 text-sm font-medium text-emerald-100"
                >
                  {successMessage}
                </div>
              )}

              <button
                type="submit"
                disabled={loadingAdd}
                className="flex w-full items-center justify-center gap-2 rounded-xl bg-gradient-accent px-4 py-3 text-sm font-semibold text-white shadow-btn-glow transition-all duration-200 ease-out hover:scale-[1.02] hover:bg-gradient-accent-hover hover:shadow-btn-glow-hover focus:outline-none focus:ring-2 focus:ring-blue-500/50 focus:ring-offset-2 focus:ring-offset-[#020617] disabled:cursor-not-allowed disabled:opacity-60 disabled:hover:scale-100"
              >
                {loadingAdd ? (
                  <>
                    <Spinner className="h-5 w-5" />
                    Adding…
                  </>
                ) : (
                  'Add synonyms'
                )}
              </button>
            </form>
          </section>

          {/* Search card */}
          <section className={cardClass}>
            <div className="mb-4 flex items-center gap-3">
              <span className="flex h-9 w-9 items-center justify-center rounded-lg bg-gradient-to-br from-blue-500 to-violet-600 text-sm font-bold text-white shadow-btn-glow transition-all duration-200 hover:scale-105 hover:from-blue-400 hover:to-violet-500 hover:shadow-btn-glow-hover">
                ⌕
              </span>
              <div>
                <h2 className="text-lg font-semibold text-white">Search</h2>
                <p className="text-xs text-[#cbd5f5]">Direct or full graph lookup</p>
              </div>
            </div>

            <form onSubmit={handleSearchSubmit} className="space-y-4">
              <div>
                <label htmlFor="search-word" className={labelClass}>
                  Word
                </label>
                <input
                  id="search-word"
                  type="text"
                  value={searchWord}
                  onChange={(e) => setSearchWord(e.target.value)}
                  placeholder="e.g. clean"
                  className={inputClass}
                  disabled={loadingSearch}
                />
              </div>

              <div className="flex items-center justify-between gap-4 rounded-xl border border-gray-700 bg-[#030712]/90 px-4 py-3">
                <div>
                  <p className="text-sm font-semibold text-white">Transitive search</p>
                  <p className="text-xs text-[#cbd5f5]">Include all connected words</p>
                </div>
                <label className="inline-flex cursor-pointer items-center">
                  <input
                    type="checkbox"
                    checked={transitive}
                    onChange={(e) => setTransitive(e.target.checked)}
                    className="peer sr-only"
                    disabled={loadingSearch}
                  />
                  <span
                    className="relative inline-block h-7 w-12 shrink-0 rounded-full bg-slate-800 transition peer-focus-visible:outline-none peer-focus-visible:ring-2 peer-focus-visible:ring-violet-400/50 peer-checked:bg-gradient-to-r peer-checked:from-violet-500 peer-checked:to-blue-500 after:absolute after:left-0.5 after:top-0.5 after:h-6 after:w-6 after:rounded-full after:bg-white after:shadow-md after:transition-transform after:duration-200 peer-checked:after:translate-x-5"
                  />
                </label>
              </div>

              <button
                type="submit"
                disabled={loadingSearch}
                className="flex w-full items-center justify-center gap-2 rounded-xl border border-gray-600 bg-slate-800 px-4 py-3 text-sm font-semibold text-white shadow-md transition-all duration-200 ease-out hover:scale-[1.02] hover:border-violet-400/55 hover:bg-slate-700 hover:shadow-lg hover:shadow-violet-500/20 focus:outline-none focus:ring-2 focus:ring-blue-500/45 focus:ring-offset-2 focus:ring-offset-[#020617] disabled:cursor-not-allowed disabled:opacity-60 disabled:hover:scale-100"
              >
                {loadingSearch ? (
                  <>
                    <Spinner className="h-5 w-5 text-white" />
                    Searching…
                  </>
                ) : (
                  'Search synonyms'
                )}
              </button>
            </form>
          </section>
        </div>

        {/* Results card */}
        <section className={`${cardClass} mt-4`}>
          <div className="mb-4 flex items-center justify-between gap-4">
            <h2 className="text-lg font-semibold text-white">Results</h2>
            {loadingSearch && (
              <div className="flex items-center gap-2 text-sm font-medium text-[#cbd5f5]">
                <Spinner className="h-4 w-4 text-violet-300" />
                Loading…
              </div>
            )}
          </div>

          {searchError && !loadingSearch && (
            <div
              role="alert"
              className="mb-3 flex flex-col gap-1 rounded-xl border border-red-400/35 bg-red-950/70 px-4 py-3 text-sm font-medium text-red-100"
            >
              {searchError.code && (
                <span className="font-mono text-xs uppercase tracking-wide text-red-300">
                  {searchError.code}
                </span>
              )}
              <span>{searchError.message}</span>
            </div>
          )}

          {!loadingSearch && !searchError && result && (
            <>
              <div className="mb-4 flex flex-col gap-1.5 sm:flex-row sm:items-baseline sm:justify-between">
                <h3 className="text-base font-semibold text-white">
                  Synonyms for &apos;{result.word}&apos; ({result.lookupMode})
                </h3>
                <span className="text-sm font-medium text-[#cbd5f5]">
                  {result.synonyms.length}{' '}
                  {result.synonyms.length === 1 ? 'synonym' : 'synonyms'} found
                </span>
              </div>

              {result.synonyms.length === 0 ? (
                <div className="rounded-xl border border-dashed border-gray-600 bg-[#030712]/80 px-6 py-14 text-center">
                  <div className="mb-3 text-3xl" aria-hidden>
                    🔍
                  </div>
                  <p className="text-base font-medium leading-relaxed text-gray-300">
                    No synonyms linked to this word yet.
                  </p>
                </div>
              ) : (
                <ul className="flex flex-wrap gap-2.5">
                  {result.synonyms.map((s) => (
                    <li key={s}>
                      <span className="inline-block rounded-full border border-violet-400/35 bg-gradient-to-r from-violet-900/90 to-blue-900/90 px-4 py-2 text-sm font-semibold text-white shadow-md transition-all duration-200 ease-out hover:scale-[1.03] hover:border-violet-300/50 hover:from-violet-800 hover:to-blue-800 hover:shadow-lg hover:shadow-violet-500/20">
                        {s}
                      </span>
                    </li>
                  ))}
                </ul>
              )}
            </>
          )}

          {!loadingSearch && !searchError && !result && (
            <div className="rounded-xl border border-dashed border-gray-600 bg-[#030712]/80 px-6 py-14 text-center">
              <div className="mb-3 text-3xl" aria-hidden>
                🔍
              </div>
              <p className="text-base font-medium leading-relaxed text-gray-300">
                Run a search to see synonyms here.
              </p>
            </div>
          )}
        </section>
      </div>
    </div>
  )
}

export default App

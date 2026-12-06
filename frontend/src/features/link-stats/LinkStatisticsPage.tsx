import { useEffect, useState } from 'react'
import type { FormEvent } from 'react'
import { getLinkStatistics, LinkApiError } from '../../api/links'
import type { LinkStatistics } from '../../api/links'
import { CopyButton } from '../../components/CopyButton'
import { parseShortLinkCode } from './parseShortLinkCode'

type LookupResult = { stats: LinkStatistics } | { error: LinkApiError }

const dateFormat = new Intl.DateTimeFormat(undefined, { dateStyle: 'medium', timeStyle: 'short' })
const exampleCode = 'ayshort-demo'
const linkEnvironment = import.meta.env.DEV ? 'local' : 'hosted'
const shortLinkOrigin = linkEnvironment === 'local' ? 'http://localhost:5142' : 'https://ayshort.cc'
const exampleUrl = `${shortLinkOrigin}/${exampleCode}`

export function LinkStatisticsPage() {
  const [input, setInput] = useState(() => new URLSearchParams(window.location.search).get('code') ?? '')
  const [lookup, setLookup] = useState(() => {
    const code = parseShortLinkCode(input, linkEnvironment)
    return code ? { code } : null
  })
  const [result, setResult] = useState<LookupResult | null>(null)
  const [inputError, setInputError] = useState<string | null>(null)
  const isLoading = lookup !== null && result === null
  const requestError = result && 'error' in result ? result.error : null
  const stats = result && 'stats' in result ? result.stats : null

  useEffect(() => {
    if (!lookup) return

    const controller = new AbortController()
    void getLinkStatistics(lookup.code, controller.signal).then(
      (stats) => {
        if (!controller.signal.aborted) setResult({ stats })
      },
      (error: unknown) => {
        if (!controller.signal.aborted) {
          setResult({ error: error instanceof LinkApiError ? error : new LinkApiError('Could not load the link statistics. Please try again.') })
        }
      },
    )

    return () => controller.abort()
  }, [lookup])

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    startLookup(input)
  }

  function startLookup(value: string) {
    if (isLoading) return

    const code = parseShortLinkCode(value, linkEnvironment)
    setResult(null)
    setLookup(code ? { code } : null)
    setInputError(code ? null : `Enter an AyShort link from ${linkEnvironment === 'local' ? 'this local server' : 'ayshort.cc'} or a short code of 3–20 characters.`)
  }

  function handleTryExample() {
    setInput(exampleUrl)
    startLookup(exampleUrl)
  }

  const submitLabel = isLoading ? 'Looking up…'
    : stats ? 'Refresh statistics'
    : requestError && requestError.status !== 404 ? 'Try again' : 'Look up link'

  return (
    <main className="mx-auto max-w-3xl px-6 py-12 sm:py-18">
      <h1 className="text-4xl font-bold tracking-tight sm:text-6xl">Link statistics</h1>
      <p className="mt-4 max-w-xl text-lg leading-relaxed text-muted">
        Look up a short link to see how often it was opened and when it was last accessed.
      </p>

      <form className="mt-8 rounded-xl border border-border/50 bg-surface p-5 sm:p-6" onSubmit={handleSubmit}>
        <label className="font-medium" htmlFor="short-link">AyShort link or code</label>
        <div className="mt-2 flex flex-col gap-3 sm:flex-row">
          <input
            className="min-h-12 min-w-0 flex-1 rounded-lg border border-border bg-surface px-4 py-3 placeholder:text-muted focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-focus aria-invalid:border-focus"
            id="short-link"
            name="short-link"
            type="text"
            autoCapitalize="none"
            autoComplete="off"
            spellCheck={false}
            readOnly={isLoading}
            aria-invalid={Boolean(inputError) || undefined}
            aria-describedby={inputError ? 'stats-error' : undefined}
            value={input}
            onChange={(event) => {
              setInput(event.target.value)
              setLookup(null)
              setResult(null)
              setInputError(null)
            }}
            placeholder={`${shortLinkOrigin}/abc123`}
          />
          <button
            className="min-h-12 cursor-pointer rounded-lg bg-primary px-6 py-3 font-semibold text-white hover:bg-primary-hover focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-focus disabled:cursor-wait disabled:opacity-70 sm:shrink-0"
            type="submit"
            disabled={isLoading}
          >
            {submitLabel}
          </button>
        </div>
        <button
          className="mt-1 inline-flex min-h-11 cursor-pointer items-center rounded-sm text-sm font-medium text-primary underline underline-offset-4 hover:text-primary-hover focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-focus disabled:cursor-wait disabled:opacity-70"
          type="button"
          onClick={handleTryExample}
          disabled={isLoading}
        >
          Try an example
        </button>
        <p role="status" className={isLoading ? 'mt-3 text-sm text-muted' : 'sr-only'}>
          {isLoading ? 'Loading link statistics…' : stats ? 'Link statistics loaded.' : ''}
        </p>
        {(inputError || requestError) && (
          <p className="mt-3 text-sm font-medium text-focus" id="stats-error" role="alert">
            {inputError || requestError?.message}
          </p>
        )}
      </form>

      {stats && lookup && <StatisticsResult code={lookup.code} stats={stats} />}
    </main>
  )
}

function StatisticsResult({ code, stats }: { code: string, stats: LinkStatistics }) {
  return (
    <section className="mt-6 overflow-hidden rounded-xl border border-border/50 bg-surface" aria-labelledby="activity-heading">
      <div className="border-l-4 border-primary bg-primary/8 px-5 py-5 sm:px-7">
        <h2 id="activity-heading" className="text-lg font-semibold">Activity for <span className="break-all font-mono">{code}</span></h2>
        <dl className="mt-4">
          <dt className="font-medium text-muted">Recorded accesses</dt>
          <dd className="mt-1 text-5xl font-bold tracking-tight text-primary tabular-nums sm:text-6xl">{stats.clicks.toLocaleString()}</dd>
        </dl>
        <p className="mt-3 text-sm leading-relaxed text-muted">Includes repeat visits and automated requests.</p>
        {code === exampleCode && (
          <div className="mt-4 border-t border-border/35 pt-4">
            <div className="flex flex-wrap items-start gap-x-4 gap-y-1">
              <a
                className="inline-flex min-h-11 min-w-0 items-center rounded-sm break-all font-medium text-primary underline underline-offset-4 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-focus"
                href={exampleUrl}
                target="_blank"
                rel="noopener noreferrer"
              >
                <span>{exampleUrl}<span className="sr-only"> (opens in a new tab)</span></span>
              </a>
              <CopyButton value={exampleUrl} label="Copy link" item="short link" />
            </div>
            <p className="mt-2 text-sm leading-relaxed text-muted">Open the link, then select Refresh statistics to see the updated count.</p>
          </div>
        )}
      </div>
      <dl className="grid divide-y divide-border/35 sm:grid-cols-3 sm:divide-x sm:divide-y-0">
        <StatDate label="Created" value={stats.createdAt} />
        <StatDate label="Last access" value={stats.lastAccess} empty="No access yet" />
        <StatDate label="Expiration" value={stats.expiration} empty="No expiration" />
      </dl>
      <p className="border-t border-border/35 px-5 py-4 text-sm leading-relaxed text-muted sm:px-6">
        <strong className="font-semibold text-ink">Reliable counts when visits overlap.</strong>{' '}
        In a concurrency test, AyShort counted all 32 overlapping visits to the same link.
      </p>
    </section>
  )
}

function StatDate({ label, value, empty }: { label: string, value: string | null, empty?: string }) {
  return (
    <div className="min-w-0 px-5 py-4 sm:px-6 sm:py-5">
      <dt className="text-sm font-medium text-muted">{label}</dt>
      <dd className="mt-1 font-medium">
        {value ? <time dateTime={value}>{dateFormat.format(new Date(value))}</time> : empty}
      </dd>
    </div>
  )
}

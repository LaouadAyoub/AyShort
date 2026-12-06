import { useState } from 'react'
import type { FormEvent } from 'react'
import { createShortLink, LinkApiError } from './api/links'
import type { CreateShortUrlResult } from './api/links'
import { ShortLinkResult } from './features/create-link/ShortLinkResult'
import { LinkStatisticsPage } from './features/link-stats/LinkStatisticsPage'
import { McpIntegrationPage } from './features/mcp-integration/McpIntegrationPage'

const projectReadmeUrl = 'https://github.com/LaouadAyoub/AyShort#readme'
const profileLink = 'inline-flex min-h-8 items-center rounded-sm text-sm text-primary underline decoration-primary/45 underline-offset-3 hover:text-primary-hover hover:decoration-current focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-focus'

function App() {
  const path = window.location.pathname.replace(/\/$/, '')
  const isStatsPage = path === '/stats'
  const isMcpPage = path === '/mcp-integration'
  const navLink = 'inline-flex min-h-11 items-center rounded-md px-3 text-sm font-medium hover:bg-surface focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-focus aria-[current=page]:bg-surface aria-[current=page]:text-primary aria-[current=page]:underline aria-[current=page]:underline-offset-4'

  return (
    <>
      <header className="mx-auto flex max-w-3xl flex-wrap items-center justify-between gap-x-4 gap-y-1 px-6 pt-5">
        <a className="inline-flex min-h-11 items-center rounded-sm text-lg font-bold tracking-tight focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-focus" href="/">
          AyShort<span aria-hidden="true" className="text-focus">.</span>
        </a>
        <nav className="flex flex-wrap gap-1" aria-label="Main">
          <a className={navLink} href="/" aria-current={!isStatsPage && !isMcpPage ? 'page' : undefined}>Shorten</a>
          <a className={navLink} href="/stats" aria-current={isStatsPage ? 'page' : undefined}>Link statistics</a>
          <a className={navLink} href="/mcp-integration" aria-current={isMcpPage ? 'page' : undefined}>MCP integration</a>
        </nav>
      </header>
      {isStatsPage && <LinkStatisticsPage />}
      {isMcpPage && <McpIntegrationPage />}
      {!isStatsPage && !isMcpPage && <CreateLinkPage />}
    </>
  )
}

function CreateLinkPage() {
  const [url, setUrl] = useState('')
  const [result, setResult] = useState<CreateShortUrlResult | null>(null)
  const [isSubmitting, setIsSubmitting] = useState(false)
  const [error, setError] = useState<LinkApiError | null>(null)

  function handleTryExample() {
    setUrl(projectReadmeUrl)
    setResult(null)
    setError(null)
  }

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (isSubmitting) return

    setIsSubmitting(true)
    setResult(null)
    setError(null)
    try {
      const createdLink = await createShortLink(url)
      setResult(createdLink)
    } catch (error) {
      setError(error instanceof LinkApiError ? error : new LinkApiError('Something went wrong. Please try again.'))
    } finally {
      setIsSubmitting(false)
    }
  }

  return (
    <main className="mx-auto max-w-3xl px-6 py-16 sm:py-24">
      <h1 className="text-5xl font-bold tracking-tight sm:text-7xl">AyShort</h1>
      <p className="mt-4 max-w-xl text-lg leading-relaxed text-muted">
        Turn a long URL into a short link that is easy to share.
      </p>

      <form className="mt-10 flex flex-col gap-4" onSubmit={handleSubmit}>
        <label className="font-medium" htmlFor="url">Long URL</label>
        <input
          className="min-h-12 w-full rounded-lg border border-border bg-surface px-4 py-3 text-ink placeholder:text-muted focus-visible:outline-2 focus-visible:outline-offset-4 focus-visible:outline-focus"
          id="url"
          name="url"
          type="url"
          required
          disabled={isSubmitting}
          aria-invalid={error?.status === 400 || undefined}
          aria-describedby={error ? 'link-error' : undefined}
          value={url}
          onChange={(event) => setUrl(event.target.value)}
          placeholder="https://example.com/your-long-link"
        />
        <div className="flex flex-col gap-2 sm:flex-row sm:items-center sm:gap-4">
          <button
            className="min-h-12 w-full cursor-pointer rounded-lg bg-primary px-6 py-3 font-semibold text-white hover:bg-primary-hover focus-visible:outline-2 focus-visible:outline-offset-4 focus-visible:outline-focus disabled:cursor-wait disabled:opacity-70 sm:w-auto"
            type="submit"
            disabled={isSubmitting}
          >
            {isSubmitting ? 'Shortening…' : 'Shorten'}
          </button>
          <button
            className="min-h-11 cursor-pointer self-start rounded-sm px-2 text-sm font-medium text-primary underline underline-offset-4 hover:text-primary-hover focus-visible:outline-2 focus-visible:outline-offset-4 focus-visible:outline-focus disabled:cursor-wait disabled:opacity-70 sm:self-auto"
            type="button"
            onClick={handleTryExample}
            disabled={isSubmitting}
          >
            Try an example
          </button>
        </div>
        {isSubmitting && <p role="status">Creating your short link…</p>}
        {error && <p id="link-error" role="alert">{error.message}</p>}
      </form>
      {result && (
        <ShortLinkResult key={result.shortUrl} shortUrl={result.shortUrl} code={result.code} />
      )}

      <section className="mt-12 border-t border-border/40 pt-6" aria-labelledby="about-heading">
        <h2 id="about-heading" className="text-lg font-semibold">About AyShort</h2>
        <p className="mt-2 max-w-xl leading-relaxed text-muted">
          AyShort is a portfolio project that makes long web addresses easier to share.
          It brings together this web page, a service that saves short links and sends
          visitors to the original page, and tests that check those steps.
        </p>
        <div className="mt-2 flex flex-wrap items-center gap-x-6">
          <a
            className="inline-flex min-h-11 items-center rounded-sm text-sm font-medium text-primary underline underline-offset-4 hover:text-primary-hover focus-visible:outline-2 focus-visible:outline-offset-4 focus-visible:outline-focus"
            href="/mcp-integration"
          >
            See AyShort in ChatGPT
          </a>
          <a
            className="inline-flex min-h-11 items-center gap-2 rounded-sm text-sm font-medium text-primary underline underline-offset-4 hover:text-primary-hover focus-visible:outline-2 focus-visible:outline-offset-4 focus-visible:outline-focus"
            href={projectReadmeUrl}
          >
            <svg className="size-5 shrink-0" viewBox="0 0 24 24" fill="currentColor" aria-hidden="true">
              <path d="M12 .297c-6.63 0-12 5.373-12 12 0 5.303 3.438 9.8 8.205 11.385.6.113.82-.258.82-.577 0-.285-.01-1.04-.015-2.04-3.338.724-4.043-1.61-4.043-1.61-.546-1.387-1.333-1.756-1.333-1.756-1.09-.745.083-.729.083-.729 1.205.084 1.838 1.236 1.838 1.236 1.07 1.835 2.809 1.305 3.495.998.108-.776.418-1.305.762-1.605-2.665-.3-5.466-1.334-5.466-5.931 0-1.31.469-2.38 1.236-3.22-.124-.303-.536-1.524.117-3.176 0 0 1.008-.322 3.301 1.23a11.5 11.5 0 0 1 3.003-.403c1.02.005 2.047.138 3.006.403 2.291-1.552 3.297-1.23 3.297-1.23.653 1.653.242 2.873.118 3.176.77.84 1.235 1.911 1.235 3.22 0 4.609-2.804 5.628-5.475 5.922.43.372.823 1.102.823 2.222 0 1.606-.015 2.898-.015 3.293 0 .322.216.694.825.576C20.565 22.092 24 17.6 24 12.297c0-6.627-5.373-12-12-12" />
            </svg>
            View source and documentation
          </a>
        </div>
        <div className="mt-5 flex max-w-sm items-center gap-4 rounded-xl border border-border/40 bg-surface p-4 sm:max-w-[26rem] sm:gap-5 sm:p-5">
          <img
            src="/ayoub-laouad.png"
            alt="Portrait of Ayoub Laouad"
            width="420"
            height="475"
            loading="lazy"
            className="size-20 shrink-0 rounded-lg object-cover object-[center_25%] sm:size-24"
          />
          <div className="min-w-0">
            <h3 className="leading-6"><span className="text-muted">Built by</span> Ayoub Laouad</h3>
            <div className="flex flex-wrap gap-x-4">
              <a className={profileLink} href="https://www.linkedin.com/in/laouad-ayoub/">LinkedIn</a>
              <a className={profileLink} href="https://github.com/LaouadAyoub">GitHub</a>
            </div>
            <div className="flex flex-wrap items-center gap-x-3">
              <span className="text-sm text-muted">CV (PDF)</span>
              <a className={profileLink} href="/cv-ayoub-laouad-en.pdf" download="CV-Ayoub-Laouad-EN.pdf" aria-label="Download English CV (PDF)">English</a>
              <a className={profileLink} href="/cv-ayoub-laouad-fr.pdf" download="CV-Ayoub-Laouad-FR.pdf" lang="fr" aria-label="Télécharger le CV en français (PDF)">Français</a>
            </div>
          </div>
        </div>
      </section>
    </main>
  )
}

export default App

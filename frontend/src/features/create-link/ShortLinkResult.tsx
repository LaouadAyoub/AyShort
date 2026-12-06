import { CopyButton } from '../../components/CopyButton'

type ShortLinkResultProps = {
  shortUrl: string
  code: string
}

export function ShortLinkResult({ shortUrl, code }: ShortLinkResultProps) {
  return (
    <section className="mt-8 rounded-lg border border-border bg-surface p-6" aria-labelledby="result-heading">
      <h2 id="result-heading" className="font-semibold">Your short link</h2>
      <a className="mt-2 block break-all text-primary underline underline-offset-4 focus-visible:outline-2 focus-visible:outline-offset-4 focus-visible:outline-focus" href={shortUrl}>
        {shortUrl}
      </a>
      <div className="mt-4 flex flex-wrap items-start gap-x-3 gap-y-1">
        <CopyButton value={shortUrl} label="Copy link" item="short link" />
        <a
          className="inline-flex min-h-11 items-center rounded-sm text-sm font-medium text-primary underline underline-offset-4 focus-visible:outline-2 focus-visible:outline-offset-4 focus-visible:outline-focus"
          href={`/stats?code=${encodeURIComponent(code)}`}
        >
          View statistics
        </a>
      </div>
    </section>
  )
}

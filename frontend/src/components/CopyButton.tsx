import { useState } from 'react'

export function CopyButton({ value, label, item }: { value: string, label: string, item: string }) {
  const [copyStatus, setCopyStatus] = useState<'idle' | 'copying' | 'copied' | 'error'>('idle')

  async function handleCopy() {
    if (copyStatus === 'copying') return

    setCopyStatus('copying')
    try {
      if (!navigator.clipboard?.writeText) {
        throw new Error('Clipboard unavailable')
      }
      await navigator.clipboard.writeText(value)
      setCopyStatus('copied')
    } catch {
      setCopyStatus('error')
    }
  }

  return (
    <div>
      <button
        className="inline-flex min-h-11 cursor-pointer items-center gap-2 rounded-lg border border-border px-3 py-2 text-sm font-medium text-primary hover:bg-canvas focus-visible:outline-2 focus-visible:outline-offset-4 focus-visible:outline-focus disabled:cursor-wait disabled:opacity-60"
        type="button"
        onClick={handleCopy}
        disabled={copyStatus === 'copying'}
      >
        <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.5" aria-hidden="true">
          {copyStatus === 'copied' ? (
            <path d="m5 12 4 4L19 6" />
          ) : (
            <>
              <rect x="8" y="8" width="12" height="12" rx="2" />
              <path d="M16 8V6a2 2 0 0 0-2-2H6a2 2 0 0 0-2 2v8a2 2 0 0 0 2 2h2" />
            </>
          )}
        </svg>
        {copyStatus === 'copying' ? 'Copying…' : copyStatus === 'copied' ? 'Copied!' : label}
      </button>
      <p className={copyStatus === 'error' ? 'mt-2 text-sm' : 'sr-only'} role="status">
        {copyStatus === 'copied' && `Copied the ${item} to the clipboard.`}
        {copyStatus === 'error' && `Could not copy the ${item}. Select and copy the text manually, or try again.`}
      </p>
    </div>
  )
}

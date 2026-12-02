const codePattern = /^[a-zA-Z0-9_-]{3,20}$/
const shortLinkOrigins = {
  local: ['http://localhost:5142', 'http://127.0.0.1:5142'],
  hosted: ['https://ayshort.cc', 'https://ayshort-api.onrender.com'],
}

export function parseShortLinkCode(input: string, environment: keyof typeof shortLinkOrigins): string | null {
  const value = input.trim()
  if (codePattern.test(value)) return value

  const url = URL.canParse(value) ? new URL(value) : null
  if (!url || !shortLinkOrigins[environment].includes(url.origin) || url.username || url.password) return null

  const code = url.pathname.slice(1).replace(/\/$/, '')
  return codePattern.test(code) ? code : null
}

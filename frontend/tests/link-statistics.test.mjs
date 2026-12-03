import assert from 'node:assert/strict'
import { afterEach, mock, test } from 'node:test'
import { getLinkStatistics, LinkApiError } from '../src/api/links.ts'
import { parseShortLinkCode } from '../src/features/link-stats/parseShortLinkCode.ts'

afterEach(() => mock.restoreAll())

test('accepts a code, a public short URL and a local short URL', () => {
  assert.equal(parseShortLinkCode('  Ab_c-12  ', 'hosted'), 'Ab_c-12')
  assert.equal(parseShortLinkCode('https://ayshort.cc/Ab_c-12?source=copy', 'hosted'), 'Ab_c-12')
  assert.equal(parseShortLinkCode('http://localhost:5142/aB3', 'local'), 'aB3')
})

test('rejects invalid codes, unrelated hosts, and paths that are not short links', () => {
  for (const input of ['', 'ab', 'a'.repeat(21), 'https://ayshort.cc/links/abc123/stats',
    'https://ayshort.cc.example.com/abc123', 'https://app.ayshort.cc/stats']) {
    assert.equal(parseShortLinkCode(input, 'hosted'), null, input)
  }
})

test('rejects full URLs from the other environment', () => {
  assert.equal(parseShortLinkCode('http://localhost:5142/abc123', 'hosted'), null)
  assert.equal(parseShortLinkCode('https://ayshort.cc/abc123', 'local'), null)
})

test('loads statistics through the API proxy and preserves zero and missing dates', async () => {
  const statistics = { createdAt: '2026-12-02T10:00:00Z', clicks: 0, lastAccess: null, expiration: null }
  const controller = new AbortController()
  mock.method(globalThis, 'fetch', async (path, options) => {
    assert.equal(path, '/api/links/Ab_c-12/stats')
    assert.equal(options.signal, controller.signal)
    assert.equal(options.cache, 'no-store')
    return Response.json(statistics)
  })

  assert.deepEqual(await getLinkStatistics('Ab_c-12', controller.signal), statistics)
})

test('reports an unknown link separately from a service failure', async () => {
  let status = 404
  mock.method(globalThis, 'fetch', async () => Response.json({ detail: 'Internal details' }, { status }))

  await assert.rejects(getLinkStatistics('abc123'), {
    status: 404, message: 'No short link found for that code. Check it and try again.',
  })
  status = 503
  await assert.rejects(getLinkStatistics('abc123'), {
    status: 503, message: 'The service is unavailable. Please try again.',
  })
})

test('rejects malformed stats before they reach the date and counter UI', async () => {
  mock.method(globalThis, 'fetch', async () => Response.json({
    createdAt: 'not a date', clicks: 3, lastAccess: null, expiration: null,
  }))

  await assert.rejects(getLinkStatistics('abc123'), LinkApiError)
})

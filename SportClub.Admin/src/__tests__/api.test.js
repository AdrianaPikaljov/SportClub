// API kliendi (api.js) testid. fetch on asendatud mockiga.
// Negatiivsed testid: kui API lükkab andmed tagasi või vastus on vales formaadis,
// peab rakendus näitama arusaadavat viga (ApiError), mitte kokku jooksma.
import { afterEach, describe, expect, it, vi } from 'vitest'
import { api, ApiError, formatDate, formatDateTime } from '../api.js'

function mockFetch(status, body, contentType = 'application/json') {
  globalThis.fetch = vi.fn().mockResolvedValue(new Response(body, { status, headers: { 'Content-Type': contentType } }))
}

afterEach(() => vi.restoreAllMocks())

describe('api()', () => {
  it('õige vastus tagastab andmed', async () => {
    mockFetch(200, JSON.stringify([{ id: 1, name: 'Jooga' }]))
    await expect(api('/api/types')).resolves.toEqual([{ id: 1, name: 'Jooga' }])
  })

  it('NEGATIIVNE: 400 ValidationProblemDetails → ApiError koos väljade vigadega', async () => {
    mockFetch(400, JSON.stringify({ title: 'One or more validation errors occurred.', status: 400,
      errors: { Capacity: ['Kohtade arv peab olema 1–200.'] } }), 'application/problem+json')

    const err = await api('/api/sessions', { method: 'POST', body: { capacity: 0 } }).catch((e) => e)
    expect(err).toBeInstanceOf(ApiError)
    expect(err.status).toBe(400)
    expect(err.message).toContain('Kohtade arv peab olema 1–200.')
  })

  it('NEGATIIVNE: vastus pole JSON (nt HTML veaileht) → ApiError, mitte SyntaxError', async () => {
    mockFetch(502, '<html><body>Bad Gateway</body></html>', 'text/html')

    const err = await api('/api/types').catch((e) => e)
    expect(err).toBeInstanceOf(ApiError)
    expect(err).not.toBeInstanceOf(SyntaxError)
    expect(err.status).toBe(502)
  })

  it('NEGATIIVNE: API ei vasta (võrguviga) → ApiError staatusega 0', async () => {
    globalThis.fetch = vi.fn().mockRejectedValue(new TypeError('Failed to fetch'))

    const err = await api('/api/types').catch((e) => e)
    expect(err).toBeInstanceOf(ApiError)
    expect(err.status).toBe(0)
  })
})

describe('Kuupäevade vormindamine', () => {
  it('õige kuju vormindatakse', () => {
    expect(formatDate('2026-12-03')).toBe('03.12.2026')
    expect(formatDateTime('2026-12-03 18:00')).toMatch(/03\.12\.2026 18:00$/)
  })

  it.each(['vigane', '03.12.2026', '2026-12', null, undefined, 42, {}])(
    'NEGATIIVNE: vale kujuga %j ei anna "Invalid Date"/"undefined" ega jookse kokku', (value) => {
      expect(() => formatDateTime(value)).not.toThrow()
      expect(formatDateTime(value)).not.toMatch(/Invalid|undefined|NaN/)
      expect(formatDate(value)).not.toMatch(/Invalid|undefined|NaN/)
    })
})

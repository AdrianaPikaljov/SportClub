// Kasutajaliidese test: sisselogimisvorm.
// Negatiivne test: vigase e-postiga vormi ei saadeta API-sse ja kasutaja näeb veateadet.
import { afterEach, describe, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import Login from '../pages/Login.jsx'
import { PrefsProvider } from '../i18n.jsx'

function renderLogin(onLogin = vi.fn()) {
  const utils = render(<PrefsProvider><Login onLogin={onLogin} /></PrefsProvider>)
  const [email, password] = utils.container.querySelectorAll('input')
  const submit = utils.container.querySelector('button.btn.primary')
  return { ...utils, email, password, submit, onLogin }
}

afterEach(() => {
  cleanup()
  vi.restoreAllMocks()
  localStorage.clear()
})

describe('Sisselogimise vorm', () => {
  it('õiged andmed saadetakse API-sse ja admin logitakse sisse', async () => {
    globalThis.fetch = vi.fn().mockResolvedValue(new Response(JSON.stringify({ token: 't', role: 'Admin', name: 'Admin' }), { status: 200 }))
    const { email, password, submit, onLogin } = renderLogin()

    fireEvent.change(email, { target: { value: 'admin@sportclub.ee' } })
    fireEvent.change(password, { target: { value: 'Admin123!' } })
    fireEvent.click(submit)

    await waitFor(() => expect(onLogin).toHaveBeenCalledWith({ name: 'Admin', role: 'Admin' }))
    expect(globalThis.fetch).toHaveBeenCalledTimes(1)
  })

  it('NEGATIIVNE: vigane e-post ja tühi parool → veateated, päringut ei tehta', async () => {
    globalThis.fetch = vi.fn()
    const { email, password, submit, onLogin } = renderLogin()

    fireEvent.change(email, { target: { value: 'pole-email' } })
    fireEvent.change(password, { target: { value: '' } })
    fireEvent.click(submit)

    expect(await screen.findByText('Sisesta korrektne e-post.')).toBeTruthy()
    expect(screen.getByText('Parool on kohustuslik.')).toBeTruthy()
    expect(globalThis.fetch).not.toHaveBeenCalled()
    expect(onLogin).not.toHaveBeenCalled()
  })

  it('NEGATIIVNE: API lükkab parooli tagasi (401) → viga näidatakse, sisse ei logita', async () => {
    globalThis.fetch = vi.fn().mockResolvedValue(new Response(
      JSON.stringify({ title: 'Autentimine ebaõnnestus', status: 401, detail: 'Vale e-post või parool.' }), { status: 401 }))
    const { email, password, submit, onLogin } = renderLogin()

    fireEvent.change(email, { target: { value: 'admin@sportclub.ee' } })
    fireEvent.change(password, { target: { value: 'vale' } })
    fireEvent.click(submit)

    expect(await screen.findByText('Vale e-post või parool.')).toBeTruthy()
    expect(onLogin).not.toHaveBeenCalled()
  })

  it('NEGATIIVNE: klient (mitte admin) ei pääse admin-liidesesse', async () => {
    globalThis.fetch = vi.fn().mockResolvedValue(new Response(JSON.stringify({ token: 't', role: 'Client', name: 'Mari' }), { status: 200 }))
    const { email, password, submit, onLogin } = renderLogin()

    fireEvent.change(email, { target: { value: 'klient@sportclub.ee' } })
    fireEvent.change(password, { target: { value: 'Klient123!' } })
    fireEvent.click(submit)

    await waitFor(() => expect(globalThis.fetch).toHaveBeenCalled())
    expect(onLogin).not.toHaveBeenCalled()
    expect(localStorage.getItem('token')).toBeNull()
  })
})

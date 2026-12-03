// Frontendi valideerimise testid. Iga positiivse testi kõrval on NEGATIIVNE vastandtest:
// see läheb läbi, kui valed või vales formaadis andmed lükatakse tagasi (vorm ei saadeta API-sse).
import { describe, expect, it } from 'vitest'
import {
  isValidDate, isValidTime, validateLogin, validatePlan, validateSession, validateTrainer, validateType
} from '../validation.js'

const NOW = new Date(2026, 11, 3, 12, 0) // 03.12.2026 12:00

describe('Sisselogimine', () => {
  it('õiged andmed lähevad läbi', () => {
    expect(validateLogin({ email: 'admin@sportclub.ee', password: 'Admin123!' })).toEqual({})
  })

  it.each([
    ['pole-email', 'x'],
    ['admin@sportclub', 'x'],
    ['admin @sportclub.ee', 'x'],
    ['', ''],
    [null, null],
    [123, {}]
  ])('NEGATIIVNE: vigane e-post %j / parool %j lükatakse tagasi', (email, password) => {
    const v = validateLogin({ email, password })
    expect(v.email).toBe('login.badEmail')
  })

  it('NEGATIIVNE: puuduv vorm (undefined) ei jookse kokku', () => {
    expect(() => validateLogin(undefined)).not.toThrow()
    expect(Object.keys(validateLogin(undefined))).toEqual(['email', 'password'])
  })
})

describe('Treening (tunniplaan)', () => {
  const ok = { typeId: '1', trainerId: '2', date: '2026-12-10', time: '18:00', durationMinutes: 60, capacity: 12 }

  it('õiged andmed lähevad läbi', () => {
    expect(validateSession(ok, NOW)).toEqual({})
  })

  it.each([
    ['date', '27.11.2026', 'sessions.v.date'],
    ['date', '2026-02-30', 'sessions.v.date'], // kuupäeva pole olemas
    ['date', '2026-12-01', 'sessions.v.past'], // minevik
    ['time', '25:99', 'sessions.v.time'],
    ['time', '18.00', 'sessions.v.time'],
    ['typeId', '', 'sessions.v.type'],
    ['typeId', 'jooga', 'sessions.v.type'],
    ['trainerId', -1, 'sessions.v.trainer'],
    ['durationMinutes', 1000, 'sessions.v.duration'],
    ['durationMinutes', NaN, 'sessions.v.duration'], // tühi number-väli annab NaN
    ['durationMinutes', 60.5, 'sessions.v.duration'],
    ['capacity', 0, 'sessions.v.capacity'],
    ['capacity', '12abc', 'sessions.v.capacity']
  ])('NEGATIIVNE: %s = %j lükatakse tagasi', (field, value, expected) => {
    const v = validateSession({ ...ok, [field]: value }, NOW)
    expect(Object.values(v)).toContain(expected)
  })
})

describe('Kuupäev ja kellaaeg', () => {
  it('õiged väärtused', () => {
    expect(isValidDate('2028-02-29')).toBe(true) // liigaasta
    expect(isValidTime('23:59')).toBe(true)
  })

  it.each(['2026-02-29', '2026-13-01', '26-12-01', '', null, 20261201])('NEGATIIVNE: kuupäev %j on vigane', (d) => {
    expect(isValidDate(d)).toBe(false)
  })

  it.each(['24:00', '12:60', '1:00', 'kell 6', undefined])('NEGATIIVNE: kellaaeg %j on vigane', (t) => {
    expect(isValidTime(t)).toBe(false)
  })
})

describe('Kuukaardi tariif', () => {
  const ok = { name: '8 külastust', visits: 8, days: 30, price: 39.9 }

  it('õiged andmed lähevad läbi', () => {
    expect(validatePlan(ok)).toEqual({})
  })

  it.each([
    ['name', ' ', 'plans.v.name'],
    ['name', 'x'.repeat(61), 'plans.v.name'],
    ['name', null, 'plans.v.name'], // enne parandust: TypeError (null.trim)
    ['visits', 0, 'plans.v.visits'],
    ['visits', 2.5, 'plans.v.visits'],
    ['days', 366, 'plans.v.days'],
    ['price', -1, 'plans.v.price'],
    ['price', 'tasuta', 'plans.v.price'],
    ['price', NaN, 'plans.v.price']
  ])('NEGATIIVNE: %s = %j lükatakse tagasi', (field, value, expected) => {
    expect(validatePlan({ ...ok, [field]: value })[field]).toBe(expected)
  })
})

describe('Treener', () => {
  const ok = { name: 'Mari Tamm', specialty: 'Jooga', email: 'mari@sportclub.ee', phone: '+372 5555 1234', password: 'Treener123', description: '' }

  it('õiged andmed lähevad läbi (uus ja muutmine ilma paroolita)', () => {
    expect(validateTrainer(ok, true)).toEqual({})
    expect(validateTrainer({ ...ok, password: '' }, false)).toEqual({})
  })

  it.each([
    ['name', 'M', 'trainers.v.name'],
    ['name', 'x'.repeat(101), 'trainers.v.name'],
    ['specialty', '', 'trainers.v.specialty'],
    ['specialty', 'x'.repeat(61), 'trainers.v.specialty'],
    ['email', 'mari.sportclub.ee', 'trainers.v.email'],
    ['phone', 'helista mulle', 'trainers.v.phone'],
    ['password', 'lühike', 'trainers.v.password'],
    ['description', 'x'.repeat(1001), 'common.tooLong']
  ])('NEGATIIVNE: %s = %j lükatakse tagasi', (field, value, expected) => {
    expect(validateTrainer({ ...ok, [field]: value }, true)[field]).toBe(expected)
  })

  it('NEGATIIVNE: uus treener ilma paroolita lükatakse tagasi', () => {
    expect(validateTrainer({ ...ok, password: '' }, true).password).toBe('trainers.v.password')
  })
})

describe('Treeningutüüp', () => {
  it('õiged andmed lähevad läbi', () => {
    expect(validateType({ name: 'Jooga', description: 'Rahulik' })).toEqual({})
  })

  it.each([
    [{ name: 'J' }, 'name'],
    [{ name: '   ' }, 'name'],
    [{ name: 'x'.repeat(61) }, 'name'],
    [{ name: undefined }, 'name'],
    [{ name: 'Jooga', description: 'x'.repeat(1001) }, 'description']
  ])('NEGATIIVNE: %j lükatakse tagasi', (form, field) => {
    expect(validateType(form)).toHaveProperty(field)
  })
})

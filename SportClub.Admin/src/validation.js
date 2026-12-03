// Kliendipoolne valideerimine. Funktsioonid on puhtad (ei sõltu Reactist), nii et neid saab testida (validation.test.js).
// Tagastavad objekti { väli: 'i18n võti' }. Tühi objekt = andmed on korras.
// Reeglid on samad, mis API DTO-des (SportClub.Core/Dtos/Dtos.cs), et vigane päring ei jõuakski serverini.

const EMAIL = /^[^\s@]+@[^\s@]+\.[^\s@]+$/
const PHONE = /^\+?[0-9 -]{5,30}$/

/** Teeb väärtusest teksti. null, undefined, objektid jms → ''. */
const str = (v) => (typeof v === 'string' ? v : typeof v === 'number' && Number.isFinite(v) ? String(v) : '')

/** Kas väärtus on täisarv vahemikus min..max (ka "12" tekstina). */
function intInRange(v, min, max) {
  if (v === null || v === undefined || v === '' || typeof v === 'boolean') return false
  const n = typeof v === 'number' ? v : /^-?\d+$/.test(String(v).trim()) ? Number(v) : NaN
  return Number.isInteger(n) && n >= min && n <= max
}

/** Kas väärtus on arv vahemikus min..max. */
function numberInRange(v, min, max) {
  if (v === null || v === undefined || v === '' || typeof v === 'boolean') return false
  const n = typeof v === 'number' ? v : /^-?\d+([.,]\d+)?$/.test(String(v).trim()) ? Number(String(v).replace(',', '.')) : NaN
  return Number.isFinite(n) && n >= min && n <= max
}

/** AAAA-KK-PP, mis on päriselt olemas (2026-02-30 ei ole). */
export function isValidDate(text) {
  const s = str(text)
  const m = /^(\d{4})-(\d{2})-(\d{2})$/.exec(s)
  if (!m) return false
  const [y, mo, d] = [Number(m[1]), Number(m[2]), Number(m[3])]
  const date = new Date(y, mo - 1, d)
  return date.getFullYear() === y && date.getMonth() === mo - 1 && date.getDate() === d
}

/** TT:MM, tunnid 00–23 ja minutid 00–59. */
export function isValidTime(text) {
  const m = /^(\d{2}):(\d{2})$/.exec(str(text))
  return !!m && Number(m[1]) <= 23 && Number(m[2]) <= 59
}

export function isValidEmail(text) {
  const s = str(text).trim()
  return s.length <= 200 && EMAIL.test(s)
}

export function validateLogin(form) {
  const f = form || {}
  const v = {}
  if (!isValidEmail(f.email)) v.email = 'login.badEmail'
  if (!str(f.password)) v.password = 'login.noPassword'
  return v
}

export function validateSession(form, now = new Date()) {
  const f = form || {}
  const v = {}
  if (!intInRange(f.typeId, 1, Number.MAX_SAFE_INTEGER)) v.typeId = 'sessions.v.type'
  if (!intInRange(f.trainerId, 1, Number.MAX_SAFE_INTEGER)) v.trainerId = 'sessions.v.trainer'
  if (!isValidDate(f.date)) v.date = 'sessions.v.date'
  if (!isValidTime(f.time)) v.time = 'sessions.v.time'
  else if (!v.date && new Date(`${f.date}T${f.time}`) < now) v.date = 'sessions.v.past'
  if (!intInRange(f.durationMinutes, 15, 240)) v.durationMinutes = 'sessions.v.duration'
  if (!intInRange(f.capacity, 1, 200)) v.capacity = 'sessions.v.capacity'
  return v
}

export function validatePlan(form) {
  const f = form || {}
  const v = {}
  const name = str(f.name).trim()
  if (name.length < 2 || name.length > 60) v.name = 'plans.v.name'
  if (!intInRange(f.visits, 1, 100)) v.visits = 'plans.v.visits'
  if (!intInRange(f.days, 1, 365)) v.days = 'plans.v.days'
  if (!numberInRange(f.price, 0, 1000)) v.price = 'plans.v.price'
  return v
}

export function validateTrainer(form, isNew) {
  const f = form || {}
  const v = {}
  const name = str(f.name).trim()
  const specialty = str(f.specialty).trim()
  const phone = str(f.phone)
  const password = str(f.password)
  if (name.length < 2 || name.length > 100) v.name = 'trainers.v.name'
  if (!specialty || specialty.length > 60) v.specialty = 'trainers.v.specialty'
  if (!isValidEmail(f.email)) v.email = 'trainers.v.email'
  if (phone && !PHONE.test(phone)) v.phone = 'trainers.v.phone'
  if (isNew && (password.length < 8 || password.length > 100)) v.password = 'trainers.v.password'
  if (!isNew && password && (password.length < 8 || password.length > 100)) v.password = 'trainers.v.password'
  if (str(f.description).length > 1000) v.description = 'common.tooLong'
  return v
}

export function validateType(form) {
  const f = form || {}
  const v = {}
  const name = str(f.name).trim()
  if (name.length < 2 || name.length > 60) v.name = 'types.v.name'
  if (str(f.description).length > 1000) v.description = 'common.tooLong'
  return v
}

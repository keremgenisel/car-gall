import { cleanup, fireEvent, render, screen } from '@testing-library/react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { LocaleProvider } from '../../app/LocaleProvider'
import { ApiError } from '../../shared/api/client'
import { STAFF_ROLES } from '../../shared/api/types'
import { AddStaffForm } from './AddStaffForm'

vi.mock('../../shared/api/identity', () => ({ addStaff: vi.fn() }))

const { addStaff } = await import('../../shared/api/identity')

afterEach(() => {
  cleanup()
  vi.clearAllMocks()
})

function ekran() {
  render(
    <LocaleProvider locale="tr">
      <AddStaffForm onAdded={() => {}} />
    </LocaleProvider>,
  )
}

async function reddet(hata: ApiError) {
  vi.mocked(addStaff).mockRejectedValue(hata)
  ekran()
  fireEvent.submit(screen.getByTestId('add-staff-form').querySelector('form')!)
  await vi.waitFor(() => expect(addStaff).toHaveBeenCalledTimes(1))
}

/**
 * `0035` AC-22 (PM kararı B, 2026-12-01) — formda YERİ olmayan bir alanın hatası genel kutuda basılır. Yerli
 * alanlar formun kendisinden türetilir (`errorKey` alan her alan); liste elle yazılmaz. Önceden kutu yalnız
 * `field === null` iken basılıyordu ve rol, dil ya da şube hatası hiçbir yerde görünmüyordu.
 */
describe('0035/AC-22, AC-31: personel eklemede yeri olmayan alanın hatası genel kutuda; kod ekranda görünmez', () => {
  it.each([
    ['role', 'identity.invalid_role', 'İşlem şu anda tamamlanamadı. Lütfen tekrar deneyin.'],
    ['preferredLocale', 'identity.locale_not_enabled', 'Seçilen dil bu kurulumda etkin değil.'],
    ['branchId', 'identity.branch_not_found', 'Seçilen şube bulunamadı.'],
    ['foo', 'identity.bilinmeyen', 'İşlem şu anda tamamlanamadı. Lütfen tekrar deneyin.'],
  ])('field=%s (%s) kutuda kendi metniyle', async (alan, kod, metin) => {
    await reddet(new ApiError(kod, null, 422, alan))

    const kutu = await screen.findByTestId('add-staff-error')

    expect(kutu.textContent).toBe(metin)
    expect(kutu.textContent).not.toContain('identity.')
    expect(kutu.textContent).not.toContain('422')
  })

  it('ikiz: görünen ad hatası alanında basılır, kutuda değil', async () => {
    await reddet(new ApiError('text.invalid_characters', null, 422, 'displayName'))

    expect(await screen.findByText(/görünmeyen, izin verilmeyen bir karakter/)).toBeTruthy()
    expect(document.getElementById('staff-name-error')).not.toBeNull()
    expect(screen.queryByTestId('add-staff-error')).toBeNull()
  })

  it('ikiz: alansız hata bugünkü gibi kutuda', async () => {
    await reddet(new ApiError('identity.bilinmeyen', null, 422, null))

    expect((await screen.findByTestId('add-staff-error')).textContent).toBe(
      'İşlem şu anda tamamlanamadı. Lütfen tekrar deneyin.',
    )
  })
})

describe('0035/AC-29: personel ekleme formunda rol denetimi bir select ve seçenekleri tam olarak STAFF_ROLES', () => {
  it('seçenekler STAFF_ROLES ile aynı sayı ve değerde; serbest metin alanı yok', () => {
    ekran()

    const rol = document.getElementById('staff-role')

    expect(rol?.tagName).toBe('SELECT')
    expect([...(rol as HTMLSelectElement).options].map((secenek) => secenek.value)).toEqual([
      ...STAFF_ROLES,
    ])
    expect(screen.queryByRole('textbox', { name: /rol/i })).toBeNull()
  })
})

import { StrictMode } from 'react'
import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { LocaleProvider } from '../../../app/LocaleProvider'
import { ApiError } from '../../../shared/api/client'
import type { AdminBranch } from '../../../shared/api/dealershipAdmin'
import { createTranslator } from '../../../shared/i18n/i18n'
import type { AppLocale } from '../../../shared/lib/locale'
import { BranchEditPage } from './BranchEditPage'

/**
 * `0029` **D10** · **D11** — şube formunun yeni kodlarla eşlemesi ve kayıtlı değerin temizliği.
 * Gerçek API client'ı sahtelenmiş hâlde monte edilir (docs/frontend.md § 8.1), StrictMode'da.
 */
vi.mock('../../../shared/api/dealershipAdmin', () => ({
  fetchAdminBranch: vi.fn(),
  openBranch: vi.fn(),
  runBranchAction: vi.fn(),
  saveBranch: vi.fn(),
}))

const { fetchAdminBranch, saveBranch } = await import('../../../shared/api/dealershipAdmin')

const SUBE: AdminBranch = {
  branchId: '0192c000-0000-7000-8000-00000000b001',
  names: { tr: 'Kadıköy Şubesi' },
  addresses: { tr: 'Moda\u0001Cad.', ar: 'شارع' },
  phone: '+902165554433',
  whatsApp: null,
  email: null,
  timeZone: 'Europe/Istanbul',
  slug: 'kadikoy',
  latitude: null,
  longitude: null,
  status: 'Active',
  version: 3,
  openingHours: null,
  specialHours: [
    { from: '2027-01-01', through: '2027-01-01', intervals: [] },
    { from: '2027-04-23', through: '2027-04-23', intervals: [] },
  ],
}

function ekran(locale: AppLocale = 'tr') {
  render(
    <StrictMode>
      <LocaleProvider locale={locale}>
        <BranchEditPage branchId={SUBE.branchId} />
      </LocaleProvider>
    </StrictMode>,
  )
}

function alan(id: string): HTMLInputElement | HTMLTextAreaElement {
  const element = document.getElementById(id)
  expect(element, id).not.toBeNull()
  return element as HTMLInputElement | HTMLTextAreaElement
}

beforeEach(() => {
  vi.mocked(fetchAdminBranch).mockResolvedValue(SUBE)
})

afterEach(() => {
  cleanup()
  vi.clearAllMocks()
})

describe("0029/AC-40: şube formu text.invalid_characters'ı yalnız ar adres alanında, çevrilmiş metinle gösterir", () => {
  for (const locale of ['tr', 'ar', 'en'] as const) {
    it(`${locale}: ar adres işaretli ve odakta, tr adres temiz; specialHours.1.from ekrandaki 1. satırda`, async () => {
      vi.mocked(saveBranch).mockRejectedValue(
        new ApiError('dealership.validation_failed', null, 422, null, {
          fields: 'address.ar,specialHours.1.from',
          'address.ar': 'text.invalid_characters',
          'specialHours.1.from': 'special_hours.invalid_date',
        }),
      )
      const t = createTranslator(locale)

      ekran(locale)
      await screen.findByTestId('branch-edit')
      fireEvent.click(screen.getByTestId('branch-save'))

      await waitFor(() =>
        expect(alan('branch-address-ar').getAttribute('aria-invalid')).toBe('true'),
      )
      expect(alan('branch-address-tr').getAttribute('aria-invalid')).toBeNull()
      // `0034` D6 — odak bir etkide verilir; önceki `waitFor` yalnız `aria-invalid`'i bekliyor.
      await waitFor(() => expect(document.activeElement).toBe(alan('branch-address-ar')))
      expect(document.getElementById('branch-address-ar-error')?.textContent).toBe(
        t('dealership.fieldError.text_invalid_characters'),
      )
      expect(document.body.textContent).not.toContain('text.invalid_characters')

      expect(screen.getByTestId('special-1-from').getAttribute('aria-invalid')).toBe('true')
      expect(screen.getByTestId('special-0-from').getAttribute('aria-invalid')).toBeNull()
    })
  }
})

describe('0029/AC-43 · AC-6 (AP-08, D10): request.invalid_body genel satırda', () => {
  it("yarım vekilin 422'si (sunucu field taşısa da) genel satırda D10 metniyle; hiçbir alan işaretli değil, form kullanılabilir", async () => {
    vi.mocked(saveBranch).mockRejectedValue(new ApiError('request.invalid_body', 'iz', 422))
    const t = createTranslator('tr')

    ekran()
    await screen.findByTestId('branch-edit')
    fireEvent.click(screen.getByTestId('branch-save'))

    const satir = await screen.findByTestId('dealership-save-failed')
    expect(satir.textContent).toBe(t('dealership.error.request_invalid_body'))
    expect(satir.textContent).not.toBe(t('dealership.error.generic'))
    expect(document.querySelector('[aria-invalid="true"]')).toBeNull()
    expect((screen.getByTestId('branch-save') as HTMLButtonElement).disabled).toBe(false)
  })
})

describe('0029/AC-46 (birim yarısı), D11 · D12: kayıtlı bozuk adres forma temizlenmiş yüklenir', () => {
  it('"Moda\\u0001Cad." → "Moda Cad."; kaydetme isteği temiz değeri taşır', async () => {
    vi.mocked(saveBranch).mockResolvedValue(4)

    ekran()
    await screen.findByTestId('branch-edit')
    expect(alan('branch-address-tr').value).toBe('Moda Cad.')

    fireEvent.click(screen.getByTestId('branch-save'))
    await waitFor(() => expect(saveBranch).toHaveBeenCalled())
    const istek = vi.mocked(saveBranch).mock.calls[0]
    expect(JSON.stringify(istek)).toContain('"tr":"Moda Cad."')
    expect(JSON.stringify(istek)).not.toContain('\\u0001')
  })
})

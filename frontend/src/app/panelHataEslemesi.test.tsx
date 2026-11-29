import { useState } from 'react'
import { cleanup, fireEvent, render, screen } from '@testing-library/react'
import { afterEach, describe, expect, it } from 'vitest'
import { LocaleProvider } from './LocaleProvider'
import { ApiError } from '../shared/api/client'
import { catalogKeys, createTranslator } from '../shared/i18n/i18n'
import type { AppLocale } from '../shared/lib/locale'
// `0029` D11 — bilerek doğrudan (barrel değil): temizlik kodu vitrinin ilk paketine girmesin.
import { PanelField } from '../shared/ui/PanelField'
import {
  failedKey,
  fieldErrorKey as contentFieldKey,
} from '../features/content/admin/contentErrors'
import {
  fieldErrorKey as dealershipFieldKey,
  actionErrorKey,
} from '../features/dealership/admin/dealershipForm'
import {
  fieldErrorKey as referenceFieldKey,
  rejectionOf,
} from '../features/reference/admin/referenceForm'
import { messageKeyFor as staffKey } from '../features/identity/loginFormState'
import { rejectionFor } from '../features/identity/staffActionState'
import { vehicleMessageKey } from '../features/catalog/admin/vehicleFormState'
import { mediaMessageKey } from '../features/catalog/admin/vehicleMediaState'
import { revertFailure } from '../features/catalog/admin/saleReversalState'
import { messageKeyFor as leadKey } from '../features/leads/leadFormState'

/**
 * `0029` **D10** — her form ailesinin yeni iki kodu: `text.invalid_characters` kendi alanında
 * çevrilmiş metinle (AC-42), `request.invalid_body` genel satırda D10'un metniyle (AC-43). Kodun
 * kendisi ve var olmayan anahtar ekrana çıkmaz; karşılığı olmayan kod boş olmayan genel hataya düşer
 * (CLARIFY B8). Ekranın bağı (alan/ genel satır) form testlerinde: `SubeFormuDogrulama`,
 * `VehicleEditPage` (AC-41).
 */
const LOCALES: readonly AppLocale[] = ['tr', 'ar', 'en']
const IC = 'text.invalid_characters'
const IB = 'request.invalid_body'

function metin(locale: AppLocale, key: string): string {
  expect(catalogKeys(locale), `${locale} ${key}`).toContain(key)
  const text = createTranslator(locale)(key)
  expect(text.length).toBeGreaterThan(0)
  expect(text).not.toContain(IC)
  expect(text).not.toContain(IB)
  return text
}

afterEach(cleanup)

describe('0029/AC-42: text.invalid_characters her ailenin kendi alan metni', () => {
  for (const locale of LOCALES) {
    it(`${locale}: içerik/SSS/ana sayfa, şube/galeri, marka/model, personel, araç, alt metin, satış geri alma, talep`, () => {
      const anahtarlar = [
        contentFieldKey(IC, locale),
        dealershipFieldKey(IC, locale),
        referenceFieldKey(IC, locale),
        staffKey(IC, 'staff.add.error', locale),
        vehicleMessageKey(IC, locale),
        mediaMessageKey(IC, locale),
        (revertFailure(new ApiError(IC, null, 422, 'reason'), locale) as { messageKey: string })
          .messageKey,
        leadKey(IC, catalogKeys(locale)),
      ]
      expect(anahtarlar).toEqual([
        'content.fieldError.text_invalid_characters',
        'dealership.fieldError.text_invalid_characters',
        'reference.fieldError.text_invalid_characters',
        'staff.add.error.text_invalid_characters',
        'vehicle.form.error.text_invalid_characters',
        'vehicle.media.problem.text_invalid_characters',
        'vehicle.saleRevert.error.text_invalid_characters',
        'lead.error.text_invalid_characters',
      ])
      for (const key of anahtarlar) {
        metin(locale, key)
      }
    })

    it(`${locale} (CLARIFY B8): içerik formunda katalogda olmayan kod boş olmayan genel alan hatasına düşer`, () => {
      expect(contentFieldKey('content.hic_boyle_bir_kod', locale)).toBe(
        'content.fieldError.generic',
      )
      expect(contentFieldKey('text.hic_yok', locale)).toBe('content.fieldError.generic')
      metin(locale, 'content.fieldError.generic')
    })
  }
})

describe('0029/AC-43: request.invalid_body her formun genel satırında D10 metniyle', () => {
  for (const locale of LOCALES) {
    it(`${locale}: hiçbir aile onu alana bağlamaz; metin "servise ulaşılamadı" değildir`, () => {
      const hata = new ApiError(IB, null, 422)
      const reference = rejectionOf(hata, locale)
      expect(reference).toEqual({
        kind: 'failed',
        messageKey: 'reference.error.request_invalid_body',
      })

      const anahtarlar = [
        failedKey(hata),
        actionErrorKey(hata, locale),
        staffKey(IB, 'staff.add.error', locale),
        staffKey(IB, 'login.error', locale),
        rejectionFor('role', IB, 422, locale).messageKey,
        rejectionFor('password', IB, 422, locale).messageKey,
        vehicleMessageKey(IB, locale),
        mediaMessageKey(IB, locale),
        (revertFailure(hata, locale) as { messageKey: string }).messageKey,
        leadKey(IB, catalogKeys(locale)),
      ]
      const beklenen = createTranslator(locale)('content.error.request_invalid_body')
      for (const key of anahtarlar) {
        expect(key.endsWith('request_invalid_body'), key).toBe(true)
        expect(metin(locale, key)).toBe(beklenen)
      }
      expect(beklenen).not.toBe(createTranslator(locale)('vehicle.form.error.generic'))
    })
  }
})

function Parola({ type }: { readonly type: 'password' | 'text' }) {
  const [value, setValue] = useState('')
  return <PanelField id="alan" label="Alan" type={type} value={value} onChange={setValue} />
}

describe('0029/AC-48 (X1): parola alanında temizleme yok', () => {
  it('"a\\u0001b" yazılınca parola alanının değeri aynen kalır; metin alanında temizlenir', () => {
    for (const [type, beklenen] of [
      ['password', 'a\u0001b'],
      ['text', 'a b'],
    ] as const) {
      render(
        <LocaleProvider locale="tr">
          <Parola type={type} />
        </LocaleProvider>,
      )
      const input = screen.getByLabelText<HTMLInputElement>('Alan')
      fireEvent.change(input, { target: { value: 'a\u0001b' } })
      expect(input.value, type).toBe(beklenen)
      cleanup()
    }
  })
})

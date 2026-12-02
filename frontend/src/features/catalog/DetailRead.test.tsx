import { StrictMode, type ReactNode } from 'react'
import { act, cleanup, render } from '@testing-library/react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { LocaleProvider } from '../../app/LocaleProvider'
import type { ShowcaseListingDetail } from '../../shared/api/types'
import { DetailRead } from './DetailRead'

/**
 * `0038` **AC-13** (CLARIFY B6) — iptal edilen okuma sonuç yazmaz (C2). Sahte `fetchListingDetail` her çağrıda
 * kendi sözünü verir ve iptal sinyalinde `AbortError` ile reddeder (gerçek `fetch` gibi). Okuma bitmeden
 * okuyucunun anahtarı değişir (yeniden deneme) ya da okuyucu kalkar: eski okuma için `onResult` hiç çağrılmaz,
 * yeni okumanınki bir kez çağrılır.
 */
vi.mock('../../shared/api/catalog', () => ({ fetchListingDetail: vi.fn() }))

const { fetchListingDetail } = await import('../../shared/api/catalog')

const SLUG = 'bmw-320i-2021-bbbbbb'
const ESKI = { slug: SLUG, modelName: 'eski' } as unknown as ShowcaseListingDetail
const YENI = { slug: SLUG, modelName: 'yeni' } as unknown as ShowcaseListingDetail

interface Okuma {
  readonly signal: AbortSignal
  readonly coz: (detay: ShowcaseListingDetail) => void
}

function sahteOkuma() {
  const okumalar: Okuma[] = []
  vi.mocked(fetchListingDetail).mockImplementation(
    (_slug, _locale, signal) =>
      new Promise((coz, reddet) => {
        signal!.addEventListener('abort', () =>
          reddet(new DOMException('İptal edildi', 'AbortError')),
        )
        okumalar.push({ signal: signal!, coz })
      }),
  )
  return okumalar
}

const KIPLER = [
  ['düz', false],
  ['StrictMode', true],
] as const

describe.each(KIPLER)('0038/AC-13: DetailRead iptali (%s)', (_ad, strict) => {
  afterEach(() => {
    cleanup()
    vi.clearAllMocks()
  })

  const sar = (icerik: ReactNode) => {
    const agac = <LocaleProvider locale="tr">{icerik}</LocaleProvider>
    return strict ? <StrictMode>{agac}</StrictMode> : agac
  }

  it('0038/AC-13: okuma bitmeden anahtar değişir (yeniden deneme) → eski okuma için onResult yok, yenisi için bir kez', async () => {
    const okumalar = sahteOkuma()
    const onResult = vi.fn()
    const { rerender } = render(sar(<DetailRead key="1" slug={SLUG} onResult={onResult} />))
    const eski = okumalar.at(-1)!

    rerender(sar(<DetailRead key="2" slug={SLUG} onResult={onResult} />))
    const yeni = okumalar.at(-1)!
    expect(yeni).not.toBe(eski)
    expect(eski.signal.aborted).toBe(true)

    await act(async () => {
      eski.coz(ESKI)
      yeni.coz(YENI)
    })

    expect(onResult.mock.calls).toEqual([[SLUG, YENI]])
  })

  it('0038/AC-13: okuma bitmeden okuyucu kalkar → onResult hiç çağrılmaz', async () => {
    const okumalar = sahteOkuma()
    const onResult = vi.fn()
    const { rerender } = render(sar(<DetailRead key="1" slug={SLUG} onResult={onResult} />))
    const eski = okumalar.at(-1)!

    rerender(sar(null))
    expect(eski.signal.aborted).toBe(true)
    await act(async () => eski.coz(ESKI))

    expect(onResult).not.toHaveBeenCalled()
  })
})

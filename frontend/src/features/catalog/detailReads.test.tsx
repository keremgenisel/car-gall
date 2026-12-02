import { StrictMode, useImperativeHandle, useRef, useState, type Ref } from 'react'
import { act, cleanup, render, screen } from '@testing-library/react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import type { ShowcaseListingDetail } from '../../shared/api/types'
import { useRetryFocus, type DetailResult } from './detailReads'

/**
 * `0038` **D3** — `useRetryFocus`'un belirlenimli ölçüsü (AC-1–AC-6). Ekranları değil kancayı ölçer: küçük bir
 * sarmalayıcı `results`'ı ve ilgisiz bir state'i dışarıdan sürer, böylece "tekrar dene" ile yeniden okumanın sonucu
 * arasına giren commit elle kurulur (`act` sınırları). Yalnız `main`'in genel API'si kullanılır (AC-11: aynı dosya
 * değişiklikten önceki commit'te de derlenir ve AC-2/AC-3'te iddia hatasıyla kırmızıdır).
 *
 * Her satır iki kez koşar: düz ve `<StrictMode>` içinde (PM Q1, ek satır). StrictMode etkileri bağlarken iki kez
 * koşturur; kancanın ref'i bu çift koşudan sağ çıkmalı.
 */

const DETAY = { slug: 'x' } as unknown as ShowcaseListingDetail

interface Surucu {
  readonly odakla: (slugs: readonly string[]) => void
  readonly sonuc: (degisim: Readonly<Record<string, DetailResult>>) => void
  readonly ilgisiz: () => void
}

function Sarmal({
  surucu,
  ilk,
  ikiKap = false,
}: {
  readonly surucu: Ref<Surucu>
  readonly ilk: Readonly<Record<string, DetailResult>>
  readonly ikiKap?: boolean
}) {
  const [results, setResults] = useState<Readonly<Record<string, DetailResult>>>(ilk)
  const [sayac, setSayac] = useState(0)
  const birinci = useRef<HTMLDivElement>(null)
  const ikinci = useRef<HTMLDivElement>(null)
  const odakla = useRetryFocus(
    results,
    () => (ikiKap ? ikinci.current : birinci.current),
    () => document.getElementById('geri-donus'),
  )

  useImperativeHandle(
    surucu,
    () => ({
      odakla,
      sonuc: (degisim) => setResults((simdiki) => ({ ...simdiki, ...degisim })),
      ilgisiz: () => setSayac((simdiki) => simdiki + 1),
    }),
    [odakla],
  )

  const ogeler = Object.keys(ilk).map((slug) => {
    const sonuc = results[slug]

    if (typeof sonuc === 'object') {
      return (
        <a key={slug} href={`/tr/cars/${slug}`}>
          {slug}
        </a>
      )
    }

    // "tekrar dene" hem `error` hem `retrying`'de aynı öğedir: odak düğmede kalır (R1'in ikinci dalı).
    return sonuc === 'gone' ? (
      <p key={slug}>{slug} düştü</p>
    ) : (
      <button key={slug} type="button" data-testid={`dene-${slug}`}>
        {slug} tekrar dene
      </button>
    )
  })

  return (
    <div data-sayac={sayac}>
      <div ref={birinci}>{ogeler}</div>
      {ikiKap ? (
        <div ref={ikinci} data-testid="ikinci-kap">
          {Object.keys(ilk).map((slug) =>
            typeof results[slug] === 'object' ? (
              <a key={slug} href={`/tr/cars/${slug}`}>
                {slug} ikinci
              </a>
            ) : null,
          )}
        </div>
      ) : null}
      <button type="button" id="geri-donus">
        geri dönüş
      </button>
    </div>
  )
}

const KIPLER = [
  ['düz', false],
  ['StrictMode', true],
] as const

describe.each(KIPLER)('0038 useRetryFocus (%s)', (_ad, strict) => {
  afterEach(() => {
    cleanup()
    vi.restoreAllMocks()
  })

  function kur(ilk: Readonly<Record<string, DetailResult>>, ikiKap = false) {
    const surucu: { current: Surucu | null } = { current: null }
    const agac = <Sarmal surucu={surucu} ilk={ilk} ikiKap={ikiKap} />
    render(strict ? <StrictMode>{agac}</StrictMode> : agac)

    return {
      s: () => surucu.current!,
      dugme: (slug: string) => screen.getByTestId(`dene-${slug}`),
    }
  }

  const odaktaki = () => document.activeElement

  function odakHref() {
    return document.activeElement?.getAttribute('href') ?? null
  }

  it("0038/AC-1: kontrol — focusAfterRetry ve retrying aynı commit'te, sonra çözülür → odak /cars/b", () => {
    const { s, dugme } = kur({ a: DETAY, b: 'error' })
    dugme('b').focus()

    act(() => {
      s().odakla(['b'])
      s().sonuc({ b: 'retrying' })
    })
    act(() => s().sonuc({ b: DETAY }))

    expect(odakHref()).toBe('/tr/cars/b')
  })

  it('0038/AC-1 (B5): iki kapsamlı — /cars/b iki kapta, scope ikinciyi döner → odak ikinci kaptaki bağlantıda', () => {
    const { s, dugme } = kur({ a: DETAY, b: 'error' }, true)
    dugme('b').focus()

    act(() => {
      s().odakla(['b'])
      s().sonuc({ b: 'retrying' })
    })
    act(() => s().sonuc({ b: DETAY }))

    expect(odakHref()).toBe('/tr/cars/b')
    expect(screen.getByTestId('ikinci-kap').contains(odaktaki())).toBe(true)
  })

  it('0038/AC-2: mekanizma 1 — focusAfterRetry ile retrying arasında results.b hâlâ error olan ilgisiz commit → yine odak /cars/b', () => {
    const { s, dugme } = kur({ a: DETAY, b: 'error' })
    dugme('b').focus()

    act(() => {
      s().odakla(['b'])
      s().ilgisiz()
    })
    act(() => s().sonuc({ b: 'retrying' }))
    act(() => s().sonuc({ b: DETAY }))

    expect(odakHref()).toBe('/tr/cars/b')
  })

  it("0038/AC-3: ara commit results'ı da değiştirir (başka slug error → nesne) → yine odak /cars/b", () => {
    const { s, dugme } = kur({ a: 'error', b: 'error' })
    dugme('b').focus()

    act(() => {
      s().odakla(['b'])
      s().sonuc({ a: DETAY })
    })
    act(() => s().sonuc({ b: 'retrying' }))
    act(() => s().sonuc({ b: DETAY }))

    expect(odakHref()).toBe('/tr/cars/b')
  })

  it("0038/AC-4: R3 — taşındıktan sonra iki ilgisiz commit ve başka slug'ın sonucu odağı yeniden taşımaz; focus() bir kez", () => {
    const { s, dugme } = kur({ a: 'error', b: 'error' })
    dugme('b').focus()
    const casus = vi.spyOn(HTMLElement.prototype, 'focus')

    act(() => {
      s().odakla(['b'])
      s().sonuc({ b: 'retrying' })
    })
    act(() => s().sonuc({ b: DETAY }))
    const hedef = odaktaki()
    act(() => s().ilgisiz())
    act(() => s().ilgisiz())
    act(() => s().sonuc({ a: DETAY }))

    expect(odakHref()).toBe('/tr/cars/b')
    expect(odaktaki()).toBe(hedef)
    expect(casus).toHaveBeenCalledTimes(1)
  })

  it('0038/AC-5: D2 sözleşmesi — retrying görülmeden gelen sonuç odağı taşımaz (zamanlayıcılar boşaltılsa da); kalan bekleyen sonraki gerçek denemeyi bozmaz', () => {
    vi.useFakeTimers()
    try {
      const { s, dugme } = kur({ a: 'error', b: 'error' })
      dugme('a').focus()

      // Sahte `retry`: `a` hiç `retrying` olmadan sonuçlanır. Bekleyen zamanlayıcı da odağı taşımaz.
      act(() => {
        s().odakla(['a'])
        s().sonuc({ a: DETAY })
      })
      act(() => vi.runAllTimers())
      expect(odakHref()).toBeNull()

      // QA 2 BULGU-2: sahte sonuçtan sonra `results`'ı değiştiren bir commit (etki yeniden koşar). Silahsız bekleyen
      // yine tüketilmez; "error dışındaki herhangi sonuçta silahlan" biçimi burada odağı `a`'ya taşırdı (S24).
      act(() => s().sonuc({ b: 'error' }))
      act(() => vi.runAllTimers())
      expect(odakHref()).toBeNull()

      // Gerçek deneme BAŞKA bir slug'da: sahte denemeden kalan `a` onunla birleşseydi çözülen ilk öğe `a` olurdu.
      dugme('b').focus()
      act(() => {
        s().odakla(['b'])
        s().sonuc({ b: 'retrying' })
      })
      act(() => s().sonuc({ b: DETAY }))
      act(() => vi.runAllTimers())

      expect(odakHref()).toBe('/tr/cars/b')
    } finally {
      vi.useRealTimers()
    }
  })

  describe.each([
    ['ara commit yok', false],
    ["AC-2 ara commit'i ile", true],
  ] as const)("0038/AC-6: R1'in öbür dalları (%s)", (_ara, araCommit) => {
    function dene(s: () => Surucu, slugs: readonly string[]) {
      if (araCommit) {
        act(() => {
          s().odakla(slugs)
          s().ilgisiz()
        })
        act(() => s().sonuc(Object.fromEntries(slugs.map((slug) => [slug, 'retrying' as const]))))
      } else {
        act(() => {
          s().odakla(slugs)
          s().sonuc(Object.fromEntries(slugs.map((slug) => [slug, 'retrying' as const])))
        })
      }
    }

    it('0038/AC-6: hepsi yine error → odak "tekrar dene" düğmesinde kalır', () => {
      const { s, dugme } = kur({ a: DETAY, b: 'error' })
      dugme('b').focus()

      dene(s, ['b'])
      act(() => s().sonuc({ b: 'error' }))

      expect(odaktaki()).toBe(dugme('b'))
    })

    it("0038/AC-6: biri gone → odak fallback'te", () => {
      const { s, dugme } = kur({ a: DETAY, b: 'error' })
      dugme('b').focus()

      dene(s, ['b'])
      act(() => s().sonuc({ b: 'gone' }))

      expect(odaktaki()?.id).toBe('geri-donus')
    })

    it("0038/AC-6: iki slug — a önce çözülür, b hâlâ retrying → taşınmaz; b sonuçlanınca odak a'nın bağlantısında", () => {
      const { s, dugme } = kur({ a: 'error', b: 'error' })
      dugme('b').focus()

      dene(s, ['a', 'b'])
      act(() => s().sonuc({ a: DETAY }))
      expect(odaktaki()).toBe(dugme('b'))

      act(() => s().sonuc({ b: DETAY }))
      expect(odakHref()).toBe('/tr/cars/a')
    })

    // QA 2 BULGU-1: ayna sıra. Tüketme koşulu yalnız son slug'a bakarsa (S23) `b` çözülünce erken tüketir.
    it("0038/AC-6: iki slug ayna — b önce çözülür, a hâlâ retrying → taşınmaz; a sonuçlanınca odak a'nın bağlantısında", () => {
      const { s, dugme } = kur({ a: 'error', b: 'error' })
      dugme('a').focus()

      dene(s, ['a', 'b'])
      act(() => s().sonuc({ b: DETAY }))
      expect(odaktaki()).toBe(dugme('a'))

      act(() => s().sonuc({ a: DETAY }))
      expect(odakHref()).toBe('/tr/cars/a')
    })
  })
})

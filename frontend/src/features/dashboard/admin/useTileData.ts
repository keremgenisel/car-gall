import { useEffect, useState } from 'react'
import { useLocale } from '../../../app/localeContext'
import { ApiError } from '../../../shared/api/client'
import type { AppLocale } from '../../../shared/lib/locale'
import { leaveIfSessionLost } from '../../../shared/lib/adminSession'

/** `0031` D18 — bir Pano kutusunun dört hâli; `hidden` kutunun `403`'üdür (X4). */
export type TileState<T> =
  | { readonly kind: 'loading' }
  | { readonly kind: 'ready'; readonly data: T }
  | { readonly kind: 'error' }
  | { readonly kind: 'hidden' }

/** Kutunun verisini çeken fonksiyon. Modül düzeyinde tanımlanır: kimliği her render'da aynı kalır. */
export type TileLoader<T> = (locale: AppLocale, signal: AbortSignal) => Promise<T>

/**
 * `0031` D18 — her kutu verisini KENDİ çeker ve kendi yanıtı gelince basılır. Pano kutuları
 * beklemez; hiçbir kutu isteğini başka bir kutunun yanıtına bağlamaz (şart (b), AC-70).
 *
 * <ul>
 *   <li>`401` oturum düşmesiyse D8'in yolu (`leaveIfSessionLost`);</li>
 *   <li>`403` kutuyu gizler: hata ya da giriş ekranı yok (AC-57, AC-75);</li>
 *   <li>başka her hata kutunun kendi hata hâli; "Tekrar dene" yalnız bu kutunun isteğini yineler.</li>
 * </ul>
 */
export function useTileData<T>(load: TileLoader<T>): readonly [TileState<T>, () => void] {
  const { locale } = useLocale()
  const [attempt, setAttempt] = useState(0)
  const key = `${locale}:${attempt}`
  const [result, setResult] = useState<{
    readonly key: string
    readonly value: TileState<T>
  } | null>(null)

  useEffect(() => {
    const controller = new AbortController()

    load(locale, controller.signal)
      .then((data) => setResult({ key, value: { kind: 'ready', data } }))
      .catch((cause: unknown) => {
        if (cause instanceof DOMException && cause.name === 'AbortError') {
          return
        }

        if (leaveIfSessionLost(cause)) {
          return
        }

        setResult({
          key,
          value:
            cause instanceof ApiError && cause.status === 403
              ? { kind: 'hidden' }
              : { kind: 'error' },
        })
      })

    return () => controller.abort()
  }, [key, load, locale])

  const state: TileState<T> =
    result !== null && result.key === key ? result.value : { kind: 'loading' }

  return [state, () => setAttempt((value) => value + 1)] as const
}

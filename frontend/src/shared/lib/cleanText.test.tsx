import { StrictMode, useState } from 'react'
import { act, cleanup, render } from '@testing-library/react'
import { afterEach, describe, expect, it } from 'vitest'
import { cleanInputValue, cleanLoaded, cleanText } from './cleanText'

afterEach(cleanup)

function bytes(value: string): number[] {
  return [...new TextEncoder().encode(value)]
}

describe('0029 D11 — cleanText', () => {
  it('AC-47: tek satırlıda U+0000, U+0009, U+000A, U+000D, U+007F, U+0085 → boşluk', () => {
    for (const ch of ['\u0000', '\u0009', '\u000A', '\u000D', '\u007F', '\u0085']) {
      expect(cleanText(`a${ch}b`, 'singleLine').value).toBe('a b')
    }
  })

  it('AC-47: çok satırlıda U+000B, U+000C, U+0085 → satır sonu; U+0000 → boşluk; U+0009, U+000A (ve U+000D) korunur', () => {
    for (const ch of ['\u000B', '\u000C', '\u0085']) {
      expect(cleanText(`a${ch}b`, 'multiLine').value).toBe('a\nb')
    }
    expect(cleanText('a\u0000b', 'multiLine').value).toBe('a b')
    for (const ch of ['\u0009', '\u000A', '\u000D']) {
      const value = `a${ch}b`
      expect(cleanText(value, 'multiLine').value).toBe(value)
      expect(cleanText(value, 'multiLine').changed).toBe(false)
    }
  })

  it('AC-47: eşleşmeyen yüksek ve düşük yarım vekil silinir; tam çift korunur', () => {
    expect(cleanText('a\uD800b', 'singleLine').value).toBe('ab')
    expect(cleanText('a\uDC00b', 'multiLine').value).toBe('ab')
    expect(cleanText('son\uD83D', 'singleLine').value).toBe('son')
    expect(cleanText('ok😀', 'singleLine').changed).toBe(false)
  })

  it('AC-47: U+200F, U+00A0 ve Arapça harfler korunur; temizse aynı dize döner', () => {
    const value = 'مكتب‏الكويت ١'
    const result = cleanText(value, 'singleLine')
    expect(result.changed).toBe(false)
    expect(result.value).toBe(value)
  })

  it('AC-55: yön işaretli Arapça metin iki sınıfta kod birimi ve UTF-8 baytı aynı; ortasına U+0000 eklenince yalnız o konumda boşluk farkı', () => {
    const value = 'مرحبا‏ عالم‎؜نص‍و‌كلمة⁦a⁩⁧ب⁩⁨c⁩‪د‬ end'
    for (const kind of ['singleLine', 'multiLine'] as const) {
      const result = cleanText(value, kind)
      expect(result.value).toBe(value)
      expect(bytes(result.value)).toEqual(bytes(value))

      const middle = 12
      const dirty = value.slice(0, middle) + '\u0000' + value.slice(middle)
      expect(cleanText(dirty, kind).value).toBe(value.slice(0, middle) + ' ' + value.slice(middle))
    }
  })

  it('D11 · D12: kayıtlı değer yüklenirken temizlenir', () => {
    expect(cleanLoaded('Moda\u0001Cad.', 'multiLine')).toBe('Moda Cad.')
  })
})

/** Denetimli girdi: panelin her metin alanının deseni. */
function Controlled({
  initial,
  multiline = false,
}: {
  readonly initial: string
  readonly multiline?: boolean
}) {
  const [value, setValue] = useState(initial)
  return multiline ? (
    <textarea
      id="alan"
      value={value}
      onChange={(event) => setValue(cleanInputValue(event.target))}
    />
  ) : (
    <input id="alan" value={value} onChange={(event) => setValue(cleanInputValue(event.target))} />
  )
}

type Element = HTMLInputElement | HTMLTextAreaElement

/** Tarayıcının yazma/yapıştırmasını taklit eder: yeni değer, imleç, sonra `input` olayı. */
function type(element: Element, insert: string, at: number): void {
  const proto =
    element instanceof HTMLTextAreaElement
      ? HTMLTextAreaElement.prototype
      : HTMLInputElement.prototype
  const setter = Object.getOwnPropertyDescriptor(proto, 'value')!.set!
  const next = element.value.slice(0, at) + insert + element.value.slice(at)
  act(() => {
    setter.call(element, next)
    element.setSelectionRange(at + insert.length, at + insert.length)
    element.dispatchEvent(new Event('input', { bubbles: true }))
  })
}

/** Olaydan SONRAKİ `value` atamalarını sayar (bizim ya da React'in). */
function countAssignments(element: Element): () => number {
  const proto =
    element instanceof HTMLTextAreaElement
      ? HTMLTextAreaElement.prototype
      : HTMLInputElement.prototype
  const descriptor = Object.getOwnPropertyDescriptor(proto, 'value')!
  let count = 0
  Object.defineProperty(element, 'value', {
    configurable: true,
    get() {
      return descriptor.get!.call(this)
    },
    set(next: string) {
      count++
      descriptor.set!.call(this, next)
    },
  })
  return () => count
}

describe('0029 D11 — imleç (AC-56, StrictMode)', () => {
  for (const multiline of [false, true]) {
    const name = multiline ? 'çok satırlı' : 'tek satırlı'

    it(`AC-56 (${name}): imleç 5'teyken "a\\u0000b" yazılınca imleç 8, değer temiz`, () => {
      render(
        <StrictMode>
          <Controlled initial="abcdefghij" multiline={multiline} />
        </StrictMode>,
      )
      const element = document.getElementById('alan') as Element
      type(element, 'a\u0000b', 5)
      expect(element.value).toBe('abcdea bfghij')
      expect(element.selectionStart).toBe(8)
      expect(element.selectionEnd).toBe(8)
    })

    it(`AC-56 (${name}): imleç 5'teyken "a\\uD800b" yapıştırılınca imleç 7`, () => {
      render(
        <StrictMode>
          <Controlled initial="abcdefghij" multiline={multiline} />
        </StrictMode>,
      )
      const element = document.getElementById('alan') as Element
      type(element, 'a\uD800b', 5)
      expect(element.value).toBe('abcdeabfghij')
      expect(element.selectionStart).toBe(7)
    })

    it(`AC-56 (${name}): yasaksız yazmada value yeniden atanmaz ve seçim aynen kalır`, () => {
      render(
        <StrictMode>
          <Controlled initial="abcdefghij" multiline={multiline} />
        </StrictMode>,
      )
      const element = document.getElementById('alan') as Element
      const proto = multiline ? HTMLTextAreaElement.prototype : HTMLInputElement.prototype
      const setter = Object.getOwnPropertyDescriptor(proto, 'value')!.set!
      const assignments = countAssignments(element)

      act(() => {
        setter.call(element, 'abcdeXYZfghij')
        element.setSelectionRange(6, 8)
        element.dispatchEvent(new Event('input', { bubbles: true }))
      })

      expect(element.value).toBe('abcdeXYZfghij')
      expect(assignments()).toBe(0)
      expect([element.selectionStart, element.selectionEnd]).toEqual([6, 8])
    })
  }

  it('AC-45 (birim yarısı): tek satırlı değer "Kadıköy\\nŞubesi\\t" → "Kadıköy Şubesi " (işlev düzeyinde: <input> değer atamasında LF\'yi kendisi siler, yapıştırma e2e\'de ölçülür)', () => {
    expect(cleanText('Kadıköy\nŞubesi\t', 'singleLine').value).toBe('Kadıköy Şubesi ')
  })
})

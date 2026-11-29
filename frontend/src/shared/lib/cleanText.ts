/**
 * `0029` **D11** — panelin metin girdisi temizliği, TEK yerde. Sunucu yasak karakteri reddeder (D5);
 * panel onu kullanıcıya hiç göstermeden temizler: yazarken, yapıştırırken ve kayıtlı değer forma
 * yüklenirken.
 *
 * Yasak küme D2'ninkidir: C0 (U+0000–U+001F), DEL (U+007F), C1 (U+0080–U+009F) ve eşleşmeyen yarım
 * vekil. Kümenin dışındaki her karakter kod birimi kod birimi aynı kalır (PM şartı (b)): yön işaretleri
 * (RLM, LRM, ALM, LRI…PDI, U+202A–U+202E), ZWJ · ZWNJ ve Unicode boşlukları dahil.
 *
 * - Tek satırlık alan: her yasak karakter (sekme, LF, CR dahil) tek boşluk.
 * - Çok satırlı alan: VT, FF ve NEL satır sonu; sekme, LF ve CR korunur; diğerleri tek boşluk.
 * - Eşleşmeyen yarım vekil silinir.
 *
 * Parola alanlarına uygulanmaz (X1).
 */
export type TextKind = 'singleLine' | 'multiLine'

export interface CleanResult {
  /** Temizlenmiş değer; temizlenecek bir şey yoksa GİRDİNİN KENDİSİ (aynı dize). */
  readonly value: string
  /** İmlecin yeni konumu: imlecin önündeki metnin temizlenmiş uzunluğu. */
  readonly caret: number | null
  readonly changed: boolean
}

function isHigh(code: number): boolean {
  return code >= 0xd800 && code <= 0xdbff
}

function isLow(code: number): boolean {
  return code >= 0xdc00 && code <= 0xdfff
}

function isForbidden(code: number): boolean {
  return code < 0x20 || (code >= 0x7f && code <= 0x9f)
}

/**
 * Tek geçiş. İmleç verilirse aynı geçişte eşlenir: boşluğa ya da satır sonuna çevirme uzunluğu
 * değiştirmez, yalnız silinen yarım vekil imleci bir geri alır (AC-56).
 */
export function cleanText(value: string, kind: TextKind, caret: number | null = null): CleanResult {
  let out: string[] | null = null
  let newCaret = caret

  for (let i = 0; i < value.length; i++) {
    const code = value.charCodeAt(i)
    let replacement: string | null = null

    if (isHigh(code)) {
      if (i + 1 < value.length && isLow(value.charCodeAt(i + 1))) {
        if (out !== null) out.push(value[i], value[i + 1])
        i++
        continue
      }
      replacement = ''
    } else if (isLow(code)) {
      replacement = ''
    } else if (isForbidden(code)) {
      if (kind === 'multiLine') {
        if (code === 0x09 || code === 0x0a || code === 0x0d) {
          if (out !== null) out.push(value[i])
          continue
        }
        replacement = code === 0x0b || code === 0x0c || code === 0x85 ? '\n' : ' '
      } else {
        replacement = ' '
      }
    }

    if (replacement === null) {
      if (out !== null) out.push(value[i])
      continue
    }

    out ??= [value.slice(0, i)]
    out.push(replacement)
    if (replacement === '' && caret !== null && i < caret && newCaret !== null) {
      newCaret--
    }
  }

  if (out === null) {
    return { value, caret, changed: false }
  }

  return { value: out.join(''), caret: newCaret, changed: true }
}

/** Kayıtlı değer forma yüklenirken (D11, D12): imleç yok. */
export function cleanLoaded(value: string, kind: TextKind): string {
  return cleanText(value, kind).value
}

/**
 * Denetimli girdinin `onChange`'i için: temizlenecek bir şey yoksa öğeye HİÇ dokunmaz (`value`
 * yeniden atanmaz, seçim aynen kalır — AC-56). Varsa öğenin değerini ve imlecini kurar ve temiz
 * değeri döndürür; React aynı değeri gördüğü için imleci bir daha taşımaz.
 */
export function cleanInputValue(target: HTMLInputElement | HTMLTextAreaElement): string {
  const kind: TextKind = target instanceof HTMLTextAreaElement ? 'multiLine' : 'singleLine'
  const caret = readCaret(target)
  const result = cleanText(target.value, kind, caret)

  if (!result.changed) {
    return target.value
  }

  target.value = result.value
  if (result.caret !== null) {
    try {
      target.setSelectionRange(result.caret, result.caret)
    } catch {
      // `type="email"` ve benzerleri seçim desteklemez; değer yine temizdir.
    }
  }

  return result.value
}

function readCaret(target: HTMLInputElement | HTMLTextAreaElement): number | null {
  try {
    return target.selectionStart
  } catch {
    return null
  }
}

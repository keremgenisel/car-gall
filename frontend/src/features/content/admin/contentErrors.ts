import { ApiError, INVALID_BODY } from '../../../shared/api/client'
import { catalogKeys } from '../../../shared/i18n/i18n'
import type { AppLocale } from '../../../shared/lib/locale'

/**
 * `0017` C5/AC-119/AC-120 — sunucunun alan bazındaki hatalarını okur: `fields` virgüllü
 * alan listesi (`tr.title`), her alan kendi kodunu taşır. Kodlar metne uçta çevrilir.
 */
export function fieldErrorsOf(cause: unknown): Readonly<Record<string, string>> {
  if (!(cause instanceof ApiError) || cause.errorCode !== 'content.validation_failed') {
    return {}
  }

  const fields = (cause.parameters['fields'] ?? '').split(',').filter((field) => field.length > 0)

  return Object.fromEntries(fields.map((field) => [field, cause.parameters[field] ?? '']))
}

/** R10 — sürüm çakışması mı (`409`). */
export function isConflict(cause: unknown): boolean {
  return (
    cause instanceof ApiError && (cause.errorCode === 'concurrency.lost' || cause.status === 409)
  )
}

/**
 * Hata kodunun katalog anahtarı: `content.title_too_long` → `content.fieldError.title_too_long`,
 * `text.invalid_characters` → `content.fieldError.text_invalid_characters` (`0029` D10).
 * *(CLARIFY B8:)* katalogda karşılığı olmayan kod genel alan hatasına düşer; kodun kendisi ya da
 * var olmayan bir anahtar ekrana çıkmaz.
 */
export function fieldErrorKey(code: string, locale: AppLocale): string {
  const candidate = `content.fieldError.${code.replace(/^content\./, '').replace(/\./g, '_')}`
  return catalogKeys(locale).includes(candidate) ? candidate : 'content.fieldError.generic'
}

/** `0029` D10 · AC-43 — okunamayan gövde formun genel satırına düşer (alan işaretlenmez). */
export function isInvalidBody(cause: unknown): boolean {
  return cause instanceof ApiError && cause.errorCode === INVALID_BODY
}

/** `0029` D10 · AC-43 — formun genel satırının anahtarı: okunamayan gövde kendi metniyle. */
export function failedKey(cause: unknown): string {
  return isInvalidBody(cause) ? 'content.error.request_invalid_body' : 'content.edit.failed'
}

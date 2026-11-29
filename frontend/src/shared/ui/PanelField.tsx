import { cleanInputValue } from '../lib/cleanText'
import { Field, type FieldProps } from './Field'

/**
 * `0029` **D11** — panelin alanı: `Field` + yasak karakter temizliği (yazma, yapıştırma). Parola
 * alanı temizlenmez (X1). Vitrin `Field`'i doğrudan kullanır; sunucu reddeder (D5) ve temizlik kodu
 * vitrinin ilk paketine girmez.
 */
export function PanelField(props: Omit<FieldProps, 'read'>) {
  return <Field {...props} read={props.type === 'password' ? undefined : cleanInputValue} />
}

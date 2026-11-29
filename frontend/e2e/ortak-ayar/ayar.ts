import { expect, type APIRequestContext, type Browser } from '@playwright/test'
import { oturumCerezleriniOku } from '../giris'

/**
 * `0030` **D17** — ortak alan ayarının e2e yardımcıları. Bu klasördeki dosyalar `ortak-ayar` projesinde,
 * öbür projelerin HEPSİNDEN SONRA ve tek işçiyle koşar (`playwright.config.ts`). Ayar yazan her e2e
 * dosyası burada olmalıdır (`AyarYalitimiKapisiTests`, AC-83).
 */
export const AYARLAR = '/api/admin/catalog/field-settings'

/** Tohum: tramer Opsiyonel + Gizli, parça haritası Opsiyonel + Görünür (D17). */
export const TOHUM = {
  damage_record_amount: { formState: 'optional', publicVisibility: 'hidden' },
  paint_change_map: { formState: 'optional', publicVisibility: 'visible' },
} as const

interface Satir {
  readonly fieldKey: keyof typeof TOHUM
  readonly formState: string
  readonly publicVisibility: string
  readonly version: number
}

/** Ayarı uçtan, okunan GÜNCEL sürümle tohuma döndürür; zaten tohumdaysa değişiklik yazılmaz. */
export async function tohumaDonAsync(request: APIRequestContext): Promise<void> {
  const yanit = await request.get(AYARLAR)
  expect(yanit.status(), 'ayar okunamadı').toBe(200)
  const { fields } = (await yanit.json()) as { fields: Satir[] }

  for (const satir of fields) {
    const hedef = TOHUM[satir.fieldKey]
    const kayit = await request.put(`${AYARLAR}/${satir.fieldKey}`, {
      data: { ...hedef, version: satir.version },
    })
    expect(kayit.status(), `${satir.fieldKey} tohuma dönmedi`).toBe(200)
  }
}

/** `afterAll` için: paylaşılan Yönetici çereziyle ayrı bir bağlam. */
export async function tohumaDonBaglamdaAsync(browser: Browser): Promise<void> {
  const cerezler = oturumCerezleriniOku()
  expect(cerezler, 'Yönetici çerezi yok; tohuma dönülemedi').not.toBeNull()
  const baglam = await browser.newContext()
  try {
    await baglam.addCookies(cerezler!)
    await tohumaDonAsync(baglam.request)
  } finally {
    await baglam.close()
  }
}

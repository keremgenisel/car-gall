import { expect, test, type Page } from '@playwright/test'
import { YONETICI_PAROLA } from '../global-setup'
import { yoneticiOlarakGirAsync } from '../giris'
import { kanit } from '../kanit'
import { kendiIlaniAsync } from '../kendiIlan'
import { tohumaDonAsync, tohumaDonBaglamdaAsync } from './ayar'

/**
 * `0030` **D16** — "eksik bilgi" işareti, gerçek yığında (AC-75). Ortak ayarı değiştirir: `ortak-ayar`
 * projesinde koşar (D17); `afterAll` ayarı uçtan tohuma döndürür.
 */
const SEED_KIMLIK = 'yonetici@cargallery.local'

test.afterAll(async ({ browser }) => {
  await tohumaDonBaglamdaAsync(browser)
})

async function haritaDurumuAsync(page: Page, durum: 'Zorunlu' | 'İsteğe bağlı'): Promise<void> {
  await page.goto('/admin/field-settings')
  const kart = page.getByTestId('field-setting-paint_change_map')
  await kart.getByRole('radio', { name: durum }).check()
  await kart.getByTestId('field-setting-save').click()
  await expect(kart.getByTestId('field-setting-saved')).toHaveText('Kaydedildi')
}

test('0030/AC-75: harita Zorunlu — panel listesinde haritasız aracın satırında eksik bilgi rozeti ve sayı satırı; vitrin detayı 200 ve "eksik" yok; Opsiyonel yapılınca ikisi kalkar', async ({
  page,
}) => {
  await yoneticiOlarakGirAsync(page, SEED_KIMLIK, YONETICI_PAROLA)
  await tohumaDonAsync(page.request)
  // `0034` D4 (genişleme) — kendi haritasız, yayındaki aracı: harita Zorunlu olmadan ÖNCE kurulur (yayın
  // ancak öyle mümkün). Tohumdan eşleme (yıl + km + tutar, iki listenin ilk 100'ü) birikmiş veride düşebilirdi.
  const { slug, vehicleId } = await kendiIlaniAsync(page, {})
  await page.goto('/admin/vehicles')
  await expect(page.getByTestId('vehicle-summary')).toBeVisible()
  await expect(page.getByTestId('vehicle-summary-missing')).toHaveCount(0)

  await haritaDurumuAsync(page, 'Zorunlu')

  const sayfa = await panelSayfasiAsync(page, vehicleId)
  await page.goto(`/admin/vehicles?page=${sayfa}`)
  await expect(page.getByTestId('vehicle-summary-missing')).toContainText(
    'araçta zorunlu bilgi eksik',
  )
  const satir = page.locator('tr').filter({ has: page.getByTestId(`vehicle-select-${vehicleId}`) })
  await expect(satir.getByTestId('vehicle-missing-info')).toHaveText('Eksik bilgi')
  await kanit(page, page.locator('.admin-page').first(), '0030-ac75.png')

  const detay = await page.request.get(`/api/catalog/showcase-listings/${slug}?locale=tr`)
  expect(detay.status()).toBe(200)
  const belge = await page.goto(`/tr/cars/${slug}`)
  expect(belge?.status()).toBe(200)
  await expect(page.locator('main')).toBeVisible()
  expect(await page.locator('body').innerText()).not.toContain('eksik')
  expect(await detay.text()).not.toContain('missing')

  await haritaDurumuAsync(page, 'İsteğe bağlı')
  await page.goto(`/admin/vehicles?page=${sayfa}`)
  await expect(page.getByTestId('vehicle-summary')).toBeVisible()
  await expect(page.getByTestId('vehicle-summary-missing')).toHaveCount(0)
  await expect(
    page
      .locator('tr')
      .filter({ has: page.getByTestId(`vehicle-select-${vehicleId}`) })
      .getByTestId('vehicle-missing-info'),
  ).toHaveCount(0)
})

/**
 * Aracın panel listesindeki sayfası (varsayılan sıralama ve sayfa boyutu; ekranla aynı uç). `0034` D4 genişlemesi
 * (AP-08): eski sınır 20 sayfaydı; sayfalama sonuna kadar okunur, bitmezse emniyet yüksek sesle düşer.
 */
async function panelSayfasiAsync(page: Page, vehicleId: string): Promise<number> {
  for (let sayfa = 1; ; sayfa++) {
    if (sayfa > 200) {
      throw new Error('sayfalama bitmedi: 200 sayfa okundu')
    }
    const govde = (await (
      await page.request.get(`/api/admin/vehicles?locale=tr&page=${sayfa}`)
    ).json()) as { items: { vehicleId: string }[]; totalPages: number }
    if (govde.items.some((item) => item.vehicleId === vehicleId)) {
      return sayfa
    }
    if (govde.items.length === 0 || sayfa >= govde.totalPages) {
      throw new Error(`${vehicleId} panel listesinde yok (${sayfa} sayfa okundu)`)
    }
  }
}

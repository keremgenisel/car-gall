import { expect, test, type Page } from '@playwright/test'
import { YONETICI_PAROLA } from '../global-setup'
import { yoneticiOlarakGirAsync } from '../giris'
import { kanit } from '../kanit'
import { tohumaDonAsync, tohumaDonBaglamdaAsync } from './ayar'

/**
 * `0030` **D16** — "eksik bilgi" işareti, gerçek yığında (AC-75). Ortak ayarı değiştirir: `ortak-ayar`
 * projesinde koşar (D17); `afterAll` ayarı uçtan tohuma döndürür.
 */
const SEED_KIMLIK = 'yonetici@cargallery.local'

test.afterAll(async ({ browser }) => {
  await tohumaDonBaglamdaAsync(browser)
})

interface PanelAraci {
  readonly vehicleId: string
  readonly vin: string
  readonly modelYear: number
  readonly mileageKilometers: number
  readonly price: { readonly amount: number | null }
  readonly hasMissingRequiredInfo: boolean
}

interface VitrinIlani {
  readonly slug: string
  readonly modelYear: number
  readonly mileageKilometers: number
  readonly price: { readonly amount: number | null }
}

/**
 * Haritası olmayan, vitrinde görünen bir aracın panel kaydı ve vitrin adresi. Panel ucu adres
 * taşımadığı için eşleme yıl, kilometre ve tutarla yapılır (seed bunları ilan başına değiştiriyor).
 */
async function haritasizYayindakiAsync(page: Page): Promise<{ arac: PanelAraci; slug: string }> {
  const panel = (await (
    await page.request.get('/api/admin/vehicles?locale=tr&page=1&pageSize=100')
  ).json()) as { items: PanelAraci[] }
  const vitrin = (await (
    await page.request.get('/api/catalog/showcase-listings?locale=tr&pageSize=100')
  ).json()) as { items: VitrinIlani[] }

  for (const arac of panel.items.filter((item) => item.hasMissingRequiredInfo)) {
    const eslesen = vitrin.items.filter(
      (ilan) =>
        ilan.modelYear === arac.modelYear &&
        ilan.mileageKilometers === arac.mileageKilometers &&
        ilan.price.amount === arac.price.amount,
    )
    if (eslesen.length === 1) {
      return { arac, slug: eslesen[0].slug }
    }
  }

  throw new Error('Haritasız ve vitrinde görünen tekil bir araç bulunamadı (seed)')
}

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
  await page.goto('/admin/vehicles')
  await expect(page.getByTestId('vehicle-summary')).toBeVisible()
  await expect(page.getByTestId('vehicle-summary-missing')).toHaveCount(0)

  await haritaDurumuAsync(page, 'Zorunlu')
  const { arac, slug } = await haritasizYayindakiAsync(page)

  const sayfa = await panelSayfasiAsync(page, arac.vehicleId)
  await page.goto(`/admin/vehicles?page=${sayfa}`)
  await expect(page.getByTestId('vehicle-summary-missing')).toContainText(
    'araçta zorunlu bilgi eksik',
  )
  const satir = page
    .locator('tr')
    .filter({ has: page.getByTestId(`vehicle-select-${arac.vehicleId}`) })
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
      .filter({ has: page.getByTestId(`vehicle-select-${arac.vehicleId}`) })
      .getByTestId('vehicle-missing-info'),
  ).toHaveCount(0)
})

/** Aracın panel listesindeki sayfası (varsayılan sıralama ve sayfa boyutu; ekranla aynı uç). */
async function panelSayfasiAsync(page: Page, vehicleId: string): Promise<number> {
  for (let sayfa = 1; sayfa <= 20; sayfa++) {
    const govde = (await (
      await page.request.get(`/api/admin/vehicles?locale=tr&page=${sayfa}`)
    ).json()) as { items: { vehicleId: string }[] }
    if (govde.items.some((item) => item.vehicleId === vehicleId)) {
      return sayfa
    }
    if (govde.items.length === 0) {
      break
    }
  }
  throw new Error(`${vehicleId} panel listesinde yok`)
}

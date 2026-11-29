import { expect, test, type Page } from '@playwright/test'
import { YONETICI_PAROLA } from '../global-setup'
import { yoneticiOlarakGirAsync } from '../giris'
import { kanit } from '../kanit'
import { tohumaDonAsync, tohumaDonBaglamdaAsync } from './ayar'

/**
 * `0030` — panelden alan görünürlüğü, gerçek yığında (AC-61, AC-62) ve ekranın görsel kanıtları
 * (DoD T2). Ortak ayarı değiştirir: `ortak-ayar` projesinde, en sonda, tek işçiyle koşar (D17).
 * `afterAll` ayarı uçtan tohuma döndürür; test patlasa da (AC-79).
 */
const SEED_KIMLIK = 'yonetici@cargallery.local'

test.describe.configure({ mode: 'serial' })

test.afterAll(async ({ browser }) => {
  await tohumaDonBaglamdaAsync(browser)
})

/** Vitrinde parça haritası olan ilk ilanın adresi; seed'e göre değişir, sabitlenmez. */
async function haritaliIlanAsync(page: Page): Promise<string> {
  const liste = (await (
    await page.request.get('/api/catalog/showcase-listings?locale=tr&pageSize=100')
  ).json()) as { items: { slug: string }[] }

  for (const { slug } of liste.items) {
    const detay = (await (
      await page.request.get(`/api/catalog/showcase-listings/${slug}?locale=tr`)
    ).json()) as { paintChangeMap?: unknown[] }
    if (Array.isArray(detay.paintChangeMap) && detay.paintChangeMap.length === 13) {
      return slug
    }
  }

  throw new Error('Vitrinde parça haritalı ilan yok (seed)')
}

async function haritayiKaydetAsync(page: Page, gorunurluk: 'Gizli' | 'Görünür'): Promise<void> {
  await page.goto('/admin/field-settings')
  const kart = page.getByTestId('field-setting-paint_change_map')
  await kart.getByRole('radio', { name: gorunurluk }).check()
  await kart.getByTestId('field-setting-save').click()
  await expect(kart.getByTestId('field-setting-saved')).toHaveText('Kaydedildi')
}

test.beforeEach(async ({ page }) => {
  await yoneticiOlarakGirAsync(page, SEED_KIMLIK, YONETICI_PAROLA)
  await tohumaDonAsync(page.request)
})

test('0030/AC-61: Yönetici parça haritasını panelden Gizli yapar, vitrin detayı yenilenince harita yok; Görünür yapılınca geri gelir — arada ilan kaydedilmez', async ({
  page,
}) => {
  const slug = await haritaliIlanAsync(page)

  await page.goto(`/tr/cars/${slug}`)
  await expect(page.getByTestId('paint-map')).toBeVisible()

  await haritayiKaydetAsync(page, 'Gizli')
  await page.goto(`/tr/cars/${slug}`)
  await expect(page.getByTestId('listing-detail').or(page.locator('main')).first()).toBeVisible()
  await expect(page.getByTestId('paint-map')).toHaveCount(0)

  await haritayiKaydetAsync(page, 'Görünür')
  await page.goto(`/tr/cars/${slug}`)
  await expect(page.getByTestId('paint-map')).toBeVisible()
})

test('0030/AC-62: panel dili ar iken ekran sağdan sola; kartın direction değeri rtl ve radyo düğmesi etiketin satır başı tarafında (Range)', async ({
  page,
}) => {
  // Panel dili sunucudan gelir: Host `/admin` belgesinin `<html lang dir>`'ini personelin tercih ettiği
  // dille basar (`adminLocale.ts`). Yalnız bu belge etiketi Arapçaya çevrilir; yön ve yerleşim gerçek
  // CSS'ten, kayıt ve okumalar gerçek oturumla gider.
  await page.route('**/admin/field-settings', async (route) => {
    const yanit = await route.fetch()
    const belge = (await yanit.text()).replace(/<html[^>]*>/, '<html lang="ar" dir="rtl">')
    await route.fulfill({ response: yanit, body: belge })
  })

  await page.goto('/admin/field-settings')
  const kart = page.getByTestId('field-setting-paint_change_map')
  await expect(kart.getByRole('group', { name: 'في نموذج المركبة' })).toBeVisible()
  await expect(page.locator('html')).toHaveAttribute('dir', 'rtl')

  const olcum = await kart.evaluate((kok) => {
    const etiket = kok.querySelector('label.field-settings__option')!
    const radyo = etiket.querySelector('input')!.getBoundingClientRect()
    const metin = etiket.querySelector('span')!.firstChild!
    const aralik = document.createRange()
    aralik.selectNodeContents(metin)
    const yazi = aralik.getBoundingClientRect()
    return {
      yon: getComputedStyle(kok).direction,
      radyoSol: radyo.left,
      yaziSag: yazi.right,
    }
  })

  expect(olcum.yon).toBe('rtl')
  // RTL'de satır başı sağdır: radyo yazının SAĞINDA.
  expect(olcum.radyoSol).toBeGreaterThanOrEqual(olcum.yaziSag)

  await kanit(page, page.locator('.admin-page'), '0030-ac62.png')
})

test('0030/DoD T2: görsel kanıtlar — ekran, devre dışı tramer, Kapalı hâli, 409 ve okuma hatası', async ({
  page,
}) => {
  await page.goto('/admin/field-settings')
  await expect(page.getByTestId('field-setting-paint_change_map')).toBeVisible()
  await kanit(page, page.locator('.admin-page'), '0030-ac51.png')
  await kanit(page, page.getByTestId('field-setting-damage_record_amount'), '0030-ac52.png')

  const harita = page.getByTestId('field-setting-paint_change_map')
  await harita.getByRole('radio', { name: 'Kapalı' }).check()
  await expect(harita.getByTestId('field-setting-visibility-note')).toHaveText(
    'Alan kapalıyken vitrinde görünmez.',
  )
  await kanit(page, harita, '0030-ac53.png')

  // 409 — sunucuya gitmez; çakışma yanıtı taklit edilir (ayar değişmez).
  await page.route('**/api/admin/catalog/field-settings/paint_change_map', (route) =>
    route.fulfill({
      status: 409,
      contentType: 'application/problem+json',
      json: { type: 'about:blank', status: 409, errorCode: 'concurrency.lost' },
    }),
  )
  await harita.getByTestId('field-setting-save').click()
  await expect(harita.getByTestId('field-setting-conflict')).toBeVisible()
  await kanit(page, harita, '0030-ac58.png')
  await page.unrouteAll({ behavior: 'ignoreErrors' })

  await page.route('**/api/admin/catalog/field-settings', (route) =>
    route.fulfill({ status: 500, json: { errorCode: 'api.unavailable', traceId: 'trace-0030' } }),
  )
  await page.goto('/admin/field-settings')
  await expect(page.getByTestId('field-settings-error')).toBeVisible()
  await expect(page.locator('body')).not.toContainText('trace-0030')
  await kanit(page, page.locator('.admin-page'), '0030-ac50.png')
})

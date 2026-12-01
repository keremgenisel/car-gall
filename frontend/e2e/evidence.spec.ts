import { expect, test, type Page } from '@playwright/test'
import { YONETICI_PAROLA } from './global-setup'
import { yoneticiOlarakGirAsync } from './giris'
import { pngUret } from './gorsel'
import { kanit, kanitSayfa } from './kanit'

// Yalnız `--project=masaustu` ile çağrılır; iki profilde koşmak aynı dosyaları üzerine yazardı.

/**
 * `0034` D4 — vitrinin ilk sayfasında belirli bir ilan türü arayan test o ilanı KENDİ kurar: panel ucundan
 * kayıt, hazır görsel, yayın (ve gerekirse rezerve). Sonra koşuya özgü bir kilometreyle süzülmüş listeye gider ve
 * kartı kendi adresiyle (slug) bulur. Birikmiş veri (e2e'nin öne çıkardığı ilanlar ilk 24'ü doldurur) testi
 * kırmızıya çeviremez.
 */
async function kendiIlaniAsync(
  page: Page,
  secenek: { readonly fiyatSorunuz?: boolean; readonly rezerve?: boolean },
): Promise<{ kilometre: number; slug: string }> {
  const kilometre = 300_001 + Math.floor(Math.random() * 600_000)
  await yoneticiOlarakGirAsync(page, 'yonetici@cargallery.local', YONETICI_PAROLA)
  const olustur = await page.request.post('/api/admin/vehicles', {
    data: {
      branchId: '00000000-0000-7000-8000-00000000b001',
      vehicleModelId: '0192c000-0000-7000-8000-00000000000a',
      bodyType: 'suv',
      fuelType: 'diesel',
      transmissionType: 'automatic',
      drivetrainType: 'front-wheel-drive',
      trimLevel: 'comfort',
      color: { tr: 'Beyaz' },
      modelYear: 2019,
      mileageKilometers: kilometre,
      priceAmount: secenek.fiyatSorunuz ? null : 750000,
      priceOnRequest: secenek.fiyatSorunuz ?? false,
      vin: `EVD${kilometre}`.padEnd(17, '0'),
    },
  })
  expect(olustur.status()).toBe(201)
  const { vehicleId } = (await olustur.json()) as { vehicleId: string }

  const yukle = await page.request.post('/api/admin/media/assets', {
    multipart: { file: { name: 'arac.png', mimeType: 'image/png', buffer: pngUret() } },
  })
  expect(yukle.status()).toBe(202)
  const { id } = (await yukle.json()) as { id: string }
  await expect(async () => {
    const varlik = (await (await page.request.get(`/api/admin/media/assets/${id}`)).json()) as {
      status: number
    }
    expect(varlik.status).toBe(3)
  }).toPass({ timeout: 60_000 })
  expect(
    (
      await page.request.put(`/api/admin/vehicles/${vehicleId}/media`, {
        data: { mediaAssetIds: [id] },
      })
    ).status(),
  ).toBe(204)
  expect((await page.request.post(`/api/admin/vehicles/${vehicleId}/publish`)).status()).toBe(204)
  if (secenek.rezerve) {
    expect((await page.request.post(`/api/admin/vehicles/${vehicleId}/reserve`)).status()).toBe(204)
  }

  const vitrin = (await (
    await page.request.get(
      `/api/catalog/showcase-listings?locale=tr&mileageMin=${kilometre}&mileageMax=${kilometre}`,
    )
  ).json()) as { items: { slug: string }[] }
  expect(vitrin.items).toHaveLength(1)
  return { kilometre, slug: vitrin.items[0]!.slug }
}

/** Kendi kurduğu ilanın kartı: koşuya özgü km süzgeciyle, kartın kendi adresiyle. */
async function kendiKartiAsync(page: Page, ilan: { kilometre: number; slug: string }) {
  await page.goto(`/tr/cars?mileageMin=${ilan.kilometre}&mileageMax=${ilan.kilometre}`)
  return page.getByTestId('listing-card').filter({ has: page.locator(`a[href*="/${ilan.slug}"]`) })
}

test('0001/AC-2: rezerve rozeti', async ({ page }) => {
  const ilan = await kendiIlaniAsync(page, { rezerve: true })
  const rezerveKart = await kendiKartiAsync(page, ilan)
  await expect(rezerveKart).toBeVisible()
  await expect(rezerveKart).toContainText('Rezerve')
  await kanit(page, rezerveKart, '0001-ac2.png')
})

test('0001/AC-10: seçili sayı ve seçimi temizle — üç locale', async ({ page }) => {
  for (const [locale, suv] of [
    ['tr', 'SUV'],
    ['en', 'SUV'],
    ['ar', 'دفع رباعي'],
  ] as const) {
    await page.goto(`/${locale}/cars`)
    await page.getByRole('checkbox', { name: suv }).check()
    await kanit(page, '[data-testid="body-type-filter"]', `0001-ac10-${locale}.png`)
  }
})

test('0001/AC-12: kasa tipi public değilken çubuk gösterilmez', async ({ page }) => {
  await page.route('**/api/catalog/field-settings', async (route) => {
    await route.fulfill({
      json: {
        fields: [{ fieldKey: 'body_type', isOpen: true, isPublic: false, isFilterable: false }],
      },
    })
  })
  await page.goto('/tr/cars')
  await expect(page.getByTestId('listing-card').first()).toBeVisible()
  await kanit(page, '.page', '0001-ac12.png')
})

test('0001/AC-20: kart alanları ve sayı biçimlendirmesi — üç locale', async ({ page }) => {
  for (const locale of ['tr', 'en', 'ar'] as const) {
    await page.goto(`/${locale}/cars`)
    await kanit(page, '[data-testid="listing-card"]', `0001-ac20-${locale}.png`)
  }
})

test('0001/AC-21: fiyat sorunuz', async ({ page }) => {
  const ilan = await kendiIlaniAsync(page, { fiyatSorunuz: true })
  const kart = await kendiKartiAsync(page, ilan)
  await expect(kart).toBeVisible()
  await expect(kart).toContainText('Fiyat sorunuz')
  await kanit(page, kart, '0001-ac21.png')
})

test('0001/AC-22: KWD üç ondalık — üç locale', async ({ page }) => {
  // Kurulum para birimi dağıtım yapılandırmasıdır; KWD kurulumu API yanıtı üzerinden kurulur.
  await page.route('**/api/catalog/showcase-listings*', async (route) => {
    const response = await route.fetch()
    const body = await response.json()
    body.items = body.items.map((item: Record<string, unknown>) => ({
      ...item,
      price: { onRequest: false, amount: 1250.5, currencyCode: 'KWD', minorUnitExponent: 3 },
    }))
    await route.fulfill({ response, json: body })
  })

  for (const locale of ['tr', 'en', 'ar'] as const) {
    await page.goto(`/${locale}/cars`)
    const fiyat = page.locator('.listing-card__price').first()
    await expect(fiyat).toContainText('250')
    await kanit(page, '[data-testid="listing-card"]', `0001-ac22-${locale}.png`)
  }
})

test('0001/AC-25: yükleniyor iskeleti', async ({ page }) => {
  await page.route('**/api/catalog/showcase-listings*', async (route) => {
    await new Promise((resolve) => setTimeout(resolve, 2000))
    await route.continue()
  })
  await page.goto('/tr/cars')
  await expect(page.getByTestId('list-skeleton')).toBeVisible()
  await kanit(page, '[data-testid="list-skeleton"]', '0001-ac25.png')
})

test('0001/AC-26: daraltma sonucu boş', async ({ page }) => {
  await page.route('**/api/catalog/showcase-listings*', async (route) => {
    const daraltilmis = new URL(route.request().url()).searchParams.getAll('bodyType').length > 0
    await route.fulfill({
      json: daraltilmis
        ? { items: [], page: 1, pageSize: 24, totalCount: 0, totalPages: 0 }
        : { items: [], page: 1, pageSize: 24, totalCount: 42, totalPages: 2 },
    })
  })
  await page.goto('/tr/cars?bodyType=suv')
  await kanit(page, '[data-testid="empty-by-filter"]', '0001-ac26.png')
})

test('0001/AC-27: vitrinde hiç ilan yok', async ({ page }) => {
  await page.route('**/api/catalog/showcase-listings*', async (route) => {
    await route.fulfill({
      json: { items: [], page: 1, pageSize: 24, totalCount: 0, totalPages: 0 },
    })
  })
  await page.goto('/tr/cars?bodyType=suv')
  await kanit(page, '[data-testid="empty-showcase"]', '0001-ac27.png')
})

test('0001/AC-28: hata durumu', async ({ page }) => {
  await page.route('**/api/catalog/showcase-listings*', async (route) => {
    await route.fulfill({
      status: 500,
      json: { errorCode: 'catalog.unavailable', traceId: '00-abc-123-01' },
    })
  })
  await page.goto('/tr/cars')
  await kanit(page, '[data-testid="list-error"]', '0001-ac28.png')
})

test('0001/AC-29: kasa tipi etiketleri — üç locale', async ({ page }) => {
  for (const locale of ['tr', 'en', 'ar'] as const) {
    await page.goto(`/${locale}/cars`)
    await kanit(page, '[data-testid="body-type-filter"]', `0001-ac29-${locale}.png`)
  }
})

test('0001/AC-30: Arapça RTL — ızgara ve sayfalama', async ({ page }) => {
  await page.goto('/ar/cars')
  await expect(page.locator('html')).toHaveAttribute('dir', 'rtl')

  // Kriter ızgarayı VE sayfalama denetimlerini kapsıyor; tek kadraj ikisini birden
  // almıyordu (QA D11). İki kanıt üretilir.
  await kanitSayfa(page, '0001-ac30-ar.png')

  // Kabuk geldikten sonra sayfada iki <nav> var (dil değiştirici + sayfalama).
  const sayfalama = page.locator('.pagination')
  await sayfalama.scrollIntoViewIfNeeded()
  await expect(sayfalama).toBeVisible()
  await kanit(page, sayfalama, '0001-ac30-ar-b.png')
})

test('0001/AC-31: sonuç sayısı ICU çoğul — Arapça', async ({ page }) => {
  await page.goto('/ar/cars')
  await kanit(page, '[data-testid="result-count"]', '0001-ac31-ar.png')
})

test('0001/AC-32: görsel alt metni', async ({ page }) => {
  await page.goto('/ar/cars')
  const alt = await page.locator('.listing-card__image').first().getAttribute('alt')
  expect(alt).toBeTruthy()

  // alt metni görüntüde görünmez; kanıt için görselin üstüne basılır.
  await page
    .getByTestId('listing-card')
    .first()
    .evaluate((node, metin) => {
      const etiket = node.ownerDocument.createElement('p')
      etiket.textContent = `alt="${metin}"`
      etiket.style.cssText =
        'margin:0;padding:8px;font:14px monospace;background:#16191d;color:#fff'
      node.prepend(etiket)
    }, alt)

  await kanit(page, '[data-testid="listing-card"]', '0001-ac32-ar.png')
})

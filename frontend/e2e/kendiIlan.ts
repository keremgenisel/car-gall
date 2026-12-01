import { expect, type Page } from '@playwright/test'
import { YONETICI_PAROLA } from './global-setup'
import { yoneticiOlarakGirAsync } from './giris'
import { pngUret } from './gorsel'

/**
 * `0034` D4 — vitrinin ilk sayfasında belirli bir ilan türü arayan test o ilanı KENDİ kurar: panel ucundan
 * kayıt, hazır görsel, yayın (ve gerekirse rezerve). Sonra koşuya özgü bir kilometreyle süzülmüş listeye gider ve
 * kartı kendi adresiyle (slug) bulur. Birikmiş veri (e2e'nin öne çıkardığı ilanlar ilk 24'ü doldurur) testi
 * kırmızıya çeviremez.
 */
export async function kendiIlaniAsync(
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
export async function kendiKartiAsync(page: Page, ilan: { kilometre: number; slug: string }) {
  await page.goto(`/tr/cars?mileageMin=${ilan.kilometre}&mileageMax=${ilan.kilometre}`)
  return page.getByTestId('listing-card').filter({ has: page.locator(`a[href*="/${ilan.slug}"]`) })
}

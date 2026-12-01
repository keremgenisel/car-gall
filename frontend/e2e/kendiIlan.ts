import { expect, type Page } from '@playwright/test'
import { YONETICI_PAROLA } from './global-setup'
import { yoneticiOlarakGirAsync } from './giris'
import { pngUret } from './gorsel'

/** Parça haritasının 13 parçası (`src/shared/lib/paintChange.ts` ile aynı sıra). */
const PARCALAR = [
  'front_bumper',
  'hood',
  'roof',
  'trunk_lid',
  'rear_bumper',
  'left_front_fender',
  'left_front_door',
  'left_rear_door',
  'left_rear_fender',
  'right_front_fender',
  'right_front_door',
  'right_rear_door',
  'right_rear_fender',
] as const

/**
 * `0034` D4 — vitrinin ilk sayfasında belirli bir ilan türü arayan test o ilanı KENDİ kurar: panel ucundan
 * kayıt, hazır görsel, yayın (ve gerekirse rezerve). Sonra koşuya özgü bir kilometreyle süzülmüş listeye gider ve
 * kartı kendi adresiyle (slug) bulur. Birikmiş veri (e2e'nin öne çıkardığı ilanlar ilk 24'ü doldurur) testi
 * kırmızıya çeviremez.
 */
export async function kendiIlaniAsync(
  page: Page,
  secenek: {
    readonly fiyatSorunuz?: boolean
    readonly rezerve?: boolean
    /** Parça haritası 13 parçasıyla (hepsi orijinal) kaydedilir; yoksa harita boş kalır. */
    readonly parcaHaritasi?: boolean
  },
): Promise<{ kilometre: number; slug: string; vehicleId: string }> {
  const kilometre = 300_001 + Math.floor(Math.random() * 600_000)
  await yoneticiOlarakGirAsync(page, 'yonetici@cargallery.local', YONETICI_PAROLA)
  const govde = {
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
  }
  const olustur = await page.request.post('/api/admin/vehicles', { data: govde })
  expect(olustur.status()).toBe(201)
  const { vehicleId } = (await olustur.json()) as { vehicleId: string }

  if (secenek.parcaHaritasi) {
    const guncelle = await page.request.put(`/api/admin/vehicles/${vehicleId}`, {
      data: {
        ...govde,
        optionalValues: [
          {
            fieldKey: 'paint_change_map',
            value: null,
            values: null,
            partMap: PARCALAR.map((part) => ({ part, state: 'original' })),
          },
        ],
      },
    })
    expect(guncelle.status()).toBe(204)
  }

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
  return { kilometre, slug: vitrin.items[0]!.slug, vehicleId }
}

/** Kendi kurduğu ilanın kartı: koşuya özgü km süzgeciyle, kartın kendi adresiyle. */
export async function kendiKartiAsync(page: Page, ilan: { kilometre: number; slug: string }) {
  await page.goto(`/tr/cars?mileageMin=${ilan.kilometre}&mileageMax=${ilan.kilometre}`)
  return page.getByTestId('listing-card').filter({ has: page.locator(`a[href*="/${ilan.slug}"]`) })
}

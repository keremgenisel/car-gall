import { expect, test, type Page } from '@playwright/test'
import { YONETICI_PAROLA } from './global-setup'
import { pngUret } from './gorsel'
import { yoneticiOlarakGirAsync as ortakYoneticiOlarakGirAsync } from './giris'
import { modeliOlanMarkayiSecAsync } from './marka'

/**
 * `0012b`'nin kritik akışı — `docs/testing.md` § 3'ün **üçüncü** akışı:
 * *"personel giriş yapar → araç ekler → **yayına alır → vitrinde görünür**"*.
 *
 * <p>Son iki adım bu spec'e kadar hiçbir yoldan koşturulamıyordu: `VehicleCatalog`'un
 * yazma ucu yoktu ve vitrin okuma modeline yazan tek üretim yolu geliştirme seed'iydi.</p>
 */

const SEED_KIMLIK = 'yonetici@cargallery.local'

function benzersizSase(onek: string) {
  return `${onek}${Date.now()}${Math.random().toString(36).slice(2, 6)}`.slice(0, 32)
}

/**
 * `0013` D28/D46 — giriş yolu ortak yardımcıya taşındı (`e2e/giris.ts`): Yönetici'de
 * ikinci adım zorunlu (D30) ve giriş artık iki fazlı. Bu dosyanın iddiaları DEĞİŞMEDİ.
 */
async function yoneticiOlarakGirAsync(page: Page) {
  await ortakYoneticiOlarakGirAsync(page, SEED_KIMLIK, YONETICI_PAROLA)
}

async function aracKaydetAsync(page: Page, sase: string, kilometre = 48_500) {
  await page.goto('/admin/vehicle-new')
  await expect(page.getByTestId('vehicle-form')).toBeVisible()

  for (const alan of [
    'Şube',
    'Marka',
    'Model',
    'Kasa tipi',
    'Donanım paketi',
    'Yakıt',
    'Vites',
    'Çekiş',
  ]) {
    if (alan === 'Marka') {
      await modeliOlanMarkayiSecAsync(page)

      continue
    }

    const secim = page.getByLabel(alan, { exact: true })
    const deger = await secim.locator('option').nth(1).getAttribute('value')

    expect(deger, alan).not.toBeNull()
    await secim.selectOption(deger!)
  }

  await page.getByLabel('Model yılı', { exact: true }).fill('2021')
  await page.getByLabel('Kilometre', { exact: true }).fill(String(kilometre))
  await page.getByLabel('Renk', { exact: true }).fill('Gece Mavisi')
  await page.getByLabel('Şase numarası', { exact: true }).fill(sase)
  await page.getByLabel('Fiyat', { exact: true }).fill('1250000')

  await page.getByRole('button', { name: 'Aracı kaydet' }).press('Enter')
  await expect(page.getByTestId('vehicle-saved')).toBeVisible()
}

async function aracaGitAsync(page: Page, sase: string): Promise<string> {
  const yanit = await page.request.get(
    '/api/admin/vehicles?locale=tr&page=1&pageSize=100&sort=recently-added',
  )

  expect(yanit.ok()).toBe(true)

  const govde = (await yanit.json()) as { items: { vehicleId: string; vin: string }[] }
  const arac = govde.items.find((item) => item.vin === sase)

  expect(arac, `şase ${sase} listede bulunamadı`).toBeTruthy()

  await page.goto(`/admin/vehicles/${arac!.vehicleId}`)
  await expect(page.getByTestId('vehicle-edit-form')).toBeVisible()

  return arac!.vehicleId
}

/** Fotoğraf yükler, araca bağlar ve HAZIR olmasını bekler (0012a'nın yüzeyi). */
async function hazirFotografAsync(page: Page, vehicleId: string) {
  await page.goto(`/admin/vehicles/${vehicleId}/media`)
  await expect(page.getByTestId('vehicle-media-upload')).toBeVisible()

  await page.getByLabel('Fotoğraf ekle', { exact: true }).setInputFiles({
    name: 'arac.png',
    mimeType: 'image/png',
    buffer: pngUret(),
  })

  await page.getByTestId('vehicle-media-upload-submit').click()
  await expect(page.getByTestId(/^vehicle-media-item-/)).toHaveCount(1)

  await page.getByTestId('vehicle-media-save').click()
  await expect(page.getByTestId('vehicle-media-saved')).toBeVisible()

  // İşleme hattı turlarla çalışıyor; sabit bekleme makinenin hızına bağlı olurdu.
  await expect(async () => {
    await page.reload()
    await expect(page.getByText('Hazır', { exact: true })).toHaveCount(1)
  }).toPass({ timeout: 60_000 })
}

test('0012b/AC-1, 0012b/AC-41: araç yayına alınır ve vitrinde görünür', async ({ page }) => {
  const sase = benzersizSase('E2EYAY')
  // `0034` D4 (genişleme) — koşuya özgü kilometre: vitrin ilanı bununla süzülür. İlk 100'e bakmak, öne
  // çıkarılmış ilanlar biriktiğinde yeni ve öne çıkarılmamış ilanı sayfanın dışında bırakıyordu.
  const kilometre = 400_001 + Math.floor(Math.random() * 500_000)

  await yoneticiOlarakGirAsync(page)
  await aracKaydetAsync(page, sase, kilometre)
  const vehicleId = await aracaGitAsync(page, sase)

  // Fotoğraf YOKKEN yayın reddediliyor ve eksikler LİSTE hâlinde görünüyor (AC-9).
  await page.getByTestId('vehicle-action-publish').click()

  const red = page.getByTestId('vehicle-action-error')

  await expect(red).toContainText('En az bir fotoğrafın hazır olması gerekiyor')
  await expect(page.locator('body')).not.toContainText('vehicle.cannot_publish')

  await hazirFotografAsync(page, vehicleId)

  await page.goto(`/admin/vehicles/${vehicleId}`)
  await page.getByTestId('vehicle-action-publish').click()
  await expect(page.getByTestId('vehicle-action-done')).toBeVisible()

  // Ziyaretçi tarafı: oturum YOK ve ilan vitrinde.
  const vitrin = await page.request.get(
    `/api/catalog/showcase-listings?locale=tr&mileageMin=${kilometre}&mileageMax=${kilometre}`,
  )

  expect(vitrin.ok()).toBe(true)

  const sayfa = (await vitrin.json()) as { items: { slug: string }[] }

  // `0021` — form seçenekleri SIRAYLA seçiyor: ilk marka (alfabetik) BMW, ilk modeli 3 Serisi.
  // Adres marka + model kanonik adından üretilir (C2). Önceki hâli tek markalı tohumun 2021
  // model yıllı bir Corolla'sına yaslanıyordu ve yayınlanan aracı ölçmüyordu.
  expect(sayfa.items).toHaveLength(1)
  expect(sayfa.items[0]!.slug.startsWith('bmw-3-serisi-2021-')).toBe(true)
})

test('0012b/AC-11, 0012b/AC-13: yayındaki ilan rezerve edilir ve satıldı işaretlenir', async ({
  page,
}) => {
  const sase = benzersizSase('E2EREZ')

  await yoneticiOlarakGirAsync(page)
  await aracKaydetAsync(page, sase)
  const vehicleId = await aracaGitAsync(page, sase)
  await hazirFotografAsync(page, vehicleId)

  await page.goto(`/admin/vehicles/${vehicleId}`)
  await page.getByTestId('vehicle-action-publish').click()
  await expect(page.getByTestId('vehicle-action-done')).toBeVisible()

  await page.getByTestId('vehicle-action-reserve').click()
  await expect(page.getByTestId('vehicle-action-done')).toBeVisible()
  await expect(page.getByTestId('vehicle-actions')).toContainText('Rezerve')

  await page.getByTestId('vehicle-action-sold').click()
  await expect(page.getByTestId('vehicle-action-done')).toBeVisible()

  // A4 — `Satıldı` ticari olarak terminaldir: yayına alma düğmesi HİÇ basılmıyor. Tek geri
  // dönüş `0023`'ün gerekçeli "Satışı geri al"ıdır ve oturum Yöneticinin (R12).
  await expect(page.getByTestId('vehicle-action-publish')).toHaveCount(0)
  await expect(page.getByTestId('vehicle-action-revert-sale')).toBeVisible()
})

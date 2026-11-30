import { expect, test, type APIRequestContext, type Page, type TestInfo } from '@playwright/test'
import { MAILPIT } from '../bulten'
import { YONETICI_PAROLA } from '../global-setup'
import { yoneticiOlarakGirAsync } from '../giris'
import { pngUret } from '../gorsel'
import { kanit } from '../kanit'

/**
 * `0033` — talepte kişisel bilgileri silme, GERÇEK yığında: araç yayınlanır, ziyaretçi aynı telefonla iki talep
 * bırakır, Yönetici ilgili talebi bağlantıdan açar, onay görünümünden siler; detay ve liste yeniden okunur. Mailpit
 * ölçüsü sayı farkıyla yapılır (D16).
 *
 * <p><b>Neden `ortak-ayar` projesinde:</b> talep listesinin satırları ve Mailpit sayıları GLOBAL; öbür projeler
 * paralel koşarken fark ölçüsü kırılırdı (`0032` AP-08 kararı).</p>
 */

const SEED = 'yonetici@cargallery.local'
const SUBE = '00000000-0000-7000-8000-00000000b001'
const MODEL = '0192c000-0000-7000-8000-00000000000a'

test.describe.configure({ mode: 'serial' })

interface Talep {
  readonly id: string
  readonly ad: string
  readonly telefon: string
  readonly eposta: string
  readonly mesaj: string
}

async function yayindaIlanAsync(page: Page): Promise<string> {
  const kilometre = 600_000 + (Date.now() % 90_000)
  const olustur = await page.request.post('/api/admin/vehicles', {
    data: {
      branchId: SUBE,
      vehicleModelId: MODEL,
      bodyType: 'sedan',
      fuelType: 'diesel',
      transmissionType: 'automatic',
      drivetrainType: 'front-wheel-drive',
      trimLevel: 'comfort',
      color: { tr: 'Beyaz' },
      modelYear: 2021,
      mileageKilometers: kilometre,
      priceAmount: 850000,
      priceOnRequest: false,
      vin: `SIL${kilometre}`.padEnd(17, '0'),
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

  const vitrin = (await (
    await page.request.get(
      `/api/catalog/showcase-listings?locale=tr&mileageMin=${kilometre}&mileageMax=${kilometre}`,
    )
  ).json()) as { items: { slug: string }[] }
  return vitrin.items[0]!.slug
}

function isaret(): string {
  const ek = `${Date.now().toString(36)}${Math.random().toString(36).slice(2, 6)}`
  return ek.replace(/[0-9]/g, (r) => 'abcdefghij'[Number(r)]!)
}

async function talepBirakAsync(
  api: APIRequestContext,
  slug: string,
  telefon: string,
): Promise<Talep> {
  const harf = isaret()
  const veri = {
    ad: `Silme Müşterisi ${harf}`,
    telefon,
    eposta: `silme-${harf}@ornek.com`,
    mesaj: `Silinecek mesaj ${harf}\nİkinci satır`,
  }
  const yanit = await api.post('/api/leads', {
    headers: { 'Idempotency-Key': `e2e-silme-${harf}` },
    data: {
      listingSlug: slug,
      leadType: 'call_back',
      locale: 'tr',
      fullName: veri.ad,
      phone: veri.telefon,
      email: veri.eposta,
      message: veri.mesaj,
      consentGiven: true,
    },
  })
  expect(yanit.status(), await yanit.text()).toBe(201)
  return { id: ((await yanit.json()) as { leadId: string }).leadId, ...veri }
}

/** Mailpit'te adrese giden ileti sayısı. */
async function iletiSayisiAsync(api: APIRequestContext, adres: string): Promise<number> {
  const yanit = await api.get(
    `${MAILPIT}/api/v1/search?query=${encodeURIComponent(`to:"${adres}"`)}`,
  )
  return ((await yanit.json()) as { messages_count: number }).messages_count
}

async function kanitYaz(page: Page, testInfo: TestInfo, hedef: string, dosya: string) {
  if (testInfo.project.name === 'ortak-ayar') {
    await kanit(page, hedef, dosya)
  }
}

function telefonUret(): string {
  return `+90533${String(Date.now()).slice(-7)}`
}

test("0033/AC-42, AC-46, AC-47, AC-58, AC-59, AC-51 (ilk yarı): aynı telefonla iki talep; ilgili talep bağlantıdan açılır ve onaylı silinir; detay yeniden okunur, kişisel alanlar DOM'da yok; kaynağa dönünce silinen listede yok; liste anonim gösterir; ziyaretçi iletisi silmeden önce bir kez geldi", async ({
  page,
}, testInfo) => {
  await yoneticiOlarakGirAsync(page, SEED, YONETICI_PAROLA)
  const slug = await yayindaIlanAsync(page)
  const telefon = telefonUret()
  const kaynak = await talepBirakAsync(page.request, slug, telefon)
  const ilgili = await talepBirakAsync(page.request, slug, telefon)

  // AC-51 (ilk yarı) — silmeden önce bırakılan talebin ziyaretçi iletisi Mailpit'te tam bir kez.
  await expect
    .poll(() => iletiSayisiAsync(page.request, ilgili.eposta), {
      timeout: 30_000,
      intervals: [1_000],
    })
    .toBe(1)

  // AC-58 — detay isteği sorgu ve gövde taşımaz; ilgili talepler için başka istek yok.
  const istekler: { yol: string; metot: string; govde: string | null }[] = []
  page.on('request', (istek) => {
    const url = new URL(istek.url())
    if (url.pathname.startsWith('/api/admin/leads')) {
      istekler.push({
        yol: url.pathname + url.search,
        metot: istek.method(),
        govde: istek.postData(),
      })
    }
  })

  await page.goto(`/admin/leads/${kaynak.id}`)
  const bolum = page.getByTestId('lead-related')
  await expect(bolum.getByTestId(`lead-related-${ilgili.id}`)).toBeVisible()
  // AC-59 — ilgili talep bölümünde kaynağın ve ilgili talebin adı, telefonu, e-postası yok.
  const bolumMetni = (await bolum.innerHTML()) ?? ''
  for (const deger of [
    kaynak.ad,
    kaynak.telefon,
    kaynak.eposta,
    ilgili.ad,
    ilgili.telefon,
    ilgili.eposta,
  ]) {
    expect(bolumMetni, deger).not.toContain(deger)
  }
  await kanitYaz(page, testInfo, '[data-testid="lead-related"]', '0033-ac46-ilgili.png')
  expect(istekler.filter((istek) => istek.yol === `/api/admin/leads/${kaynak.id}`)).toEqual([
    { yol: `/api/admin/leads/${kaynak.id}`, metot: 'GET', govde: null },
  ])
  expect(istekler.every((istek) => !istek.yol.includes('?'))).toBe(true)
  expect(
    istekler.map((istek) => istek.yol).filter((yol) => yol !== `/api/admin/leads/${kaynak.id}`),
  ).toEqual([])

  // İlgili talebe bağlantıdan geç; düğme ve onay görünümü.
  await bolum.getByTestId(`lead-related-${ilgili.id}`).click()
  await expect(page).toHaveURL(new RegExp(`/admin/leads/${ilgili.id}$`))
  await expect(page.getByTestId('lead-name')).toContainText(ilgili.ad)
  await kanitYaz(page, testInfo, '[data-testid="admin-shell"]', '0033-ac38-dugme.png')

  await page.getByTestId('lead-anonymize').click()
  const gorunum = page.getByTestId('lead-anonymize-dialog')
  await expect(gorunum).toBeVisible()
  await expect(gorunum.getByTestId('lead-anonymize-cancel')).toBeFocused()
  await expect(gorunum).not.toContainText(ilgili.ad)
  await kanitYaz(page, testInfo, '[data-testid="lead-anonymize-dialog"]', '0033-ac39-onay.png')

  // AC-40 (gerçek tarayıcı) — Esc kapatır, odak düğmeye döner, istek gitmez.
  await page.keyboard.press('Escape')
  await expect(gorunum).toBeHidden()
  await expect(page.getByTestId('lead-anonymize')).toBeFocused()
  expect(istekler.some((istek) => istek.yol.endsWith('/anonymize'))).toBe(false)

  // AC-42 — onay; detay yeniden okunur.
  await page.getByTestId('lead-anonymize').click()
  await gorunum.getByTestId('lead-anonymize-confirm').click()
  await expect(page.getByTestId('lead-anonymized-at')).toContainText('tarihinde silindi')
  await expect(page.getByTestId('lead-anonymize')).toHaveCount(0)
  const detay = page.getByTestId('lead-detail')
  for (const deger of [ilgili.ad, ilgili.telefon, ilgili.eposta, ilgili.mesaj.split('\n')[0]!]) {
    await expect(detay).not.toContainText(deger)
  }
  expect(await page.locator('a[href^="tel:"], a[href^="mailto:"]').count()).toBe(0)
  expect(
    istekler
      .filter((istek) => istek.yol === `/api/admin/leads/${ilgili.id}/anonymize`)
      .map((istek) => istek.metot),
  ).toEqual(['POST'])
  await kanitYaz(page, testInfo, '[data-testid="admin-shell"]', '0033-ac42-silinmis.png')

  // AC-46 — kaynağa dönünce silinen talep ilgili listede yok (liste boşsa bölüm yok).
  await page.goto(`/admin/leads/${kaynak.id}`)
  await expect(page.getByTestId('lead-detail')).toBeVisible()
  await expect(page.getByTestId(`lead-related-${ilgili.id}`)).toHaveCount(0)

  // AC-47 — listede silinen talebin adı yerine anonim gösterim.
  await page.goto('/admin/leads')
  const satir = page.getByTestId(`lead-row-${ilgili.id}`)
  await expect(satir).toBeVisible()
  await expect(satir.locator('.lead-list__anonymized')).toBeVisible()
  await expect(satir).not.toContainText(ilgili.ad)
})

test("0033/AC-51 (ikinci yarı): kuyruk işlenmeden silinen talep için Mailpit'e yeni ileti gelmez; aynı turda silinmeyen talebin iletisi gelir (pozitif kontrol)", async ({
  page,
}) => {
  await yoneticiOlarakGirAsync(page, SEED, YONETICI_PAROLA)
  const slug = await yayindaIlanAsync(page)

  // Silinen talep: bırakılır ve HEMEN silinir (outbox ve kuyruk 5 sn'lik turlarla çalışır).
  const silinen = await talepBirakAsync(page.request, slug, telefonUret())
  const silindi = await page.request.post(`/api/admin/leads/${silinen.id}/anonymize`)
  expect(silindi.status()).toBe(204)
  const kontrol = await talepBirakAsync(page.request, slug, `+90534${String(Date.now()).slice(-7)}`)

  // Pozitif kontrol: aynı turda silinmeyen talebin iletisi gelir (kuyruk işledi).
  await expect
    .poll(() => iletiSayisiAsync(page.request, kontrol.eposta), {
      timeout: 30_000,
      intervals: [1_000],
    })
    .toBe(1)
  // Kuyruğa bir tur daha süre tanınır; silinen talebin adresine ileti yok.
  await page.waitForTimeout(6_000)
  expect(await iletiSayisiAsync(page.request, silinen.eposta)).toBe(0)
})

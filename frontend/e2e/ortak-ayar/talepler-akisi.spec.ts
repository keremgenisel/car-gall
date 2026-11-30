import {
  expect,
  test,
  type APIRequestContext,
  type Browser,
  type Page,
  type TestInfo,
} from '@playwright/test'
import { MAILPIT, benzersizAdres, iletiGovdesi, teyitYolu } from '../bulten'
import { YONETICI_PAROLA } from '../global-setup'
import { yoneticiOlarakGirAsync } from '../giris'
import { pngUret } from '../gorsel'
import { kanit } from '../kanit'

/**
 * `0032` — talebin uçtan uca akışı ve Pano'nun bülten sayıları, GERÇEK yığında: araç açılır ve yayınlanır,
 * ziyaretçi talep bırakır (`POST /api/leads`, D21), Yönetici, danışman ve editör paneli açar; ileti Mailpit'e
 * doğru alıcıyla ulaşır (AC-113, AC-114).
 *
 * <p><b>Neden `ortak-ayar` projesinde</b> (AP-08): ölçüler GLOBAL sayılara bakar. Bunlar talep listesinin ilk
 * satırı ve bültenin etkin ve bekleyen sayılarıdır. Öbür projeler paralel koşarken (`bulten.spec` dâhil)
 * fark ölçüsü kırılırdı. Bu proje öbürlerinden SONRA ve tek işçiyle koşar.</p>
 */

const SEED = 'yonetici@cargallery.local'
const SUBE = '00000000-0000-7000-8000-00000000b001'
const MODEL = '0192c000-0000-7000-8000-00000000000a'
const ILK = 'ilk-parola-1234'
const YENI = 'talep-personel-parolasi-1'

test.describe.configure({ mode: 'serial' })

interface Talep {
  readonly id: string
  readonly ad: string
  readonly telefon: string
  readonly eposta: string
  readonly mesaj: string
  readonly model: string
}

let talep: Talep

/** Pano sayıları `intlLocale` ile biçimler (Latin rakam, TR gruplama). */
const sayi = (deger: number) => new Intl.NumberFormat('tr-TR-u-nu-latn').format(deger)

async function yayindaIlanAsync(page: Page): Promise<{ slug: string; model: string }> {
  const kilometre = 700_000 + (Date.now() % 90_000)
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
      modelYear: 2020,
      mileageKilometers: kilometre,
      priceAmount: 950000,
      priceOnRequest: false,
      vin: `TLP${kilometre}`.padEnd(17, '0'),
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
  ).json()) as { items: { slug: string; modelName: string }[] }
  return { slug: vitrin.items[0]!.slug, model: vitrin.items[0]!.modelName }
}

async function talepBirakAsync(
  api: APIRequestContext,
  slug: string,
  model: string,
): Promise<Talep> {
  const ek = `${Date.now().toString(36)}${Math.random().toString(36).slice(2, 6)}`
  const harf = ek.replace(/[0-9]/g, (r) => 'abcdefghij'[Number(r)]!)
  const telefon = `+90532${String(Date.now()).slice(-7)}`
  const veri = {
    ad: `Akış Müşterisi ${harf}`,
    telefon,
    eposta: `talep-${ek}@ornek.com`,
    mesaj: `İlk satır ${harf}\nİkinci satır`,
  }
  const yanit = await api.post('/api/leads', {
    headers: { 'Idempotency-Key': `e2e-${ek}` },
    data: {
      listingSlug: slug,
      leadType: 'test_drive',
      locale: 'tr',
      fullName: veri.ad,
      phone: veri.telefon,
      email: veri.eposta,
      message: veri.mesaj,
      consentGiven: true,
    },
  })
  expect(yanit.status(), await yanit.text()).toBe(201)
  return { id: ((await yanit.json()) as { leadId: string }).leadId, model, ...veri }
}

/** Yeni personel kökte gerçek girişle, ilk parola değişikliğinden sonra (`0031` `pano.spec` deseni). */
async function personelAsync(browser: Browser, yonetici: Page, role: string): Promise<Page> {
  const kimlik = `talep-${role}-${Date.now()}-${Math.random().toString(36).slice(2, 6)}@ornek.com`
  const eklendi = await yonetici.request.post('/api/admin/staff', {
    data: {
      displayName: 'Talep Personeli',
      loginId: kimlik,
      initialPassword: ILK,
      role,
      preferredLocale: 'tr',
      branchId: SUBE,
    },
  })
  expect(eklendi.status()).toBe(201)
  const page = await (await browser.newContext()).newPage()
  await page.goto('/admin')
  for (const parola of [ILK, YENI]) {
    await expect(page.getByTestId('login-form')).toBeVisible()
    await page.locator('#login-id').fill(kimlik)
    await page.locator('#login-password').fill(parola)
    await page.getByTestId('login-form').locator('button[type="submit"]').click()
    if (parola === ILK) {
      await expect(page.getByTestId('password-form')).toBeVisible()
      await page.locator('#password-current').fill(ILK)
      await page.locator('#password-new').fill(YENI)
      await page.getByTestId('password-form').locator('button[type="submit"]').click()
      await page.getByTestId('password-changed').getByRole('link').click()
    }
  }
  await expect(page.getByTestId('dashboard')).toBeVisible()
  return page
}

async function ozetAsync(
  api: APIRequestContext,
): Promise<{ activeCount: number; pendingCount: number }> {
  const yanit = await api.get('/api/admin/newsletter/summary')
  expect(yanit.status()).toBe(200)
  return (await yanit.json()) as { activeCount: number; pendingCount: number }
}

/** Mailpit'te adrese giden iletinin alıcı listesi (`To`). */
async function alicilarAsync(api: APIRequestContext, adres: string): Promise<string[]> {
  let kimlik: string | undefined
  await expect
    .poll(
      async () => {
        const yanit = await api.get(
          `${MAILPIT}/api/v1/search?query=${encodeURIComponent(`to:"${adres}"`)}`,
        )
        kimlik = ((await yanit.json()) as { messages: { ID: string }[] }).messages[0]?.ID
        return kimlik
      },
      { timeout: 30_000, intervals: [1_000] },
    )
    .toBeTruthy()
  const ileti = (await (await api.get(`${MAILPIT}/api/v1/message/${kimlik}`)).json()) as {
    To: { Address: string }[]
  }
  return ileti.To.map((alici) => alici.Address)
}

async function kanitYaz(page: Page, testInfo: TestInfo, hedef: string, dosya: string) {
  if (testInfo.project.name === 'ortak-ayar') {
    await kanit(page, hedef, dosya)
  }
}

test("0032/AC-85, AC-113: Yönetici araç yayınlar, ziyaretçi talep bırakır; talep listenin ilk satırında, detayda ad/telefon/e-posta/mesaj; iletiler Mailpit'e doğru alıcıyla ulaşır", async ({
  page,
}, testInfo) => {
  await yoneticiOlarakGirAsync(page, SEED, YONETICI_PAROLA)
  const { slug, model } = await yayindaIlanAsync(page)
  talep = await talepBirakAsync(page.request, slug, model)

  await page.goto('/admin/leads')
  const ilk = page.locator('.lead-list > li').first().getByRole('link')
  await expect(ilk).toHaveAttribute('href', `/admin/leads/${talep.id}`)
  await expect(ilk).toContainText(talep.ad)
  await kanitYaz(page, testInfo, '[data-testid="admin-shell"]', '0032-liste.png')

  await ilk.click()
  await expect(page.getByTestId('lead-detail')).toBeVisible()
  await expect(page.getByTestId('lead-name')).toContainText(talep.ad)
  await expect(page.getByTestId('lead-phone').locator('a')).toHaveAttribute(
    'href',
    `tel:${talep.telefon}`,
  )
  await expect(page.getByTestId('lead-email').locator('a')).toHaveAttribute(
    'href',
    `mailto:${talep.eposta}`,
  )
  await expect(page.getByTestId('lead-message')).toContainText('İkinci satır')
  await kanitYaz(page, testInfo, '[data-testid="admin-shell"]', '0032-detay.png')

  // AC-113 — ziyaretçi iletisi TAM OLARAK bırakılan adrese; şube bildirimi şubenin adresine.
  expect(await alicilarAsync(page.request, talep.eposta)).toEqual([talep.eposta])
  const sube = (await (await page.request.get(`/api/admin/branches/${SUBE}?locale=tr`)).json()) as {
    email: string | null
  }
  expect(sube.email, 'tohum şubesinin e-postası').toBeTruthy()
  const subeAlicilari = await alicilarAsync(page.request, sube.email!)
  expect(subeAlicilari).toContain(sube.email)
  expect([...subeAlicilari, talep.eposta].join(' ')).not.toContain('[gizli]')
})

test("0032/AC-86: yeni Satış Danışmanı aynı talebi listede görür; yeni İçerik Editörü /admin/leads'te admin-no-access, gezinmede Talepler yok", async ({
  page,
  browser,
}) => {
  await yoneticiOlarakGirAsync(page, SEED, YONETICI_PAROLA)

  const danisman = await personelAsync(browser, page, 'sales_advisor')
  await danisman.goto('/admin/leads')
  await expect(danisman.getByTestId(`lead-row-${talep.id}`)).toBeVisible()
  await danisman.context().close()

  const editor = await personelAsync(browser, page, 'content_editor')
  await expect(editor.getByRole('navigation').getByRole('link', { name: 'Talepler' })).toHaveCount(
    0,
  )
  await editor.goto('/admin/leads')
  await expect(editor.getByTestId('admin-no-access')).toBeVisible()
  await editor.context().close()
})

test("0032/AC-87, AC-100: Yönetici Pano'da talep kutusunu görür, satır tıklanınca detay; Pano'nun hiçbir yanıtı müşterinin ad ve iletişim bilgisini taşımaz", async ({
  page,
}, testInfo) => {
  await yoneticiOlarakGirAsync(page, SEED, YONETICI_PAROLA)
  const govdeler: string[] = []
  page.on('response', async (yanit) => {
    if (new URL(yanit.url()).pathname.startsWith('/api/')) {
      govdeler.push(await yanit.text().catch(() => ''))
    }
  })

  await page.goto('/admin')
  const satir = page.getByTestId(`dashboard-lead-${talep.id}`)
  await expect(satir).toBeVisible()
  await expect(page.getByTestId('dashboard-leads-newsletter')).toHaveAttribute(
    'data-state',
    'ready',
  )
  await kanitYaz(page, testInfo, '[data-testid="dashboard-leads"]', '0032-pano-kutusu.png')

  const butun = govdeler.join('\n')
  expect(butun.length).toBeGreaterThan(0)
  for (const isaret of [talep.ad, talep.telefon, talep.eposta, talep.mesaj.split('\n')[0]!]) {
    expect(butun, isaret).not.toContain(isaret)
  }

  await satir.click()
  await expect(page.getByTestId('lead-detail')).toBeVisible()
  await expect(page).toHaveURL(new RegExp(`/admin/leads/${talep.id}$`))
})

test('0032/AC-88, AC-114: bülten aboneliği Pano\'da "Teyit bekleyen" +1; Mailpit\'teki teyit bağlantısı açılınca "Etkin abone" +1, "Teyit bekleyen" −1; teyit iletisinin alıcısı o adres', async ({
  page,
}) => {
  await yoneticiOlarakGirAsync(page, SEED, YONETICI_PAROLA)
  const once = await ozetAsync(page.request)
  const adres = benzersizAdres()

  await page.goto('/tr/')
  const bolum = page.getByTestId('newsletter-section')
  await bolum.getByLabel('E-posta adresiniz').fill(adres)
  await bolum.getByRole('button', { name: 'Abone ol' }).click()
  await expect(page.getByTestId('newsletter-success')).toBeVisible()

  await page.goto('/admin')
  const bekleyen = page.getByTestId('dashboard-count-newsletter-pending').locator('dd')
  await expect(bekleyen).toHaveText(sayi(once.pendingCount + 1))

  // AC-114 — teyit iletisinin alıcısı tam olarak o adres.
  expect(await alicilarAsync(page.request, adres)).toEqual([adres])
  const yol = teyitYolu(await iletiGovdesi(page.request, adres))
  await page.goto(yol)
  await page.getByRole('button', { name: 'Aboneliği onayla' }).click()
  await expect(page.getByTestId('newsletter-confirmed')).toBeVisible()

  await page.goto('/admin')
  await expect(page.getByTestId('dashboard-count-newsletter-active').locator('dd')).toHaveText(
    sayi(once.activeCount + 1),
  )
  await expect(bekleyen).toHaveText(sayi(once.pendingCount))
})

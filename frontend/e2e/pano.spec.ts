import { expect, test, type Browser, type Page, type TestInfo } from '@playwright/test'
import { YONETICI_PAROLA } from './global-setup'
import { yoneticiOlarakGirAsync } from './giris'
import { kanit } from './kanit'

/**
 * `0031` — personel açılış sayfası (Pano), dönüş adresi ve oturum düştü yolu, GERÇEK yığında.
 *
 * <p>AC-66: masaüstü ve mobil projelerinde koşar. Pano alan ayarını değiştirmediği için `ortak-ayar`
 * projesine girmez. Ortak veritabanında sayılar mutlak değerle ölçülmez (AC-65).</p>
 *
 * <p>Gerçek girişler ikinci adımı olmayan rollerle (Satış Danışmanı, İçerik Editörü) yapılır; her test
 * kendi personelini açar (`e2e-ardisik-kosu-kilitler`). Yönetici paylaşılan çerezle girer.</p>
 */

const SEED_KIMLIK = 'yonetici@cargallery.local'
const SUBE = '00000000-0000-7000-8000-00000000b001'
const MODEL = '0192c000-0000-7000-8000-00000000000a'
const ILK = 'ilk-parola-1234'
const YENI = 'pano-personel-parolasi-1'
const KUTULAR = [
  'dashboard-vehicle-counts',
  'dashboard-recent-vehicles',
  'dashboard-draft-content',
] as const

/** Kanıt yalnız masaüstü projesinde yazılır; iki proje aynı dosyayı ezmesin. */
async function kanitMasaustu(page: Page, testInfo: TestInfo, hedef: string, dosya: string) {
  if (testInfo.project.name === 'masaustu') {
    await kanit(page, hedef, dosya)
  }
}

function benzersiz(testInfo: TestInfo, onek: string): string {
  return `${onek}-${testInfo.project.name}-${Date.now()}-${Math.random().toString(36).slice(2, 6)}@ornek.com`
}

/** Yönetim ucundan yeni personel açılır; oturumsuz yeni bir bağlam döner. */
async function personelAcAsync(
  browser: Browser,
  yonetici: Page,
  testInfo: TestInfo,
  role: 'sales_advisor' | 'content_editor',
  dil: 'tr' | 'ar' = 'tr',
): Promise<{ page: Page; kimlik: string }> {
  const kimlik = benzersiz(testInfo, `pano-${role}`)
  const eklendi = await yonetici.request.post('/api/admin/staff', {
    data: {
      displayName: dil === 'ar' ? 'موظف المعرض' : 'Pano Personeli',
      loginId: kimlik,
      initialPassword: ILK,
      role,
      preferredLocale: dil,
      branchId: null,
    },
  })
  expect(eklendi.status()).toBe(201)
  return { page: await (await browser.newContext()).newPage(), kimlik }
}

/** Bulunulan adreste basılan giriş formunu doldurur (giriş ekranı kurulum dilinde, Türkçe). */
async function formlaGirAsync(page: Page, kimlik: string, parola: string) {
  await expect(page.getByTestId('login-form')).toBeVisible()
  await page.locator('#login-id').fill(kimlik)
  await page.locator('#login-password').fill(parola)
  await page.getByTestId('login-form').locator('button[type="submit"]').click()
}

/** İlk parola değişikliği; "Giriş ekranına dön" bulunulan adrese gider (D5). */
async function ilkParolayiDegistirAsync(page: Page) {
  await expect(page.getByTestId('password-form')).toBeVisible()
  await page.locator('#password-current').fill(ILK)
  await page.locator('#password-new').fill(YENI)
  await page.getByTestId('password-form').locator('button[type="submit"]').click()
  await expect(page.getByTestId('password-changed')).toBeVisible()
  await page.getByTestId('password-changed').getByRole('link').click()
}

/** Yeni personel kökte gerçek girişle (ilk parola değişikliğinden sonra) Pano'ya ulaşır. */
async function kokteGirAsync(page: Page, kimlik: string) {
  await page.goto('/admin')
  await formlaGirAsync(page, kimlik, ILK)
  await ilkParolayiDegistirAsync(page)
  await expect(page).toHaveURL(/\/admin$/)
  await formlaGirAsync(page, kimlik, YENI)
  await expect(page.getByTestId('dashboard')).toBeVisible()
}

async function aracAcAsync(page: Page, testInfo: TestInfo): Promise<string> {
  const sase =
    `PANO${testInfo.project.name.slice(0, 3).toUpperCase()}${Date.now().toString(36).toUpperCase()}`
      .padEnd(17, '0')
      .slice(0, 17)
  const yanit = await page.request.post('/api/admin/vehicles', {
    data: {
      branchId: SUBE,
      vehicleModelId: MODEL,
      bodyType: 'sedan',
      fuelType: 'diesel',
      transmissionType: 'automatic',
      drivetrainType: 'front-wheel-drive',
      trimLevel: 'comfort',
      color: { tr: 'Beyaz' },
      modelYear: 2019,
      mileageKilometers: 45_000,
      priceAmount: 750_000,
      priceOnRequest: false,
      vin: sase,
    },
  })
  expect(yanit.status()).toBe(201)
  return ((await yanit.json()) as { vehicleId: string }).vehicleId
}

async function hazir(page: Page, testId: string) {
  await expect(page.getByTestId(testId)).toHaveAttribute('data-state', 'ready')
}

// ---------------------------------------------------------------- açılış

test("0031/AC-15: gerçek girişle yeni Satış Danışmanı /admin'de Pano'yu görür; araç kutuları var, içerik kutusu ve admin-no-access yok", async ({
  page,
  browser,
}, testInfo) => {
  await yoneticiOlarakGirAsync(page, SEED_KIMLIK, YONETICI_PAROLA)
  const { page: danisman, kimlik } = await personelAcAsync(browser, page, testInfo, 'sales_advisor')

  await kokteGirAsync(danisman, kimlik)
  await expect(danisman).toHaveURL(/\/admin$/)
  await hazir(danisman, 'dashboard-vehicle-counts')
  await hazir(danisman, 'dashboard-recent-vehicles')
  await expect(danisman.getByTestId('dashboard-draft-content')).toHaveCount(0)
  await expect(danisman.getByTestId('admin-no-access')).toHaveCount(0)
  await kanitMasaustu(danisman, testInfo, '[data-testid="admin-shell"]', '0031-ac15.png')
  await danisman.context().close()
})

test("0031/AC-16: gerçek girişle yeni İçerik Editörü /admin'de üç kutulu Pano'yu görür", async ({
  page,
  browser,
}, testInfo) => {
  await yoneticiOlarakGirAsync(page, SEED_KIMLIK, YONETICI_PAROLA)
  const { page: editor, kimlik } = await personelAcAsync(browser, page, testInfo, 'content_editor')

  await kokteGirAsync(editor, kimlik)
  for (const kutu of KUTULAR) {
    await hazir(editor, kutu)
  }
  await kanitMasaustu(editor, testInfo, '[data-testid="admin-shell"]', '0031-ac16.png')
  await editor.context().close()
})

// ---------------------------------------------------------------- dönüş adresi

test('0031/AC-25: oturumsuz /admin/vehicles/{id} açılır; giriş formu orada basılır, gerçek girişten sonra aynı aracın düzenleme ekranı', async ({
  page,
  browser,
}, testInfo) => {
  await yoneticiOlarakGirAsync(page, SEED_KIMLIK, YONETICI_PAROLA)
  const arac = await aracAcAsync(page, testInfo)
  const { page: danisman, kimlik } = await personelAcAsync(browser, page, testInfo, 'sales_advisor')

  // İlk parola değişikliği önce kökte biter; ölçülen giriş ikinci, oturumsuz açılıştır.
  await kokteGirAsync(danisman, kimlik)
  await danisman.context().clearCookies()

  await danisman.goto(`/admin/vehicles/${arac}`)
  await expect(danisman).toHaveURL(new RegExp(`/admin/vehicles/${arac}$`))
  await formlaGirAsync(danisman, kimlik, YENI)

  await expect(danisman.getByTestId('vehicle-edit-form')).toBeVisible()
  await expect(danisman).toHaveURL(new RegExp(`/admin/vehicles/${arac}$`))
  await danisman.context().close()
})

test('0031/AC-32, AC-33: Satış Danışmanı gerçek girişten sonra /admin/staff\'ta "erişim yok" görür; yenilenince de, giriş ekranına dönülmez', async ({
  page,
  browser,
}, testInfo) => {
  await yoneticiOlarakGirAsync(page, SEED_KIMLIK, YONETICI_PAROLA)
  const { page: danisman, kimlik } = await personelAcAsync(browser, page, testInfo, 'sales_advisor')
  await kokteGirAsync(danisman, kimlik)

  await danisman.goto('/admin/staff')
  await expect(danisman.getByTestId('admin-no-access')).toBeVisible()
  for (const yok of ['staff-table', 'add-staff-form', 'login-form']) {
    await expect(danisman.getByTestId(yok)).toHaveCount(0)
  }
  await expect(danisman.locator('[data-testid^="deactivate-"]')).toHaveCount(0)

  await danisman.reload()
  await expect(danisman.getByTestId('admin-no-access')).toBeVisible()
  await expect(danisman.getByTestId('login-form')).toHaveCount(0)
  await expect(danisman).toHaveURL(/\/admin\/staff$/)
  await danisman.context().close()
})

test('0031/AC-39: düzenleme ekranında oturum çerezi silinip kaydedilince giriş formu AYNI adreste görünür', async ({
  page,
}, testInfo) => {
  await yoneticiOlarakGirAsync(page, SEED_KIMLIK, YONETICI_PAROLA)
  const arac = await aracAcAsync(page, testInfo)
  await page.goto(`/admin/vehicles/${arac}`)
  await expect(page.getByTestId('vehicle-edit-form')).toBeVisible()

  // Yalnız BU bağlamın çerezi silinir; paylaşılan oturum dosyası ve sunucu oturumu bozulmaz.
  await page.context().clearCookies()
  await page.getByRole('button', { name: 'Değişiklikleri kaydet' }).click()

  await expect(page.getByTestId('login-form')).toBeVisible()
  await expect(page).toHaveURL(new RegExp(`/admin/vehicles/${arac}$`))
  await expect(page.getByTestId('vehicle-edit-error-banner')).toHaveCount(0)
})

// ---------------------------------------------------------------- Pano kutuları

test("0031/AC-65, AC-73 [E]: Yönetici /admin'de üç kutuyu görür; satırların href'i panel düzenleme adresi, tıklanınca vehicle-edit", async ({
  page,
}, testInfo) => {
  await yoneticiOlarakGirAsync(page, SEED_KIMLIK, YONETICI_PAROLA)
  await aracAcAsync(page, testInfo)
  await page.goto('/admin')
  for (const kutu of KUTULAR) {
    await hazir(page, kutu)
  }

  const satirlar = page.getByTestId('dashboard-recent-vehicles').locator('li a')
  const sayi = await satirlar.count()
  expect(sayi).toBeGreaterThan(0)
  expect(sayi).toBeLessThanOrEqual(5)
  for (let i = 0; i < sayi; i += 1) {
    expect(await satirlar.nth(i).getAttribute('href')).toMatch(/^\/admin\/vehicles\/[^/]+$/)
  }

  const hedef = await satirlar.first().getAttribute('href')
  await satirlar.first().click()
  await expect(page.getByTestId('vehicle-edit-form')).toBeVisible()
  await expect(page).toHaveURL(new RegExp(`${hedef}$`))
})

test('0031/AC-74: yeni araç oluşturulup arşivlenir; Pano açılınca kimliği son araçlar kutusunun hiçbir bağlantısında yok', async ({
  page,
}, testInfo) => {
  await yoneticiOlarakGirAsync(page, SEED_KIMLIK, YONETICI_PAROLA)
  const arac = await aracAcAsync(page, testInfo)
  // Arşivlemeden önce aracın listenin başında olduğu ölçülür: kutu onu gerçekten gösteriyordu.
  await page.goto('/admin')
  await hazir(page, 'dashboard-recent-vehicles')
  await expect(page.getByTestId(`dashboard-recent-${arac}`)).toBeVisible()

  expect((await page.request.post(`/api/admin/vehicles/${arac}/archive`)).status()).toBe(204)
  await page.reload()
  await hazir(page, 'dashboard-recent-vehicles')
  const hrefler = await page
    .getByTestId('dashboard-recent-vehicles')
    .locator('a')
    .evaluateAll((a) => a.map((x) => x.getAttribute('href') ?? ''))
  expect(hrefler.some((href) => href.includes(arac))).toBe(false)
})

test('0031/AC-71: özet 3 sn gecikince son araçlar ve içerik kutuları ÖNCE hazır; özet 500 dönünce de ikisi hazır', async ({
  page,
}, testInfo) => {
  await yoneticiOlarakGirAsync(page, SEED_KIMLIK, YONETICI_PAROLA)

  let ozetGeldi: number | null = null
  await page.route('**/api/admin/vehicles/summary*', async (route) => {
    await new Promise((coz) => setTimeout(coz, 3_000))
    const yanit = await route.fetch()
    ozetGeldi = Date.now()
    await route.fulfill({ response: yanit })
  })

  await page.goto('/admin')
  await hazir(page, 'dashboard-recent-vehicles')
  await hazir(page, 'dashboard-draft-content')
  const oburleriHazir = Date.now()
  await expect(page.getByTestId('dashboard-vehicle-counts')).toHaveAttribute(
    'data-state',
    'loading',
  )
  await kanitMasaustu(page, testInfo, '[data-testid="dashboard"]', '0031-yukleniyor.png')

  await hazir(page, 'dashboard-vehicle-counts')
  expect(ozetGeldi).not.toBeNull()
  expect(oburleriHazir).toBeLessThan(ozetGeldi!)

  await page.unroute('**/api/admin/vehicles/summary*')
  await page.route('**/api/admin/vehicles/summary*', (route) =>
    route.fulfill({ status: 500, body: '' }),
  )
  await page.reload()
  await hazir(page, 'dashboard-recent-vehicles')
  await hazir(page, 'dashboard-draft-content')
  await expect(page.getByTestId('dashboard-vehicle-counts-error')).toBeVisible()
  await kanitMasaustu(page, testInfo, '[data-testid="dashboard"]', '0031-hata.png')
})

test('0031 DoD T2: boş durumlar (taklit veri) — "Henüz araç yok" ve "Taslakta bekleyen içerik yok"', async ({
  page,
}, testInfo) => {
  await yoneticiOlarakGirAsync(page, SEED_KIMLIK, YONETICI_PAROLA)
  await page.route('**/api/admin/vehicles/summary*', (route) =>
    route.fulfill({
      json: {
        totalCount: 0,
        translationIncompleteCount: 0,
        missingRequiredInfoCount: 0,
        statusCounts: { draft: 0, published: 0, reserved: 0, sold: 0 },
        archivedCount: 0,
      },
    }),
  )
  await page.route(
    (url) => url.pathname === '/api/admin/vehicles',
    (route) =>
      route.fulfill({ json: { items: [], page: 1, pageSize: 5, totalCount: 0, totalPages: 1 } }),
  )
  await page.route('**/api/admin/content/pages', (route) => route.fulfill({ json: [] }))
  await page.route('**/api/admin/content/faq', (route) => route.fulfill({ json: [] }))

  await page.goto('/admin')
  await expect(page.getByTestId('dashboard-vehicle-counts-empty')).toBeVisible()
  await expect(page.getByTestId('dashboard-recent-vehicles-empty')).toBeVisible()
  await expect(page.getByTestId('dashboard-draft-content-empty')).toBeVisible()
  await kanitMasaustu(page, testInfo, '[data-testid="dashboard"]', '0031-bos.png')
})

// ---------------------------------------------------------------- Arapça ve 320 px

const TAKLIT_OZET = {
  totalCount: 12,
  translationIncompleteCount: 1,
  missingRequiredInfoCount: 3,
  statusCounts: { draft: 2, published: 7, reserved: 1, sold: 2 },
  archivedCount: 5,
}

function taklitArac(id: string, modelName: string) {
  return {
    vehicleId: id,
    modelName,
    modelYear: 2021,
    mileageKilometers: 32_000,
    price: { onRequest: false, amount: 1_250_000, currencyCode: 'TRY', minorUnitExponent: 2 },
    listingStatus: 'published',
    vin: 'VIN',
    updatedAt: '2026-11-28T09:30:00Z',
    missingLocales: [],
    awaitingBranchAssignment: false,
    hasMissingRequiredInfo: false,
    isFeatured: false,
  }
}

async function taklitVeriAsync(page: Page) {
  await page.route('**/api/admin/vehicles/summary*', (route) =>
    route.fulfill({ json: TAKLIT_OZET }),
  )
  await page.route(
    (url) => url.pathname === '/api/admin/vehicles',
    (route) =>
      route.fulfill({
        json: {
          items: [
            taklitArac('0192c000-0000-7000-8000-0000000000a1', 'Toyota Corolla 1.6 Vision'),
            taklitArac('0192c000-0000-7000-8000-0000000000a2', 'تويوتا كامري'),
          ],
          page: 1,
          pageSize: 5,
          totalCount: 2,
          totalPages: 1,
        },
      }),
  )
  const satir = (status: string) => ({
    locale: 'tr',
    title: 't',
    body: 'b',
    slug: 's',
    question: 'q',
    answer: 'a',
    status,
  })
  await page.route('**/api/admin/content/pages', (route) =>
    route.fulfill({
      json: [
        { id: 'p1', systemKey: null, version: 1, locales: [satir('draft')], missingLocales: [] },
      ],
    }),
  )
  await page.route('**/api/admin/content/faq', (route) =>
    route.fulfill({
      json: [{ id: 'f1', version: 1, locales: [satir('published')], missingLocales: [] }],
    }),
  )
}

test("0031/AC-63: Arapça tercih eden personelin Pano'su dir=rtl; Latin rakam, Arapça etiket, ham anahtar yok (taklit veri)", async ({
  page,
  browser,
}, testInfo) => {
  await yoneticiOlarakGirAsync(page, SEED_KIMLIK, YONETICI_PAROLA)
  const { page: editor, kimlik } = await personelAcAsync(
    browser,
    page,
    testInfo,
    'content_editor',
    'ar',
  )
  await kokteGirAsync(editor, kimlik)

  await taklitVeriAsync(editor)
  await editor.reload()
  for (const kutu of KUTULAR) {
    await hazir(editor, kutu)
  }

  await expect(editor.locator('html')).toHaveAttribute('dir', 'rtl')
  await expect(editor.locator('html')).toHaveAttribute('lang', 'ar')
  await expect(editor.getByTestId('dashboard-count-published').locator('dd')).toHaveText('7')
  await expect(editor.getByTestId('dashboard-count-published').locator('dt')).toHaveText('منشورة')
  const metin = (await editor.getByTestId('dashboard').textContent()) ?? ''
  expect(metin).not.toMatch(/admin\.dashboard\.|vehicle\.status\./)
  expect(metin).not.toMatch(/[٠-٩]/)

  // D19 — etiket ile sayı aynı satırda; RTL'de sayı satır sonu (sol) tarafında.
  const dt = (await editor.getByTestId('dashboard-count-published').locator('dt').boundingBox())!
  const dd = (await editor.getByTestId('dashboard-count-published').locator('dd').boundingBox())!
  expect(Math.abs(dt.y - dd.y)).toBeLessThan(4)
  expect(dd.x).toBeLessThan(dt.x)

  await kanitMasaustu(editor, testInfo, '[data-testid="admin-shell"]', '0031-ac63-ar.png')
  await editor.context().close()
})

test('0031/AC-64: 320 px genişlikte kutular tek sütun ve yatay kaydırma yok', async ({
  page,
}, testInfo) => {
  await yoneticiOlarakGirAsync(page, SEED_KIMLIK, YONETICI_PAROLA)
  await taklitVeriAsync(page)
  await page.setViewportSize({ width: 320, height: 900 })
  await page.goto('/admin')
  for (const kutu of KUTULAR) {
    await hazir(page, kutu)
  }

  const kutular = await Promise.all(
    KUTULAR.map(async (kutu) => (await page.getByTestId(kutu).boundingBox())!),
  )
  for (const kutu of kutular) {
    expect(Math.abs(kutu.x - kutular[0]!.x)).toBeLessThan(1)
  }
  expect(kutular[1]!.y).toBeGreaterThan(kutular[0]!.y)
  expect(kutular[2]!.y).toBeGreaterThan(kutular[1]!.y)

  const { scrollWidth, clientWidth } = await page.evaluate(() => ({
    scrollWidth: document.documentElement.scrollWidth,
    clientWidth: document.documentElement.clientWidth,
  }))
  expect(scrollWidth).toBeLessThanOrEqual(clientWidth)
  await kanitMasaustu(page, testInfo, '[data-testid="admin-shell"]', '0031-ac64.png')
})

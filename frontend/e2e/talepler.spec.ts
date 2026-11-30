import { expect, test, type Page, type TestInfo } from '@playwright/test'
import { YONETICI_PAROLA } from './global-setup'
import { yoneticiOlarakGirAsync } from './giris'
import { kanit } from './kanit'

/**
 * `0032` — talep ekranlarının Arapça ve 320 px hâlleri ile görsel durumları, TAKLİT veriyle (masaüstü ve mobil).
 * Veri `page.route` ile verilir: ölçülen şey düzen ve dil, sayılar değil. Gerçek akış
 * `ortak-ayar/talepler-akisi.spec.ts`'te.
 */

const SEED = 'yonetici@cargallery.local'
const L1 = '0192c000-0000-7000-8000-00000000aa01'
const L2 = '0192c000-0000-7000-8000-00000000aa02'

const SATIRLAR = [
  {
    id: L1,
    type: 'test_drive',
    status: 'new',
    capturedAt: '2026-11-28T09:30:00Z',
    branchId: 'x',
    vehicleModelName: 'Toyota Corolla 1.6 Vision',
    fullName: 'Ayşe Yılmaz',
    isAnonymized: false,
  },
  {
    id: L2,
    type: 'call_back',
    status: 'new',
    capturedAt: '2026-11-27T14:05:00Z',
    branchId: 'x',
    vehicleModelName: 'تويوتا كامري',
    fullName: null,
    isAnonymized: true,
  },
]

function detay(anonim: boolean) {
  return {
    id: L1,
    type: 'test_drive',
    status: 'new',
    capturedAt: '2026-11-28T09:30:00Z',
    submittedLocale: 'ar',
    branchId: 'x',
    consentGiven: true,
    privacyNoticeStatus: 'published',
    contact: anonim
      ? { fullName: null, phone: null, email: null, message: null }
      : {
          fullName: 'سارة أحمد',
          phone: '+905321112233',
          email: 'sara@ornek.com',
          message: 'مرحبًا\nأرغب في تجربة السيارة يوم السبت',
        },
    isAnonymized: anonim,
    vehicle: {
      listingId: 'i1',
      vehicleId: null,
      modelName: 'Toyota Corolla 1.6 Vision',
      price: { onRequest: false, amount: 1250.5, currencyCode: 'KWD', minorUnitExponent: 3 },
    },
    // `0033` D6 — detay DTO'sunun iki yeni alanı (kurulum, AP-08).
    anonymizedAt: anonim ? '2026-11-30T10:15:00Z' : null,
    relatedLeads: anonim
      ? []
      : [
          {
            id: L2,
            type: 'call_back',
            capturedAt: '2026-11-27T14:05:00Z',
            vehicleModelName: 'تويوتا كامري',
          },
        ],
  }
}

async function taklitAsync(
  page: Page,
  secenek: { anonim?: boolean; liste?: unknown; durum?: number } = {},
) {
  await page.route(
    (url) => url.pathname === '/api/admin/leads',
    (route) =>
      secenek.durum !== undefined
        ? route.fulfill({ status: secenek.durum, body: '' })
        : route.fulfill({
            json: secenek.liste ?? {
              items: SATIRLAR,
              page: 1,
              pageSize: 25,
              totalCount: 2,
              totalPages: 1,
            },
          }),
  )
  await page.route(
    (url) => url.pathname === `/api/admin/leads/${L1}`,
    (route) => route.fulfill({ json: detay(secenek.anonim ?? false) }),
  )
  await page.route(
    (url) => url.pathname === '/api/admin/leads/recent',
    (route) =>
      route.fulfill({
        json: SATIRLAR.map(({ id, type, capturedAt, vehicleModelName }) => ({
          id,
          type,
          capturedAt,
          vehicleModelName,
        })),
      }),
  )
  await page.route(
    (url) => url.pathname === '/api/admin/newsletter/summary',
    (route) => route.fulfill({ json: { activeCount: 1234, pendingCount: 7 } }),
  )
}

/** Arapça tercihli Yönetici: kabuğun `<html lang dir>`'i sunucudan gelir; belge `ar`/`rtl`'ye çevrilir (`0030` AC-62 deseni). */
async function arapcaAsync(page: Page) {
  await page.route(
    (url) => url.pathname.startsWith('/admin'),
    async (route) => {
      const yanit = await route.fetch()
      const html = (await yanit.text()).replace(
        /<html lang="[a-z]+" dir="(ltr|rtl)"/,
        '<html lang="ar" dir="rtl"',
      )
      return route.fulfill({ response: yanit, body: html })
    },
  )
}

async function kanitMasaustu(page: Page, testInfo: TestInfo, hedef: string, dosya: string) {
  if (testInfo.project.name === 'masaustu') {
    await kanit(page, hedef, dosya)
  }
}

test('0032/AC-83: Arapça tercihli Yöneticinin liste ve detay ekranı rtl; telefon ve e-posta LTR yalıtılmış; Latin rakam; ham anahtar yok', async ({
  page,
}, testInfo) => {
  await yoneticiOlarakGirAsync(page, SEED, YONETICI_PAROLA)
  await taklitAsync(page)
  await arapcaAsync(page)

  await page.goto('/admin/leads')
  await expect(page.locator('html')).toHaveAttribute('dir', 'rtl')
  await expect(page.getByTestId(`lead-row-${L1}`)).toBeVisible()
  const liste = (await page.getByTestId('lead-list').textContent()) ?? ''
  expect(liste).not.toMatch(/[٠-٩]/)
  expect(liste).not.toMatch(/\b(leads|lead|admin)\.[a-z_.]+/)
  await kanitMasaustu(page, testInfo, '[data-testid="admin-shell"]', '0032-ac83-ar.png')

  await page.goto(`/admin/leads/${L1}`)
  await expect(page.getByTestId('lead-detail')).toBeVisible()
  for (const alan of ['lead-phone', 'lead-email']) {
    const baglanti = page.getByTestId(alan).locator('a')
    await expect(baglanti).toHaveAttribute('dir', 'ltr')
    await expect(baglanti.locator('bdi')).toHaveCount(1)
  }
  const detayMetni = (await page.getByTestId('lead-detail').textContent()) ?? ''
  expect(detayMetni).not.toMatch(/[٠-٩]/)
  expect(detayMetni).not.toMatch(/\b(leads|lead|admin)\.[a-z_.]+/)
  await kanitMasaustu(page, testInfo, '[data-testid="admin-shell"]', '0032-ac83-ar-detay.png')
})

test("0032/AC-84: 320 px genişlikte liste, detay ve Pano'da yatay kaydırma yok", async ({
  page,
}, testInfo) => {
  await yoneticiOlarakGirAsync(page, SEED, YONETICI_PAROLA)
  await taklitAsync(page)
  await page.setViewportSize({ width: 320, height: 900 })

  for (const [yol, hazir] of [
    ['/admin/leads', `lead-row-${L1}`],
    [`/admin/leads/${L1}`, 'lead-detail'],
    ['/admin', 'dashboard-leads'],
  ] as const) {
    await page.goto(yol)
    await expect(page.getByTestId(hazir)).toBeVisible()
    const { scrollWidth, clientWidth } = await page.evaluate(() => ({
      scrollWidth: document.documentElement.scrollWidth,
      clientWidth: document.documentElement.clientWidth,
    }))
    expect(scrollWidth, yol).toBeLessThanOrEqual(clientWidth)
    if (yol === '/admin/leads') {
      await kanitMasaustu(page, testInfo, '[data-testid="admin-shell"]', '0032-ac84.png')
    }
  }
})

test('0032 DoD T2: görsel durumlar — anonim detay, boş liste, liste hatası, yükleniyor', async ({
  page,
}, testInfo) => {
  await yoneticiOlarakGirAsync(page, SEED, YONETICI_PAROLA)

  await taklitAsync(page, { anonim: true })
  await page.goto(`/admin/leads/${L1}`)
  await expect(page.getByTestId('lead-anonymized')).toBeVisible()
  await kanitMasaustu(page, testInfo, '[data-testid="admin-shell"]', '0032-anonim-detay.png')
  await page.unrouteAll({ behavior: 'ignoreErrors' })

  await taklitAsync(page, {
    liste: { items: [], page: 1, pageSize: 25, totalCount: 0, totalPages: 1 },
  })
  await page.goto('/admin/leads')
  await expect(page.getByTestId('lead-list-empty')).toBeVisible()
  await kanitMasaustu(page, testInfo, '[data-testid="admin-shell"]', '0032-bos.png')
  await page.unrouteAll({ behavior: 'ignoreErrors' })

  await taklitAsync(page, { durum: 500 })
  await page.goto('/admin/leads')
  await expect(page.getByTestId('lead-list-error')).toBeVisible()
  await kanitMasaustu(page, testInfo, '[data-testid="admin-shell"]', '0032-hata.png')
  await page.unrouteAll({ behavior: 'ignoreErrors' })

  await page.route(
    (url) => url.pathname === '/api/admin/leads',
    () => new Promise(() => {}),
  )
  await page.goto('/admin/leads')
  await expect(page.getByTestId('lead-list-loading')).toBeVisible()
  await kanitMasaustu(page, testInfo, '[data-testid="admin-shell"]', '0032-yukleniyor.png')
})

test('0033/AC-48: Arapça tercihli Yönetici — onay görünümü ve düğme sırası aynalı (Vazgeç satır başında, sil satır sonunda), silme tarihi Latin rakamla', async ({
  page,
}, testInfo) => {
  await yoneticiOlarakGirAsync(page, SEED, YONETICI_PAROLA)
  await taklitAsync(page)
  await arapcaAsync(page)

  await page.goto(`/admin/leads/${L1}`)
  await expect(page.locator('html')).toHaveAttribute('dir', 'rtl')
  await page.getByTestId('lead-anonymize').click()
  const gorunum = page.getByTestId('lead-anonymize-dialog')
  await expect(gorunum).toBeVisible()
  const vazgec = await gorunum.getByTestId('lead-anonymize-cancel').boundingBox()
  const sil = await gorunum.getByTestId('lead-anonymize-confirm').boundingBox()
  // RTL'de satır başı sağdadır: DOM'da önce gelen "Vazgeç" sağda, "sil" solda.
  expect(vazgec!.x).toBeGreaterThan(sil!.x)
  expect((await gorunum.textContent()) ?? '').not.toMatch(/[٠-٩]/)
  await kanitMasaustu(page, testInfo, '[data-testid="lead-anonymize-dialog"]', '0033-ac48-ar.png')

  await page.keyboard.press('Escape')
  await page.unrouteAll({ behavior: 'ignoreErrors' })
  await taklitAsync(page, { anonim: true })
  await arapcaAsync(page)
  await page.goto(`/admin/leads/${L1}`)
  await expect(page.getByTestId('lead-anonymized-at')).toBeVisible()
  expect((await page.getByTestId('lead-anonymized-at').textContent()) ?? '').not.toMatch(/[٠-٩]/)
  await kanitMasaustu(page, testInfo, '[data-testid="admin-shell"]', '0033-ac48-ar-silinmis.png')
})

test('0033/AC-49: 320 px genişlikte onay görünümü ve ilgili talepler yatay kaydırma üretmez', async ({
  page,
}, testInfo) => {
  await yoneticiOlarakGirAsync(page, SEED, YONETICI_PAROLA)
  await taklitAsync(page)
  await page.setViewportSize({ width: 320, height: 900 })

  await page.goto(`/admin/leads/${L1}`)
  await expect(page.getByTestId('lead-related')).toBeVisible()
  await page.getByTestId('lead-anonymize').click()
  const gorunum = page.getByTestId('lead-anonymize-dialog')
  await expect(gorunum).toBeVisible()
  const olcu = await page.evaluate(() => ({
    sayfa: document.documentElement.scrollWidth - document.documentElement.clientWidth,
    gorunum: (() => {
      const d = document.querySelector('[data-testid="lead-anonymize-dialog"]')!
      return d.scrollWidth - d.clientWidth
    })(),
    sag: document.querySelector('[data-testid="lead-anonymize-dialog"]')!.getBoundingClientRect()
      .right,
  }))
  expect(olcu.sayfa).toBeLessThanOrEqual(0)
  expect(olcu.gorunum).toBeLessThanOrEqual(0)
  expect(olcu.sag).toBeLessThanOrEqual(320)
  await kanitMasaustu(page, testInfo, '[data-testid="lead-anonymize-dialog"]', '0033-ac49.png')
})

test('0033 QA 2 BULGU-3: istek sürerken Esc görünümü kapatmaz; geciken 500 görünümde hata olarak görünür, düğme yeniden çalışır', async ({
  page,
}) => {
  await yoneticiOlarakGirAsync(page, SEED, YONETICI_PAROLA)
  await taklitAsync(page)
  let silme = 0
  await page.route(
    (url) => url.pathname === `/api/admin/leads/${L1}/anonymize`,
    async (route) => {
      silme += 1
      await new Promise((coz) => setTimeout(coz, 1_500))
      await route.fulfill({ status: 500, body: '' })
    },
  )

  await page.goto(`/admin/leads/${L1}`)
  await page.getByTestId('lead-anonymize').click()
  const gorunum = page.getByTestId('lead-anonymize-dialog')
  await gorunum.getByTestId('lead-anonymize-confirm').click()
  await expect(gorunum.getByTestId('lead-anonymize-confirm')).toHaveText('Siliniyor…')
  await page.keyboard.press('Escape')
  await expect(gorunum).toBeVisible()
  await expect(gorunum.getByTestId('lead-anonymize-failed')).toBeVisible()
  // BULGU-6 — tek uyarı: görünüm açıkken hata yalnız görünümde.
  await expect(page.getByTestId('lead-anonymize-page-failed')).toHaveCount(0)
  await expect(page.locator('[role="alert"]')).toHaveCount(1)
  await expect(gorunum.getByTestId('lead-anonymize-confirm')).toBeEnabled()
  await gorunum.getByTestId('lead-anonymize-confirm').click()
  await expect.poll(() => silme).toBe(2)
})

for (const [ad, basma] of [
  ['E2', 2],
  ['E3', 3],
] as const) {
  test(`0033 QA 2 BULGU-6 (${ad}): istek sürerken ${basma} kez Esc (150 ms arayla) — Chromium görünümü cancel olmadan kapatır; geciken 500 sayfada tek uyarı olarak görünür, düğme yeniden çalışır`, async ({
    page,
  }) => {
    await yoneticiOlarakGirAsync(page, SEED, YONETICI_PAROLA)
    await taklitAsync(page)
    let silme = 0
    await page.route(
      (url) => url.pathname === `/api/admin/leads/${L1}/anonymize`,
      async (route) => {
        silme += 1
        await new Promise((coz) => setTimeout(coz, 1_500))
        await route.fulfill({ status: 500, body: '' })
      },
    )

    await page.goto(`/admin/leads/${L1}`)
    await page.getByTestId('lead-anonymize').click()
    const gorunum = page.getByTestId('lead-anonymize-dialog')
    await gorunum.getByTestId('lead-anonymize-confirm').click()
    await expect(gorunum.getByTestId('lead-anonymize-confirm')).toHaveText('Siliniyor…')
    for (let i = 0; i < basma; i += 1) {
      if (i > 0) {
        await page.waitForTimeout(150)
      }
      await page.keyboard.press('Escape')
    }

    const uyari = page.getByTestId('lead-anonymize-page-failed')
    await expect(uyari).toBeVisible()
    await expect(uyari).toHaveAttribute('role', 'alert')
    await expect(uyari).toHaveText('Silinemedi. Yeniden deneyin.')
    await expect(gorunum).toBeHidden()
    await expect(page.locator('[role="alert"]')).toHaveCount(1)
    expect(silme).toBe(1)

    await page.getByTestId('lead-anonymize').click()
    await expect(gorunum).toBeVisible()
    await expect(uyari).toHaveCount(0)
    await gorunum.getByTestId('lead-anonymize-confirm').click()
    await expect.poll(() => silme).toBe(2)
  })
}

import { expect, test, type APIRequestContext, type Page } from '@playwright/test'
import { YONETICI_PAROLA } from './global-setup'
import { yoneticiOlarakGirAsync } from './giris'
import { kanit } from './kanit'

/**
 * `0029` **D10** · **D11** — panelin yasak karakter temizliği ve okunamayan gövdenin genel satırı,
 * gerçek Host'a karşı. Şubeler global: şube testleri tek profilde sırayla. Yapıştırma
 * `keyboard.insertText` ile (tarayıcının düzenleme yolu; panodaki NUL işletim sistemine göre
 * kırpılabildiği için pano kullanılmaz).
 */
test.describe.configure({ mode: 'serial' })

const SEED_KIMLIK = 'yonetici@cargallery.local'
const API = '/api/admin/branches'
const OKUNAMADI = 'Gönderilen bilgi okunamadı. Sayfayı yenileyip yeniden deneyin.'
const acilanlar: string[] = []

function benzersiz(onek: string) {
  return `${onek}-${Date.now()}-${Math.random().toString(36).slice(2, 8)}`
}

async function subeAc(api: APIRequestContext): Promise<string> {
  const ad = benzersiz('Dogrulama')
  const yanit = await api.post(API, {
    data: {
      names: { tr: ad },
      addresses: { tr: 'Bağdat Caddesi 1' },
      phone: '+902161230000',
      timeZone: 'Europe/Istanbul',
      slug: ad.toLowerCase(),
    },
  })
  expect(yanit.status(), `POST branch → ${await yanit.text()}`).toBe(201)
  const { id } = (await yanit.json()) as { id: string }
  acilanlar.push(id)
  return id
}

async function sube(api: APIRequestContext, id: string) {
  return (await (await api.get(`${API}/${id}`)).json()) as {
    version: number
    status: string
    names: Record<string, string>
    addresses: Record<string, string>
  }
}

async function ac(page: Page, id: string) {
  await page.goto(`/admin/branches/${id}`)
  await expect(page.getByTestId('branch-edit')).toBeVisible()
  await expect(page.locator('#branch-address-tr')).not.toHaveValue('')
}

async function yapistir(page: Page, secici: string, metin: string) {
  const alan = page.locator(secici)
  await alan.focus()
  await alan.press('ControlOrMeta+a')
  await page.keyboard.insertText(metin)
}

function kaydetIstegi(page: Page, id: string) {
  return page.waitForRequest(
    (istek) => istek.method() === 'PUT' && istek.url().endsWith(`${API}/${id}`),
  )
}

test.describe('şube formu', () => {
  test.beforeEach(async ({ page }, testInfo) => {
    test.skip(testInfo.project.name !== 'masaustu', 'Şubeler global; testler tek profilde sırayla.')
    await yoneticiOlarakGirAsync(page, SEED_KIMLIK, YONETICI_PAROLA)
  })

  test.afterEach(async ({ page }, testInfo) => {
    if (testInfo.project.name !== 'masaustu') {
      return
    }
    await page.unrouteAll({ behavior: 'ignoreErrors' })
    while (acilanlar.length > 0) {
      const id = acilanlar.pop()!
      const { version, status } = await sube(page.request, id)
      if (status !== 'Closed') {
        await page.request.post(`${API}/${id}/close`, { data: { version } })
      }
    }
  })

  test('0029/AC-44: tr adrese "Bağdat\\u0000Cad.\\u000B1" yapıştırılıp kaydedilince istekteki adres "Bağdat Cad.\\n1"; kaydetme başarılı, hata yok', async ({
    page,
  }) => {
    const id = await subeAc(page.request)
    await ac(page, id)

    await yapistir(page, '#branch-address-tr', 'Bağdat\u0000Cad.\u000B1')
    const istek = kaydetIstegi(page, id)
    await page.getByTestId('branch-save').click()

    const gonderilen = (await istek).postDataJSON() as { addresses: Record<string, string> }
    expect(gonderilen.addresses.tr).toBe('Bağdat Cad.\n1')
    expect((await (await istek).response())?.status()).toBe(200)
    await expect(page.getByTestId('dealership-saved')).toBeVisible()
    await expect(page.locator('[aria-invalid="true"]')).toHaveCount(0)
    expect((await sube(page.request, id)).addresses.tr).toBe('Bağdat Cad.\n1')
    await kanit(page, page.getByTestId('branch-edit'), '0029-ac44.png')
  })

  test('0029/AC-45: tr ada "Kadıköy\\nŞubesi\\t" yapıştırılınca değer "Kadıköy Şubesi "; kaydedilen ad "Kadıköy Şubesi"', async ({
    page,
  }) => {
    const id = await subeAc(page.request)
    await ac(page, id)

    await yapistir(page, '#branch-name-tr', 'Kadıköy\nŞubesi\t')
    await expect(page.locator('#branch-name-tr')).toHaveValue('Kadıköy Şubesi ')
    await kanit(page, page.getByTestId('branch-fields'), '0029-ac45.png')

    const istek = kaydetIstegi(page, id)
    await page.getByTestId('branch-save').click()
    expect((await (await istek).response())?.status()).toBe(200)
    expect((await sube(page.request, id)).names.tr).toBe('Kadıköy Şubesi')
  })

  test('0029/AC-46 (PM kararı: GET yanıtı kirletilir): kayıtlı adresi "Moda\\u0001Cad." olan şube panelde açılır, yalnız telefon değişir; kaydetme başarılı ve sunucudan okunan adres "Moda Cad."', async ({
    page,
  }) => {
    const id = await subeAc(page.request)
    // Yalnız BU şubenin okuması; kaydetme ve geri okuma gerçek sunucuya gider.
    await page.route(
      (url) => url.pathname === `${API}/${id}`,
      async (route) => {
        if (route.request().method() !== 'GET') {
          return route.fallback()
        }
        const yanit = await route.fetch()
        const govde = (await yanit.json()) as { addresses: Record<string, string> }
        govde.addresses = { ...govde.addresses, tr: 'Moda\u0001Cad.' }
        return route.fulfill({ response: yanit, json: govde })
      },
    )
    await ac(page, id)

    await yapistir(page, '#branch-phone', '+902161239999')
    const istek = kaydetIstegi(page, id)
    await page.getByTestId('branch-save').click()

    expect((await (await istek).response())?.status()).toBe(200)
    const okunan = await sube(page.request, id)
    expect(okunan.addresses.tr).toBe('Moda Cad.')
    await expect(page.locator('#branch-address-tr')).toHaveValue('Moda Cad.')
    await kanit(page, page.getByTestId('branch-edit'), '0029-ac46.png')
  })

  test('0029/AC-43 (panel): request.invalid_body genel satırda D10 metniyle; alan işaretlenmez, form kullanılabilir', async ({
    page,
  }) => {
    const id = await subeAc(page.request)
    await page.route(
      (url) => url.pathname === `${API}/${id}`,
      (route) =>
        route.request().method() === 'PUT'
          ? route.fulfill({
              status: 422,
              contentType: 'application/problem+json',
              body: JSON.stringify({
                type: 'about:blank',
                status: 422,
                errorCode: 'request.invalid_body',
                field: 'addresses.tr',
                traceId: 'iz',
              }),
            })
          : route.fallback(),
    )
    await ac(page, id)

    await page.getByTestId('branch-save').click()

    await expect(page.getByTestId('dealership-save-failed')).toHaveText(OKUNAMADI)
    await expect(page.locator('[aria-invalid="true"]')).toHaveCount(0)
    await expect(page.getByTestId('branch-save')).toBeEnabled()
    await kanit(page, page.getByTestId('branch-edit'), '0029-ac43-a.png')
  })

  test('0029/AC-40 (e2e ikizi): sunucu address.ar = text.invalid_characters döndüğünde hata yalnız ar adresin altında, çevrilmiş metinle; odak o alanda', async ({
    page,
  }) => {
    const id = await subeAc(page.request)
    await page.route(
      (url) => url.pathname === `${API}/${id}`,
      (route) =>
        route.request().method() === 'PUT'
          ? route.fulfill({
              status: 422,
              contentType: 'application/problem+json',
              body: JSON.stringify({
                type: 'about:blank',
                status: 422,
                errorCode: 'dealership.validation_failed',
                fields: 'address.ar',
                'address.ar': 'text.invalid_characters',
                traceId: 'iz',
              }),
            })
          : route.fallback(),
    )
    await ac(page, id)

    await page.getByTestId('branch-save').click()

    await expect(page.locator('#branch-address-ar')).toHaveAttribute('aria-invalid', 'true')
    await expect(page.locator('#branch-address-tr')).not.toHaveAttribute('aria-invalid', 'true')
    await expect(page.locator('#branch-address-ar-error')).toHaveText(
      'Bu alanda görünmeyen, izin verilmeyen bir karakter var. Metni yeniden yazın.',
    )
    await expect(page.locator('#branch-address-ar')).toBeFocused()
    await kanit(
      page,
      page
        .locator('#branch-address-ar')
        .locator('xpath=ancestor::div[contains(@class,"admin-form__field")][1]'),
      '0029-ac40.png',
    )
  })
})

test('0029/AC-43 (vitrin): talep formunda request.invalid_body genel satırda D10 metniyle; ad alanı işaretlenmez', async ({
  page,
}) => {
  await page.goto('/tr/cars')
  const href = await page.getByTestId('listing-card').first().getByRole('link').getAttribute('href')
  await page.route('**/api/leads', (route) =>
    route.fulfill({
      status: 422,
      contentType: 'application/problem+json',
      body: JSON.stringify({
        type: 'about:blank',
        status: 422,
        errorCode: 'request.invalid_body',
        field: 'fullName',
        traceId: 'iz',
      }),
    }),
  )
  await page.goto(href!)
  const form = page.getByTestId('lead-form')
  await expect(form).toBeVisible()
  await form.getByLabel(/Adınız/).fill('Ayşe Yılmaz')
  await form.getByLabel(/^Telefon$/).fill('+905321112233')
  await page.getByRole('button', { name: 'Talebimi gönder' }).click()

  await expect(page.getByTestId('lead-error')).toContainText(OKUNAMADI)
  await expect(form.locator('[aria-invalid="true"]')).toHaveCount(0)
  await kanit(page, form, '0029-ac43-b.png')
})

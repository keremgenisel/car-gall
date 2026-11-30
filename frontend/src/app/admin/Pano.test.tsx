import { act, cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { LocaleProvider } from '../LocaleProvider'
import type { CurrentSession } from '../../shared/api/types'
import { canAccess } from '../../shared/lib/adminAccess'
import type { AppLocale } from '../../shared/lib/locale'
import { adminPath, parseRoute, vehicleEditPath, type AdminView } from '../../shared/lib/route'
import { DashboardPage } from '../../features/dashboard/admin/DashboardPage'
import { DASHBOARD_TILES, type DashboardTileEntry } from '../../features/dashboard/admin/registry'
import { AdminApp } from './AdminApp'

/**
 * `0031` — Pano, kutular ve "oturum düştü" yolu GERÇEK kabukta; yalnız `fetch` sahtelenir. Böylece her
 * ekranın gerçek API istemcisi koşar ve gövdesiz `401` istemcinin kendi dönüşümünden geçer
 * (`ApiError('api.unavailable', null, 401)`, AC-34).
 */

type Yanit = { readonly status: number; readonly body?: unknown } | 'asili'

type Yonlendirme = Readonly<Record<string, Yanit | (() => Yanit)>>

const KOKEN = 'http://localhost'

const OZET = {
  totalCount: 7,
  translationIncompleteCount: 1,
  missingRequiredInfoCount: 2,
  statusCounts: { draft: 1, published: 3, reserved: 1, sold: 2 },
  archivedCount: 4,
}

function arac(id: string, listingStatus = 'published', modelName = 'Corolla 1.6') {
  return {
    vehicleId: id,
    modelName,
    modelYear: 2019,
    mileageKilometers: 45_000,
    price: { onRequest: false, amount: 750_000, currencyCode: 'TRY', minorUnitExponent: 2 },
    listingStatus,
    vin: 'VIN',
    updatedAt: '2026-11-20T10:00:00Z',
    missingLocales: [],
    awaitingBranchAssignment: false,
    hasMissingRequiredInfo: false,
    isFeatured: false,
  }
}

function sayfa(items: readonly unknown[]) {
  return { items, page: 1, pageSize: 5, totalCount: items.length, totalPages: 1 }
}

function icerik(...durumlar: readonly (readonly ('draft' | 'published')[])[]) {
  return durumlar.map((satirlar, i) => ({
    id: `kayit-${i}`,
    systemKey: null,
    version: 1,
    locales: satirlar.map((status, j) => ({
      locale: ['tr', 'ar', 'en'][j],
      title: 't',
      body: 'b',
      slug: 's',
      status,
      question: 'q',
      answer: 'a',
    })),
    missingLocales: [],
  }))
}

function oturum(role: string, preferredLocale: AppLocale = 'tr'): CurrentSession {
  return {
    staffId: '0192c000-0000-7000-8000-00000000a001',
    displayName: 'Ayşe Yılmaz',
    // AC-9 — tanınmayan rol kodu da kurulabilsin.
    role: role as CurrentSession['role'],
    preferredLocale,
    mustChangePassword: false,
    twoFactorEnrolled: true,
  }
}

function varsayilan(role: string): Yonlendirme {
  return {
    '/api/admin/me': { status: 200, body: oturum(role) },
    '/api/admin/vehicles/summary': { status: 200, body: OZET },
    '/api/admin/vehicles': { status: 200, body: sayfa([arac('v1'), arac('v2', 'draft')]) },
    '/api/admin/content/pages': {
      status: 200,
      body: icerik(['draft', 'published'], ['published']),
    },
    '/api/admin/content/faq': { status: 200, body: icerik(['published']) },
    // `0032` — dördüncü kutunun iki ucu (bilerek değişen yardımcı, spec tablosu).
    '/api/admin/leads/recent': { status: 200, body: [] },
    '/api/admin/newsletter/summary': { status: 200, body: { activeCount: 0, pendingCount: 0 } },
  }
}

/** İstenen yolların kaydı (sorgu dâhil). */
let cagrilar: string[] = []

function fetchKur(yonlendirme: Yonlendirme, gerisi: Yanit = { status: 404 }) {
  cagrilar = []
  vi.stubGlobal(
    'fetch',
    vi.fn((girdi: RequestInfo | URL) => {
      const url = new URL(String(girdi), KOKEN)
      cagrilar.push(url.pathname + url.search)
      const kayit = yonlendirme[url.pathname]
      const yanit = typeof kayit === 'function' ? kayit() : (kayit ?? gerisi)
      if (yanit === 'asili') {
        return new Promise<Response>(() => {})
      }
      return Promise.resolve(
        new Response(yanit.body === undefined ? null : JSON.stringify(yanit.body), {
          status: yanit.status,
          headers: { 'Content-Type': 'application/json' },
        }),
      )
    }),
  )
}

function adres(pathname: string, search = '', hash = '') {
  const assign = vi.fn()
  vi.spyOn(window, 'location', 'get').mockReturnValue({
    pathname,
    search,
    hash,
    origin: KOKEN,
    href: `${KOKEN}${pathname}${search}${hash}`,
    assign,
  } as unknown as Location)
  return assign
}

function ekran(pathname: string, locale: AppLocale = 'tr') {
  const route = parseRoute(pathname)
  const props = route.kind === 'admin' ? route : { view: 'dashboard' as AdminView }
  render(
    <LocaleProvider locale={locale}>
      <AdminApp {...props} />
    </LocaleProvider>,
  )
}

function icerikIstegi(): boolean {
  return cagrilar.some((yol) => yol.startsWith('/api/admin/content/'))
}

const KUTULAR = [
  'dashboard-vehicle-counts',
  'dashboard-recent-vehicles',
  'dashboard-draft-content',
  // `0032` D16 — dördüncü kutu (bilerek değişen test, spec tablosu).
  'dashboard-leads',
] as const

/** `0032` — İçerik Editörünün gördüğü üç kutu (talep kutusu yok). */
const ARAC_VE_ICERIK_KUTULARI = [
  'dashboard-vehicle-counts',
  'dashboard-recent-vehicles',
  'dashboard-draft-content',
] as const

/** `0032` D16 — kendi yükleniyor/hata hâli olan parçalar: üç kutu ve talep kutusunun iki parçası. */
const PARCALAR = [
  ...ARAC_VE_ICERIK_KUTULARI,
  'dashboard-leads-recent',
  'dashboard-leads-newsletter',
] as const

afterEach(() => {
  cleanup()
  vi.unstubAllGlobals()
  vi.restoreAllMocks()
})

// ---------------------------------------------------------------- Pano ve görünürlük

describe('0031 D2/D13 — Pano ve görünürlük', () => {
  it("0031/AC-5: Yönetici gezinmesindeki Personel bağlantısının href'i /admin/staff", async () => {
    adres('/admin')
    fetchKur(varsayilan('manager'))
    ekran('/admin')
    const gezinme = await screen.findByRole('navigation')
    expect(within(gezinme).getByRole('link', { name: 'Personel' }).getAttribute('href')).toBe(
      '/admin/staff',
    )
  })

  it("0031/AC-6: Yönetici kökte dört kutulu Pano'yu görür; adres /admin kalır", async () => {
    const assign = adres('/admin')
    const replace = vi.spyOn(window.history, 'replaceState')
    fetchKur(varsayilan('manager'))
    ekran('/admin')

    expect(await screen.findByTestId('dashboard')).toBeTruthy()
    for (const kutu of KUTULAR) {
      expect(await screen.findByTestId(kutu)).toBeTruthy()
    }
    expect(assign).not.toHaveBeenCalled()
    expect(replace).not.toHaveBeenCalled()
  })

  it('0031/AC-7: Satış Danışmanı kökte iki araç kutusunu görür; içerik kutusu, içerik isteği ve admin-no-access yok', async () => {
    adres('/admin')
    fetchKur(varsayilan('sales_advisor'))
    ekran('/admin')

    expect(await screen.findByTestId('dashboard-vehicle-counts')).toBeTruthy()
    expect(await screen.findByTestId('dashboard-recent-vehicles')).toBeTruthy()
    await waitFor(() =>
      expect(screen.getByTestId('dashboard-recent-vehicles').dataset['state']).toBe('ready'),
    )
    expect(screen.queryByTestId('dashboard-draft-content')).toBeNull()
    expect(screen.queryByTestId('admin-no-access')).toBeNull()
    expect(icerikIstegi()).toBe(false)
  })

  it('0031/AC-8: İçerik Editörü kökte üç kutuyu görür', async () => {
    adres('/admin')
    fetchKur(varsayilan('content_editor'))
    ekran('/admin')
    for (const kutu of ARAC_VE_ICERIK_KUTULARI) {
      expect(await screen.findByTestId(kutu)).toBeTruthy()
    }
  })

  it("0031/AC-9: tanınmayan rol ('auditor') kökte yalnız araç kutularını görür", async () => {
    adres('/admin')
    fetchKur(varsayilan('auditor'))
    ekran('/admin')
    expect(await screen.findByTestId('dashboard-vehicle-counts')).toBeTruthy()
    expect(screen.getByTestId('dashboard-recent-vehicles')).toBeTruthy()
    expect(screen.queryByTestId('dashboard-draft-content')).toBeNull()
    expect(icerikIstegi()).toBe(false)
  })

  it("0031/AC-10: /admin/yok?x=1#y Pano'yu basar; adres replaceState ile /admin olur, pushState ve assign yok, geçmiş büyümez", async () => {
    const assign = adres('/admin/yok', '?x=1', '#y')
    const replace = vi.spyOn(window.history, 'replaceState')
    const push = vi.spyOn(window.history, 'pushState')
    const uzunluk = window.history.length
    fetchKur(varsayilan('manager'))
    ekran('/admin/yok')

    expect(await screen.findByTestId('dashboard')).toBeTruthy()
    await waitFor(() => expect(replace).toHaveBeenCalledTimes(1))
    expect(replace.mock.calls[0]?.[2]).toBe('/admin')
    expect(push).not.toHaveBeenCalled()
    expect(assign).not.toHaveBeenCalled()
    expect(window.history.length).toBe(uzunluk)
  })

  it('0031/AC-11: her rol için bir kutu yalnız, kaydındaki ekran o role açıksa görünür (kayıt defteri ve yüklem aynı kaynaktan)', async () => {
    for (const rol of ['manager', 'sales_advisor', 'content_editor', 'auditor']) {
      adres('/admin')
      fetchKur(varsayilan(rol))
      ekran('/admin')
      await screen.findByTestId('dashboard')

      for (const kayit of DASHBOARD_TILES) {
        const kutu = screen.queryByTestId(`dashboard-${kayit.key}`)
        expect(kutu !== null, `${rol} · ${kayit.key}`).toBe(canAccess(rol, kayit.view))
      }
      // Görünmeyen kutunun isteği gitmez.
      expect(icerikIstegi(), `${rol} içerik isteği`).toBe(canAccess(rol, 'content'))
      cleanup()
      vi.restoreAllMocks()
    }
  })

  it("0031/AC-12: her rolün gezinmesinde ilk bağlantı Pano (/admin); Pano'da tam bir bağlantı aria-current taşır", async () => {
    for (const rol of ['manager', 'sales_advisor', 'content_editor', 'auditor']) {
      adres('/admin')
      fetchKur(varsayilan(rol))
      ekran('/admin')
      const gezinme = await screen.findByRole('navigation')
      const baglantilar = within(gezinme).getAllByRole('link')
      expect(baglantilar[0]?.getAttribute('href'), rol).toBe('/admin')
      expect(baglantilar[0]?.textContent, rol).toBe('Pano')
      const isaretli = baglantilar.filter((a) => a.getAttribute('aria-current') === 'page')
      expect(
        isaretli.map((a) => a.textContent),
        rol,
      ).toEqual(['Pano'])
      cleanup()
      vi.restoreAllMocks()
    }
  })

  it("0031/AC-13: /admin?returnUrl=https://evil.example Pano'yu basar ve hiçbir gezinme yapmaz", async () => {
    const assign = adres('/admin', '?returnUrl=https://evil.example')
    const replace = vi.spyOn(window.history, 'replaceState')
    fetchKur(varsayilan('manager'))
    ekran('/admin')
    expect(await screen.findByTestId('dashboard')).toBeTruthy()
    await waitFor(() =>
      expect(screen.getByTestId('dashboard-vehicle-counts').dataset['state']).toBe('ready'),
    )
    expect(assign).not.toHaveBeenCalled()
    expect(replace).not.toHaveBeenCalled()
  })

  it('0031/AC-14: oturum yokken kök giriş formunu basar ve adres /admin kalır', async () => {
    const assign = adres('/admin')
    const replace = vi.spyOn(window.history, 'replaceState')
    fetchKur({ '/api/admin/me': { status: 401 } })
    ekran('/admin')
    expect(await screen.findByTestId('login-form')).toBeTruthy()
    expect(assign).not.toHaveBeenCalled()
    expect(replace).not.toHaveBeenCalled()
  })

  it('0031/D3: oturum yokken tanınmayan alt yol düzeltilmez', async () => {
    adres('/admin/yok')
    const replace = vi.spyOn(window.history, 'replaceState')
    fetchKur({ '/api/admin/me': { status: 401 } })
    ekran('/admin/yok')
    expect(await screen.findByTestId('login-form')).toBeTruthy()
    expect(replace).not.toHaveBeenCalled()
  })
})

// ---------------------------------------------------------------- oturum düştü (D8)

/** AC-34'ün tek listesi: görünüm, adres. `branch-new` ve `password` yükleme isteği yapmıyor. */
const YUKLEYEN_GORUNUMLER: readonly string[] = [
  // `0032` — iki yeni ekran (bilerek değişen test, spec tablosu).
  '/admin/leads',
  '/admin/leads/l1',
  '/admin/staff',
  '/admin/vehicles',
  '/admin/vehicle-new',
  '/admin/vehicles/v1',
  '/admin/vehicles/v1/media',
  '/admin/two-factor',
  '/admin/content',
  '/admin/content/p1',
  '/admin/content/home',
  '/admin/gallery',
  '/admin/branches',
  '/admin/branches/b1',
  '/admin/brands',
  '/admin/brands/br1',
  '/admin/field-settings',
]

function fetchDusur(role: string, yanit: Yanit) {
  fetchKur({ '/api/admin/me': { status: 200, body: oturum(role) } }, yanit)
}

describe('0031 D8 — oturum düştü', () => {
  for (const yol of YUKLEYEN_GORUNUMLER) {
    it(`0031/AC-34: ${yol} ilk yükleme gövdesiz 401 alınca bulunulan adrese tam gezinme; "getirilemedi" yok`, async () => {
      const assign = adres(yol)
      fetchDusur('manager', { status: 401 })
      ekran(yol)

      await waitFor(() => expect(assign).toHaveBeenCalledWith(yol))
      expect(document.querySelector('[role="alert"]')).toBeNull()
      expect(document.querySelector('[data-testid$="-error"]')).toBeNull()
    })
  }

  // `0032` — talep kutusu iki satırla girer: iki ucu ayrı ayrı (bilerek değişen test, spec tablosu).
  for (const [kutu, yol] of [
    ['dashboard-vehicle-counts', '/api/admin/vehicles/summary'],
    ['dashboard-recent-vehicles', '/api/admin/vehicles'],
    ['dashboard-draft-content', '/api/admin/content/faq'],
    ['dashboard-leads-recent', '/api/admin/leads/recent'],
    ['dashboard-leads-newsletter', '/api/admin/newsletter/summary'],
  ] as const) {
    it(`0031/AC-34: Pano kutusu ${kutu} gövdesiz 401 alınca kabuk bulunulan adrese gider`, async () => {
      const assign = adres('/admin')
      const yonlendirme = { ...varsayilan('manager') } as Record<string, Yanit>
      yonlendirme[yol] = { status: 401 }
      fetchKur(yonlendirme)
      ekran('/admin')

      await waitFor(() => expect(assign).toHaveBeenCalledWith('/admin'))
      expect(document.querySelector(`[data-testid="${kutu}-error"]`)).toBeNull()
    })
  }

  for (const yol of ['/admin/vehicles', '/admin/brands']) {
    it(`0031/AC-35: ${yol} 401 identity.no_session ile de aynı yolu izler`, async () => {
      const assign = adres(yol)
      fetchDusur('manager', {
        status: 401,
        body: { status: 401, errorCode: 'identity.no_session' },
      })
      ekran(yol)
      await waitFor(() => expect(assign).toHaveBeenCalledWith(yol))
    })
  }

  it('0031/AC-35: Pano kutusu 401 identity.no_session ile de aynı yolu izler', async () => {
    const assign = adres('/admin')
    fetchKur({
      ...varsayilan('manager'),
      '/api/admin/vehicles/summary': {
        status: 401,
        body: { status: 401, errorCode: 'identity.no_session' },
      },
    })
    ekran('/admin')
    await waitFor(() => expect(assign).toHaveBeenCalledWith('/admin'))
  })

  it("0031/AC-38: yüklemenin 403'ü ve 500'ü gezinme yapmaz", async () => {
    for (const status of [403, 500]) {
      const assign = adres('/admin/vehicles')
      fetchDusur('manager', { status })
      ekran('/admin/vehicles')
      expect(await screen.findByRole('alert')).toBeTruthy()
      expect(assign, String(status)).not.toHaveBeenCalled()
      cleanup()
      vi.restoreAllMocks()
    }
  })

  it('0031/AC-75: panel ekranı ve Pano kutusu 403 identity.no_session (CrossOriginGuard) alınca gezinmez; kutu gizlenir', async () => {
    const govde = { status: 403, body: { status: 403, errorCode: 'identity.no_session' } } as const

    const assign = adres('/admin/vehicles')
    fetchDusur('manager', govde)
    ekran('/admin/vehicles')
    expect(await screen.findByRole('alert')).toBeTruthy()
    expect(assign).not.toHaveBeenCalled()
    cleanup()
    vi.restoreAllMocks()

    const kokAssign = adres('/admin')
    fetchKur({ ...varsayilan('manager'), '/api/admin/vehicles/summary': govde })
    ekran('/admin')
    await waitFor(() =>
      expect(screen.getByTestId('dashboard-recent-vehicles').dataset['state']).toBe('ready'),
    )
    await waitFor(() => expect(screen.queryByTestId('dashboard-vehicle-counts')).toBeNull())
    expect(kokAssign).not.toHaveBeenCalled()
  })
})

// ---------------------------------------------------------------- kutular

async function hazir(testId: string): Promise<HTMLElement> {
  await waitFor(() => expect(screen.getByTestId(testId).dataset['state']).toBe('ready'))
  return screen.getByTestId(testId)
}

describe('0031 D16–D19 — Pano kutuları', () => {
  it('0031/AC-51: araç sayıları kutusu beş durum sayısını ve eksik bilgiyi gösterir; özet archived=false ile istenir', async () => {
    adres('/admin')
    fetchKur(varsayilan('manager'))
    ekran('/admin')
    const kutu = await hazir('dashboard-vehicle-counts')

    const satir = (id: string) => within(kutu).getByTestId(`dashboard-count-${id}`).textContent
    expect(satir('published')).toBe('Yayında3')
    expect(satir('reserved')).toBe('Rezerve1')
    expect(satir('draft')).toBe('Taslak1')
    expect(satir('sold')).toBe('Satıldı2')
    expect(satir('archived')).toBe('Arşiv4')
    expect(satir('missing')).toBe('Eksik bilgi2')
    expect(cagrilar).toContain('/api/admin/vehicles/summary?archived=false')
    expect(cagrilar.filter((yol) => yol.startsWith('/api/admin/vehicles/summary'))).toEqual([
      '/api/admin/vehicles/summary?archived=false',
    ])
  })

  it("0031/AC-52: aynı özet taklidinde Pano'nun eksik bilgi sayısı araç listesi ekranının varsayılan görünümüyle aynı", async () => {
    adres('/admin')
    fetchKur(varsayilan('manager'))
    ekran('/admin')
    const pano = within(await hazir('dashboard-vehicle-counts'))
      .getByTestId('dashboard-count-missing')
      .querySelector('dd')?.textContent
    const panoIstegi = cagrilar.find((yol) => yol.startsWith('/api/admin/vehicles/summary'))
    cleanup()
    vi.restoreAllMocks()

    adres('/admin/vehicles')
    fetchKur(varsayilan('manager'))
    ekran('/admin/vehicles')
    const liste = await screen.findByTestId('vehicle-summary-missing')
    expect(liste.textContent).toContain(String(pano))
    expect(cagrilar.find((yol) => yol.startsWith('/api/admin/vehicles/summary'))).toBe(panoIstegi)
  })

  it('0031/AC-53: son araçlar page=1, sort=last-updated, pageSize=5, archived=false; altı kayıttan beş satır; model dir=auto, yıl, durum, tarih, bağlantı', async () => {
    adres('/admin')
    const alti = ['a', 'b', 'c', 'd', 'e', 'f'].map((id) => arac(id))
    fetchKur({
      ...varsayilan('manager'),
      '/api/admin/vehicles': { status: 200, body: sayfa(alti) },
    })
    ekran('/admin')
    const kutu = await hazir('dashboard-recent-vehicles')

    const istek = cagrilar.find((yol) => yol.startsWith('/api/admin/vehicles?'))
    const sorgu = new URLSearchParams(istek?.split('?')[1])
    expect([
      sorgu.get('page'),
      sorgu.get('sort'),
      sorgu.get('pageSize'),
      sorgu.get('archived'),
    ]).toEqual(['1', 'last-updated', '5', 'false'])

    const satirlar = within(kutu).getAllByRole('listitem')
    expect(satirlar).toHaveLength(5)
    const ilk = within(satirlar[0]!).getByRole('link')
    expect(ilk.getAttribute('href')).toBe(vehicleEditPath('a'))
    expect(ilk.querySelector('[dir="auto"]')?.textContent).toBe('Corolla 1.6')
    expect(ilk.textContent).toContain('2019')
    expect(ilk.textContent).toContain('Yayında')
    expect(ilk.textContent).toMatch(/20\.11\.2026/)
  })

  it('0031/AC-54: taslak sayımı dil satırı tablosundan; kayıtlı tek dili draft sayılır, hepsi published sayılmaz, eksik dil saydırmaz; SSS aynı', async () => {
    const { countDrafts } = await import('../../features/dashboard/admin/draftCount')
    const tablo: readonly [readonly ('draft' | 'published')[], number][] = [
      [['draft'], 1],
      [['published'], 0],
      [['published', 'published', 'published'], 0],
      [['published', 'draft'], 1],
      [[], 0],
    ]
    for (const [satirlar, beklenen] of tablo) {
      expect(countDrafts(icerik(satirlar)), satirlar.join(',')).toBe(beklenen)
    }

    adres('/admin')
    fetchKur({
      ...varsayilan('manager'),
      '/api/admin/content/pages': {
        status: 200,
        body: icerik(['draft'], ['published', 'published'], ['published', 'draft']),
      },
      '/api/admin/content/faq': { status: 200, body: icerik(['draft'], ['published']) },
    })
    ekran('/admin')
    const kutu = await hazir('dashboard-draft-content')
    expect(within(kutu).getByTestId('dashboard-count-draft-pages').textContent).toBe(
      'Taslak sayfa2',
    )
    expect(within(kutu).getByTestId('dashboard-count-draft-faq').textContent).toBe('Taslak SSS1')
  })

  it('0031/AC-55: her kutu kendi yükleniyor hâlini basar; başlık ve gezinme yanıtları beklemez', async () => {
    adres('/admin')
    fetchKur({ '/api/admin/me': { status: 200, body: oturum('manager') } }, 'asili')
    ekran('/admin')
    expect(await screen.findByRole('heading', { level: 1, name: 'Pano' })).toBeTruthy()
    expect(screen.getByRole('navigation')).toBeTruthy()
    for (const kutu of PARCALAR) {
      expect(screen.getByTestId(`${kutu}-loading`)).toBeTruthy()
    }
  })

  it('0031/AC-56: bir kutu 500 alınca yalnız o kutu hata ve "Tekrar dene" gösterir; öbürleri hazır; "Tekrar dene" yalnız o isteği yineler', async () => {
    adres('/admin')
    let ozetSayaci = 0
    fetchKur({
      ...varsayilan('manager'),
      '/api/admin/vehicles/summary': () =>
        ++ozetSayaci === 1 ? { status: 500 } : { status: 200, body: OZET },
    })
    ekran('/admin')

    expect(await screen.findByTestId('dashboard-vehicle-counts-error')).toBeTruthy()
    await hazir('dashboard-recent-vehicles')
    await hazir('dashboard-draft-content')
    const once = [...cagrilar]

    fireEvent.click(
      within(screen.getByTestId('dashboard-vehicle-counts')).getByRole('button', {
        name: 'Tekrar dene',
      }),
    )
    await hazir('dashboard-vehicle-counts')
    expect(cagrilar.slice(once.length)).toEqual(['/api/admin/vehicles/summary?archived=false'])
  })

  it('0031/AC-57: bir kutu 403 alınca basılmaz; hata metni, login-form ve gezinme yok', async () => {
    const assign = adres('/admin')
    fetchKur({ ...varsayilan('manager'), '/api/admin/content/pages': { status: 403 } })
    ekran('/admin')
    await hazir('dashboard-vehicle-counts')
    await waitFor(() => expect(screen.queryByTestId('dashboard-draft-content')).toBeNull())
    expect(screen.queryByTestId('dashboard-draft-content-error')).toBeNull()
    expect(screen.queryByTestId('login-form')).toBeNull()
    expect(assign).not.toHaveBeenCalled()
  })

  it('0031/AC-58: hiç araç yokken araç sayıları "Henüz araç yok" + /admin/vehicle-new; son araçlar da "Henüz araç yok"', async () => {
    adres('/admin')
    fetchKur({
      ...varsayilan('manager'),
      '/api/admin/vehicles/summary': {
        status: 200,
        body: {
          ...OZET,
          totalCount: 0,
          missingRequiredInfoCount: 0,
          translationIncompleteCount: 0,
          statusCounts: { draft: 0, published: 0, reserved: 0, sold: 0 },
          archivedCount: 0,
        },
      },
      '/api/admin/vehicles': { status: 200, body: sayfa([]) },
    })
    ekran('/admin')
    const bos = await screen.findByTestId('dashboard-vehicle-counts-empty')
    expect(bos.textContent).toContain('Henüz araç yok')
    expect(within(bos).getByRole('link').getAttribute('href')).toBe(adminPath('vehicle-new'))
    expect((await screen.findByTestId('dashboard-recent-vehicles-empty')).textContent).toBe(
      'Henüz araç yok',
    )
  })

  it('0031/AC-59: iki taslak sayısı 0 iken "Taslakta bekleyen içerik yok"; biri sıfırdan farklıyken öbürü 0', async () => {
    adres('/admin')
    fetchKur({
      ...varsayilan('manager'),
      '/api/admin/content/pages': { status: 200, body: icerik(['published']) },
    })
    ekran('/admin')
    expect((await screen.findByTestId('dashboard-draft-content-empty')).textContent).toBe(
      'Taslakta bekleyen içerik yok',
    )
    cleanup()
    vi.restoreAllMocks()

    adres('/admin')
    fetchKur({
      ...varsayilan('manager'),
      '/api/admin/content/pages': { status: 200, body: icerik(['draft']) },
    })
    ekran('/admin')
    const kutu = await hazir('dashboard-draft-content')
    expect(within(kutu).getByTestId('dashboard-count-draft-pages').textContent).toBe(
      'Taslak sayfa1',
    )
    expect(within(kutu).getByTestId('dashboard-count-draft-faq').textContent).toBe('Taslak SSS0')
  })

  it('0031/AC-61, AC-60: kayıt defteri genişler — dördüncü test kutusu sırasıyla basılır; rolün göremediği kayıtlarla boş durum ve istek yok', async () => {
    function TestKutusu() {
      return <section data-testid="dashboard-test-kutusu" />
    }
    const dort: readonly DashboardTileEntry[] = [
      ...DASHBOARD_TILES,
      { key: 'test-kutusu', view: 'vehicles', Component: TestKutusu },
    ]
    fetchKur(varsayilan('manager'))
    render(
      <LocaleProvider locale="tr">
        <DashboardPage role="manager" tiles={dort} />
      </LocaleProvider>,
    )
    const sira = [...document.querySelectorAll('.dashboard__grid > *')].map((el) =>
      el.getAttribute('data-testid'),
    )
    expect(sira).toEqual([...KUTULAR, 'dashboard-test-kutusu'])
    cleanup()

    fetchKur(varsayilan('sales_advisor'))
    render(
      <LocaleProvider locale="tr">
        <DashboardPage
          role="sales_advisor"
          tiles={[{ key: 'yalniz-yonetici', view: 'staff', Component: TestKutusu }]}
        />
      </LocaleProvider>,
    )
    expect(screen.getByTestId('dashboard-empty')).toBeTruthy()
    await act(async () => {})
    expect(cagrilar).toEqual([])
  })

  // `0032` D22 — `0031/AC-61`'in kilidi bilerek açıldı: tam DÖRT kayıt, sırası belli (bilerek değişen test).
  it('0032/AC-73 (0031/AC-61): uygulamanın kayıt defteri tam dört kayıt; son kayıt talep ve bülten kutusu', () => {
    expect(DASHBOARD_TILES.map((kayit) => kayit.key)).toEqual([
      'vehicle-counts',
      'recent-vehicles',
      'draft-content',
      'leads',
    ])
  })

  it('0031/AC-62: kutu hatalarında durum kodu, hata kodu, traceId, uç yolu ve istisna metni görünmez', async () => {
    adres('/admin')
    const hata = {
      status: 500,
      body: {
        status: 500,
        errorCode: 'internal.exploded',
        traceId: 'trace-77',
        detail: 'NullReferenceException',
      },
    }
    fetchKur({
      ...varsayilan('manager'),
      '/api/admin/vehicles/summary': hata,
      '/api/admin/vehicles': hata,
      '/api/admin/content/pages': hata,
      '/api/admin/leads/recent': hata,
      '/api/admin/newsletter/summary': hata,
    })
    ekran('/admin')
    for (const kutu of PARCALAR) {
      expect(await screen.findByTestId(`${kutu}-error`)).toBeTruthy()
    }
    const metin = document.body.textContent ?? ''
    for (const isaret of [
      '500',
      'internal.exploded',
      'trace-77',
      '/api/admin',
      'NullReferenceException',
    ]) {
      expect(metin, isaret).not.toContain(isaret)
    }
  })

  it('0031/AC-67: kutu bağlantıları D18 hedeflerine gider; sayılar bağlantı değildir', async () => {
    adres('/admin')
    fetchKur(varsayilan('manager'))
    ekran('/admin')
    const sayilar = await hazir('dashboard-vehicle-counts')
    expect(
      within(sayilar)
        .getAllByRole('link')
        .map((a) => a.getAttribute('href')),
    ).toEqual(['/admin/vehicles'])
    expect(sayilar.querySelector('dl a')).toBeNull()

    const son = await hazir('dashboard-recent-vehicles')
    const hedefler = within(son)
      .getAllByRole('link')
      .map((a) => a.getAttribute('href'))
    expect(hedefler).toEqual([vehicleEditPath('v1'), vehicleEditPath('v2'), '/admin/vehicles'])

    const icerikKutusu = await hazir('dashboard-draft-content')
    expect(
      within(icerikKutusu)
        .getAllByRole('link')
        .map((a) => a.getAttribute('href')),
    ).toEqual(['/admin/content'])
    expect(icerikKutusu.querySelector('dl a')).toBeNull()
  })

  // `0032` — Yönetici artık altı istek atar (bilerek değişen test, spec tablosu).
  it('0031/AC-70: kutu istekleri hiç çözülmeyen sözlerle kurulunca altısı da yapılmıştır; hiçbiri öbürünü beklemez', async () => {
    adres('/admin')
    fetchKur({
      '/api/admin/me': { status: 200, body: oturum('manager') },
      '/api/admin/vehicles/summary': 'asili',
      '/api/admin/vehicles': 'asili',
      '/api/admin/content/pages': 'asili',
      '/api/admin/content/faq': 'asili',
      '/api/admin/leads/recent': 'asili',
      '/api/admin/newsletter/summary': 'asili',
    })
    ekran('/admin')
    await screen.findByTestId('dashboard')
    await waitFor(() =>
      expect(
        cagrilar
          .map((yol) => yol.split('?')[0])
          .filter((yol) => yol !== '/api/admin/me')
          .sort(),
      ).toEqual(
        [
          '/api/admin/content/faq',
          '/api/admin/content/pages',
          '/api/admin/leads/recent',
          '/api/admin/newsletter/summary',
          '/api/admin/vehicles',
          '/api/admin/vehicles/summary',
        ].sort(),
      ),
    )
  })

  it('0031/AC-73: son araçlar bağlantıları ^/admin/vehicles/[^/]+$ kalıbında; vitrin adresi ya da slug yok', async () => {
    adres('/admin')
    fetchKur(varsayilan('manager'))
    ekran('/admin')
    const son = await hazir('dashboard-recent-vehicles')
    const satirlar = within(son)
      .getAllByRole('listitem')
      .map((li) => within(li).getByRole('link').getAttribute('href') ?? '')
    expect(satirlar.length).toBeGreaterThan(0)
    for (const href of satirlar) {
      expect(href).toMatch(/^\/admin\/vehicles\/[^/]+$/)
      expect(href).not.toMatch(/\/(tr|ar|en)\/cars\//)
    }
  })

  it('0031/AC-74: taklit arşivli bir kayıt dönse bile durumu archived olan satır basılmaz; istek archived=false', async () => {
    adres('/admin')
    fetchKur({
      ...varsayilan('manager'),
      '/api/admin/vehicles': {
        status: 200,
        body: sayfa([arac('canli'), arac('arsivli', 'archived')]),
      },
    })
    ekran('/admin')
    const son = await hazir('dashboard-recent-vehicles')
    expect(within(son).queryByTestId('dashboard-recent-arsivli')).toBeNull()
    expect(within(son).getByTestId('dashboard-recent-canli')).toBeTruthy()
    expect(cagrilar.find((yol) => yol.startsWith('/api/admin/vehicles?'))).toContain(
      'archived=false',
    )
  })

  it('0031/C6, D19: Arapça Pano Latin rakam ve Arapça etiketlerle; ham anahtar yok', async () => {
    adres('/admin')
    fetchKur(varsayilan('manager'))
    ekran('/admin', 'ar')
    const kutu = await hazir('dashboard-vehicle-counts')
    expect(
      within(kutu).getByTestId('dashboard-count-published').querySelector('dd')?.textContent,
    ).toBe('3')
    expect(document.body.textContent).not.toMatch(/admin\.dashboard\.|vehicle\.status\./)
  })
})

import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { afterEach, beforeAll, describe, expect, it, vi } from 'vitest'
import { LocaleProvider } from '../LocaleProvider'
import type { CurrentSession } from '../../shared/api/types'
import type { AppLocale } from '../../shared/lib/locale'
import { parseRoute, vehicleEditPath, type AdminView } from '../../shared/lib/route'
import { DASHBOARD_TILES } from '../../features/dashboard/admin/registry'
import { AdminApp } from './AdminApp'
import { App } from '../App'

/**
 * `0032` — panelin talep ekranları ve Pano'nun talep/bülten kutusu, GERÇEK kabukta; yalnız `fetch` sahtelenir
 * (`0031` `Pano.test.tsx` deseni). Gerçek API istemcileri koşar ve sorgu dizeleri ağ katmanında ölçülür (AC-96).
 */

type Yanit = { readonly status: number; readonly body?: unknown } | 'asili'
type Yonlendirme = Readonly<Record<string, Yanit | (() => Yanit)>>

const KOKEN = 'http://localhost'
const L1 = '0192c000-0000-7000-8000-0000000000l1'
const ARAC = '0192c000-0000-7000-8000-0000000000a1'

function satir(id: string, ek: Record<string, unknown> = {}) {
  return {
    id,
    type: 'information_request',
    status: 'new',
    capturedAt: '2026-11-28T09:30:00Z',
    branchId: 'b1',
    vehicleModelName: 'Toyota Corolla 1.6',
    fullName: 'Ayşe Yılmaz',
    isAnonymized: false,
    ...ek,
  }
}

function sayfa(items: readonly unknown[], page = 1, totalPages = 1) {
  return { items, page, pageSize: 25, totalCount: items.length, totalPages }
}

function detay(ek: Record<string, unknown> = {}) {
  return {
    id: L1,
    type: 'test_drive',
    status: 'new',
    capturedAt: '2026-11-28T09:30:00Z',
    submittedLocale: 'ar',
    branchId: 'b1',
    consentGiven: true,
    privacyNoticeStatus: 'published',
    contact: {
      fullName: 'Ayşe Yılmaz',
      phone: '+905321112233',
      email: 'ayse@ornek.com',
      message: 'Merhaba\nHafta sonu arayın',
    },
    isAnonymized: false,
    vehicle: {
      listingId: 'i1',
      vehicleId: ARAC,
      modelName: 'Toyota Corolla 1.6',
      price: { onRequest: false, amount: 1250.5, currencyCode: 'KWD', minorUnitExponent: 3 },
    },
    // `0033` D6 — detay DTO'sunun iki yeni alanı (test tablosu; kurulum, AP-08).
    anonymizedAt: null,
    relatedLeads: [],
    ...ek,
  }
}

function oturum(role: string, preferredLocale: AppLocale = 'tr'): CurrentSession {
  return {
    staffId: '0192c000-0000-7000-8000-00000000a001',
    displayName: 'Ayşe Yılmaz',
    role: role as CurrentSession['role'],
    preferredLocale,
    mustChangePassword: false,
    twoFactorEnrolled: true,
  }
}

const SUBELER = [
  { branchId: 'b1', name: 'Kadıköy', status: 'active' },
  { branchId: 'b2', name: 'Eski Şube', status: 'closed' },
]

function varsayilan(role: string): Yonlendirme {
  return {
    '/api/admin/me': { status: 200, body: oturum(role) },
    '/api/admin/leads': { status: 200, body: sayfa([satir(L1)]) },
    [`/api/admin/leads/${L1}`]: { status: 200, body: detay() },
    '/api/admin/leads/recent': {
      status: 200,
      body: [
        {
          id: L1,
          type: 'call_back',
          capturedAt: '2026-11-28T09:30:00Z',
          vehicleModelName: 'Toyota Corolla 1.6',
        },
      ],
    },
    '/api/admin/newsletter/summary': { status: 200, body: { activeCount: 1234, pendingCount: 5 } },
    '/api/admin/branches': { status: 200, body: SUBELER },
    '/api/admin/vehicles/summary': 'asili',
    '/api/admin/vehicles': 'asili',
    '/api/admin/content/pages': 'asili',
    '/api/admin/content/faq': 'asili',
  }
}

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

function adres(pathname: string, search = '') {
  const assign = vi.fn()
  vi.spyOn(window, 'location', 'get').mockReturnValue({
    pathname,
    search,
    hash: '',
    origin: KOKEN,
    href: `${KOKEN}${pathname}${search}`,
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

function talepIstekleri(): string[] {
  return cagrilar.filter(
    (yol) => yol.startsWith('/api/admin/leads') || yol.startsWith('/api/admin/newsletter'),
  )
}

afterEach(() => {
  cleanup()
  vi.unstubAllGlobals()
  vi.restoreAllMocks()
})

// ---------------------------------------------------------------- rota ve gezinme (D13)

describe('0032 D13 — rota ve gezinme', () => {
  it("0032/AC-45, AC-46: parseRoute('/admin/leads') leads; '/admin/leads/l1' lead-detail ve leadId", () => {
    expect(parseRoute('/admin/leads')).toEqual({ kind: 'admin', view: 'leads' })
    expect(parseRoute('/admin/leads/l1')).toEqual({
      kind: 'admin',
      view: 'lead-detail',
      leadId: 'l1',
    })
  })

  it("0032/AC-47: /admin/leads/l1/x Pano'yu basar ve adres replaceState ile /admin olur", async () => {
    expect(parseRoute('/admin/leads/l1/x')).toEqual({ kind: 'admin', view: 'dashboard' })
    adres('/admin/leads/l1/x')
    const replace = vi.spyOn(window.history, 'replaceState')
    fetchKur(varsayilan('manager'))
    ekran('/admin/leads/l1/x')
    expect(await screen.findByTestId('dashboard')).toBeTruthy()
    await waitFor(() => expect(replace.mock.calls.map((cagri) => cagri[2])).toContain('/admin'))
  })

  it('0032/AC-46 (uygulama kabuğu): gerçek App /admin/leads/{id} adresinde detayı basar; talep kimliği kabuğa geçer', async () => {
    adres(`/admin/leads/${L1}`)
    fetchKur(varsayilan('manager'))
    render(<App locale="tr" />)
    expect(await screen.findByTestId('lead-detail')).toBeTruthy()
  })

  it('0032/AC-48: Yönetici ve Satış Danışmanında "Talepler" (/admin/leads) "Araçlar"dan hemen sonra', async () => {
    for (const rol of ['manager', 'sales_advisor']) {
      adres('/admin')
      fetchKur(varsayilan(rol))
      ekran('/admin')
      const baglantilar = within(await screen.findByRole('navigation')).getAllByRole('link')
      const adlar = baglantilar.map((a) => a.textContent)
      const sira = adlar.indexOf('Araçlar')
      expect(adlar[sira + 1], rol).toBe('Talepler')
      expect(baglantilar[sira + 1]?.getAttribute('href')).toBe('/admin/leads')
      cleanup()
      vi.restoreAllMocks()
    }
  })

  it('0032/AC-49: İçerik Editörü ve tanınmayan rolün gezinmesinde "Talepler" yok', async () => {
    for (const rol of ['content_editor', 'auditor']) {
      adres('/admin')
      fetchKur(varsayilan(rol))
      ekran('/admin')
      const adlar = within(await screen.findByRole('navigation'))
        .getAllByRole('link')
        .map((a) => a.textContent)
      expect(adlar, rol).not.toContain('Talepler')
      cleanup()
      vi.restoreAllMocks()
    }
  })

  it('0032/AC-50: İçerik Editörü /admin/leads açınca admin-no-access; /api/admin/leads isteği gitmez', async () => {
    adres('/admin/leads')
    fetchKur(varsayilan('content_editor'))
    ekran('/admin/leads')
    expect(await screen.findByTestId('admin-no-access')).toBeTruthy()
    expect(cagrilar.some((yol) => yol.startsWith('/api/admin/leads'))).toBe(false)
  })

  it('0032/AC-51: liste ve detay ekranında "Talepler" aria-current="page" taşır', async () => {
    for (const yol of ['/admin/leads', `/admin/leads/${L1}`]) {
      adres(yol)
      fetchKur(varsayilan('manager'))
      ekran(yol)
      const isaretli = within(await screen.findByRole('navigation'))
        .getAllByRole('link')
        .filter((a) => a.getAttribute('aria-current') === 'page')
      expect(
        isaretli.map((a) => a.textContent),
        yol,
      ).toEqual(['Talepler'])
      cleanup()
      vi.restoreAllMocks()
    }
  })
})

// ---------------------------------------------------------------- liste (D7, D14)

describe('0032 D7, D14 — liste ekranı', () => {
  it('0032/AC-52: yanıt gelene kadar yükleniyor göstergesi', async () => {
    adres('/admin/leads')
    fetchKur({ ...varsayilan('manager'), '/api/admin/leads': 'asili' })
    ekran('/admin/leads')
    expect(await screen.findByTestId('lead-list-loading')).toBeTruthy()
  })

  it('0032/AC-53, AC-60: satır tarih, tip, araç, şube adı, müşteri adı ve durum etiketini basar; /admin/leads/{id} bağlantısı', async () => {
    adres('/admin/leads')
    fetchKur(varsayilan('manager'))
    ekran('/admin/leads')
    const satirOgesi = await screen.findByTestId(`lead-row-${L1}`)
    await waitFor(() => expect(satirOgesi.textContent).toContain('Kadıköy'))
    for (const metin of [
      '28.11.2026',
      'Bilgi talebi',
      'Toyota Corolla 1.6',
      'Ayşe Yılmaz',
      'Yeni',
    ]) {
      expect(satirOgesi.textContent, metin).toContain(metin)
    }
    expect(satirOgesi.getAttribute('href')).toBe(`/admin/leads/${L1}`)
  })

  it('0032/AC-54: boş listede "Henüz talep yok"', async () => {
    adres('/admin/leads')
    fetchKur({ ...varsayilan('manager'), '/api/admin/leads': { status: 200, body: sayfa([]) } })
    ekran('/admin/leads')
    expect((await screen.findByTestId('lead-list-empty')).textContent).toContain('Henüz talep yok')
  })

  it('0032/AC-55: 500 → "Talepler getirilemedi" ve "Yeniden dene"; düğme isteği yineler; durum kodu, traceId, uç yolu yok', async () => {
    adres('/admin/leads')
    let kez = 0
    fetchKur({
      ...varsayilan('manager'),
      '/api/admin/leads': () =>
        ++kez === 1
          ? { status: 500, body: { status: 500, errorCode: 'internal.x', traceId: 'trace-55' } }
          : { status: 200, body: sayfa([satir(L1)]) },
    })
    ekran('/admin/leads')
    const hata = await screen.findByTestId('lead-list-error')
    expect(hata.textContent).toContain('Talepler getirilemedi')
    for (const isaret of ['500', 'trace-55', '/api/admin', 'internal.x']) {
      expect(document.body.textContent, isaret).not.toContain(isaret)
    }
    fireEvent.click(within(hata).getByRole('button', { name: 'Yeniden dene' }))
    expect(await screen.findByTestId(`lead-row-${L1}`)).toBeTruthy()
    expect(cagrilar.filter((yol) => yol === '/api/admin/leads')).toHaveLength(2)
  })

  it('0032/AC-56: anonim satırın ad hücresinde "Anonimleştirildi"', async () => {
    adres('/admin/leads')
    fetchKur({
      ...varsayilan('manager'),
      '/api/admin/leads': {
        status: 200,
        body: sayfa([satir(L1, { fullName: null, isAnonymized: true })]),
      },
    })
    ekran('/admin/leads')
    const ad = (await screen.findByTestId(`lead-row-${L1}`)).querySelector('[data-field="name"]')
    expect(ad?.textContent).toContain('Anonimleştirildi')
  })

  it('0032/AC-57: şube isteği 500 → satırlar basılır, şube hücresi "—", hata bandı yok', async () => {
    adres('/admin/leads')
    fetchKur({ ...varsayilan('manager'), '/api/admin/branches': { status: 500 } })
    ekran('/admin/leads')
    const sube = (await screen.findByTestId(`lead-row-${L1}`)).querySelector(
      '[data-field="branch"]',
    )
    await waitFor(() => expect(sube?.textContent).toContain('—'))
    expect(screen.queryByRole('alert')).toBeNull()
  })

  it('0032/AC-58: kapalı şubenin adı görünür; listede olmayan şube kimliğinde "—"', async () => {
    adres('/admin/leads')
    fetchKur({
      ...varsayilan('manager'),
      '/api/admin/leads': {
        status: 200,
        body: sayfa([satir('k1', { branchId: 'b2' }), satir('k2', { branchId: 'yok' })]),
      },
    })
    ekran('/admin/leads')
    await waitFor(() =>
      expect(
        screen.getByTestId('lead-row-k1').querySelector('[data-field="branch"]')?.textContent,
      ).toContain('Eski Şube'),
    )
    expect(
      screen.getByTestId('lead-row-k2').querySelector('[data-field="branch"]')?.textContent,
    ).toContain('—')
  })

  it('0032/AC-59, AC-96: tek sayfada sayfalama denetimi yok; 2. sayfa page=2 isteği atar ve adres replaceState ile yalnız ?page=2 taşır', async () => {
    adres('/admin/leads')
    fetchKur(varsayilan('manager'))
    ekran('/admin/leads')
    await screen.findByTestId(`lead-row-${L1}`)
    expect(screen.queryByTestId('lead-pager')).toBeNull()
    cleanup()
    vi.restoreAllMocks()

    adres('/admin/leads')
    const replace = vi.spyOn(window.history, 'replaceState')
    const push = vi.spyOn(window.history, 'pushState')
    fetchKur({
      ...varsayilan('manager'),
      '/api/admin/leads': { status: 200, body: sayfa([satir(L1)], 1, 3) },
    })
    ekran('/admin/leads')
    fireEvent.click(
      within(await screen.findByTestId('lead-pager')).getByRole('button', { name: 'Sonraki' }),
    )
    await waitFor(() => expect(cagrilar).toContain('/api/admin/leads?page=2'))
    expect(replace.mock.calls.map((cagri) => cagri[2])).toContain('/admin/leads?page=2')
    expect(push).not.toHaveBeenCalled()
    for (const yol of talepIstekleri()) {
      expect(yol, yol).toMatch(
        /^\/api\/admin\/(leads(\?page=\d+)?|leads\/[^?]+|newsletter\/summary)$/,
      )
    }
  })

  it('0032/AC-61: ilk yükleme gövdesiz 401 → bulunulan adrese tam gezinme; "getirilemedi" yok', async () => {
    const assign = adres('/admin/leads')
    fetchKur({ ...varsayilan('manager'), '/api/admin/leads': { status: 401 } })
    ekran('/admin/leads')
    await waitFor(() => expect(assign).toHaveBeenCalledWith('/admin/leads'))
    expect(screen.queryByTestId('lead-list-error')).toBeNull()
  })

  it('0032/AC-62: 403 → admin-no-access', async () => {
    adres('/admin/leads')
    fetchKur({ ...varsayilan('manager'), '/api/admin/leads': { status: 403 } })
    ekran('/admin/leads')
    expect(await screen.findByTestId('admin-no-access')).toBeTruthy()
  })
})

// ---------------------------------------------------------------- detay (D15)

async function detayAc(ek: Record<string, unknown> = {}, yanit?: Yanit) {
  adres(`/admin/leads/${L1}`)
  fetchKur({
    ...varsayilan('manager'),
    [`/api/admin/leads/${L1}`]: yanit ?? { status: 200, body: detay(ek) },
  })
  ekran(`/admin/leads/${L1}`)
}

describe('0032 D15 — detay ekranı', () => {
  it('0032/AC-63: tip ve durum etiketle, dil adıyla, izin "Var"', async () => {
    await detayAc()
    await screen.findByTestId('lead-detail')
    expect(screen.getByTestId('lead-type').textContent).toContain('Test sürüşü')
    expect(screen.getByTestId('lead-status').textContent).toContain('Yeni')
    expect(screen.getByTestId('lead-locale').textContent).toContain('Arapça')
    expect(screen.getByTestId('lead-consent').textContent).toContain('Var')
    await waitFor(() => expect(screen.getByTestId('lead-branch').textContent).toContain('Kadıköy'))
    expect(screen.getByTestId('lead-name').textContent).toContain('Ayşe Yılmaz')
  })

  it('0032/AC-63: izin yokken "Yok"', async () => {
    await detayAc({ consentGiven: false })
    expect((await screen.findByTestId('lead-consent')).textContent).toContain('Yok')
  })

  it('0032/AC-64: telefon tel:, e-posta mailto:; ikisi de dir="ltr"', async () => {
    await detayAc()
    const tel = (await screen.findByTestId('lead-phone')).querySelector('a')
    const eposta = screen.getByTestId('lead-email').querySelector('a')
    expect(tel?.getAttribute('href')).toBe('tel:+905321112233')
    expect(eposta?.getAttribute('href')).toBe('mailto:ayse@ornek.com')
    expect(tel?.getAttribute('dir')).toBe('ltr')
    expect(eposta?.getAttribute('dir')).toBe('ltr')
    expect(tel?.querySelector('bdi')).not.toBeNull()
  })

  it('0032/AC-65: çok satırlı mesaj satır sonlarıyla, dir="auto"', async () => {
    await detayAc()
    const mesaj = (await screen.findByTestId('lead-message')).querySelector('.lead-detail__message')
    expect(mesaj?.textContent).toBe('Merhaba\nHafta sonu arayın')
    expect(mesaj?.getAttribute('dir')).toBe('auto')
  })

  // `0033` test tablosu — not + silme tarihi; `anonymizedAt` `null` ise (elle boşaltılmış) tarih yok.
  it('0032/AC-66, 0033/AC-20: anonim talepte not görünür; anonymizedAt null ise tarih yok; tel: ve mailto: yok', async () => {
    await detayAc({
      isAnonymized: true,
      contact: { fullName: null, phone: null, email: null, message: null },
    })
    expect((await screen.findByTestId('lead-anonymized')).textContent).toBe(
      'Bu talebin kişisel bilgileri anonimleştirildi',
    )
    expect(screen.queryByTestId('lead-anonymized-at')).toBeNull()
    expect(document.querySelector('a[href^="tel:"]')).toBeNull()
    expect(document.querySelector('a[href^="mailto:"]')).toBeNull()
  })

  it('0033/AC-20, AC-42: silinmiş talepte not ve silme tarihi yerel biçimde ("30.11.2026 tarihinde silindi")', async () => {
    await detayAc({
      isAnonymized: true,
      anonymizedAt: '2026-11-30T10:15:00Z',
      contact: { fullName: null, phone: null, email: null, message: null },
    })
    expect((await screen.findByTestId('lead-anonymized-at')).textContent).toBe(
      '30.11.2026 tarihinde silindi',
    )
  })

  it('0032/AC-67: vehicleId varsa model adı düzenleme bağlantısı; null ise bağlantısız', async () => {
    await detayAc()
    expect((await screen.findByTestId('lead-model')).querySelector('a')?.getAttribute('href')).toBe(
      vehicleEditPath(ARAC),
    )
    cleanup()
    vi.restoreAllMocks()
    await detayAc({
      vehicle: { listingId: 'i1', vehicleId: null, modelName: 'Toyota Corolla 1.6', price: null },
    })
    const model = await screen.findByTestId('lead-model')
    expect(model.querySelector('a')).toBeNull()
    expect(model.textContent).toContain('Toyota Corolla 1.6')
  })

  it('0032/AC-68: KWD üç ondalık; onRequest "Fiyat sorunuz"; fiyatsız "—"', async () => {
    await detayAc()
    expect((await screen.findByTestId('lead-price')).querySelector('dd')?.textContent).toMatch(
      /1\.250,500/,
    )
    cleanup()
    vi.restoreAllMocks()
    await detayAc({
      vehicle: {
        listingId: 'i1',
        vehicleId: null,
        modelName: 'M',
        price: { onRequest: true, amount: null, currencyCode: null, minorUnitExponent: null },
      },
    })
    expect((await screen.findByTestId('lead-price')).querySelector('dd')?.textContent).toBe(
      'Fiyat sorunuz',
    )
    cleanup()
    vi.restoreAllMocks()
    await detayAc({ vehicle: { listingId: 'i1', vehicleId: null, modelName: 'M', price: null } })
    expect((await screen.findByTestId('lead-price')).querySelector('dd')?.textContent).toBe('—')
  })

  it('0032/AC-69: 404 → "Talep bulunamadı" ve /admin/leads bağlantısı', async () => {
    await detayAc({}, { status: 404, body: { status: 404, errorCode: 'lead.not_found' } })
    const yok = await screen.findByTestId('lead-detail-missing')
    expect(yok.textContent).toContain('Talep bulunamadı')
    expect(within(yok).getByRole('link').getAttribute('href')).toBe('/admin/leads')
  })

  it('0032/AC-70: 500 → "Talep getirilemedi" ve "Yeniden dene"; düğme isteği yineler', async () => {
    let kez = 0
    await detayAc({}, undefined)
    cleanup()
    vi.restoreAllMocks()
    adres(`/admin/leads/${L1}`)
    fetchKur({
      ...varsayilan('manager'),
      [`/api/admin/leads/${L1}`]: () =>
        ++kez === 1 ? { status: 500 } : { status: 200, body: detay() },
    })
    ekran(`/admin/leads/${L1}`)
    const hata = await screen.findByTestId('lead-detail-error')
    expect(hata.textContent).toContain('Talep getirilemedi')
    fireEvent.click(within(hata).getByRole('button', { name: 'Yeniden dene' }))
    expect(await screen.findByTestId('lead-detail')).toBeTruthy()
    expect(cagrilar.filter((yol) => yol === `/api/admin/leads/${L1}`)).toHaveLength(2)
  })

  it('0032/AC-71: aydınlatma metni üç kodun her biri için kendi etiketi', async () => {
    const etiketler: Record<string, string> = {
      published: 'Kaydedildi',
      not_published: 'O dilde yayında değildi',
      not_recorded: 'Kayıt tutulmuyordu',
    }
    for (const [kod, etiket] of Object.entries(etiketler)) {
      await detayAc({ privacyNoticeStatus: kod })
      expect(
        (await screen.findByTestId('lead-privacy')).querySelector('dd')?.textContent,
        kod,
      ).toBe(etiket)
      cleanup()
      vi.restoreAllMocks()
    }
  })
})

// ---------------------------------------------------------------- Pano kutusu (D16)

async function hazir(testId: string) {
  await waitFor(() => expect(screen.getByTestId(testId).dataset['state']).toBe('ready'))
  return screen.getByTestId(testId)
}

describe('0032 D16 — Pano kutusu', () => {
  it('0032/AC-72: Yönetici ve danışman kutuyu görür; İçerik Editörü ve tanınmayan rol görmez ve talep/bülten isteği gitmez', async () => {
    for (const [rol, gorur] of [
      ['manager', true],
      ['sales_advisor', true],
      ['content_editor', false],
      ['auditor', false],
    ] as const) {
      adres('/admin')
      fetchKur(varsayilan(rol))
      ekran('/admin')
      await screen.findByTestId('dashboard')
      if (gorur) {
        expect(await screen.findByTestId('dashboard-leads'), rol).toBeTruthy()
      } else {
        await waitFor(() => expect(screen.queryByTestId('dashboard-leads'), rol).toBeNull())
        expect(talepIstekleri(), rol).toEqual([])
      }
      cleanup()
      vi.restoreAllMocks()
    }
  })

  it('0032/AC-73: uygulamanın kayıt defteri tam dört kayıt, sırası belli', () => {
    expect(DASHBOARD_TILES.map((kayit) => kayit.key)).toEqual([
      'vehicle-counts',
      'recent-vehicles',
      'draft-content',
      'leads',
    ])
    expect(DASHBOARD_TILES.at(-1)?.view).toBe('leads')
  })

  it('0032/AC-74, AC-99: kutunun iki isteği çözülmeyen sözlerle bile yapılır; sorgu dizeleri boş; Pano liste ucunu çağırmaz', async () => {
    adres('/admin')
    fetchKur({
      ...varsayilan('manager'),
      '/api/admin/leads/recent': 'asili',
      '/api/admin/newsletter/summary': 'asili',
    })
    ekran('/admin')
    await screen.findByTestId('dashboard-leads')
    await waitFor(() =>
      expect(talepIstekleri().sort()).toEqual([
        '/api/admin/leads/recent',
        '/api/admin/newsletter/summary',
      ]),
    )
    expect(
      cagrilar.some((yol) => yol === '/api/admin/leads' || yol.startsWith('/api/admin/leads?')),
    ).toBe(false)
  })

  it('0032/AC-75: son talepler en çok 5 satır; her satır ^/admin/leads/[^/]+$, tip, model ve zaman taşır; ad yok', async () => {
    adres('/admin')
    const alti = ['a', 'b', 'c', 'd', 'e', 'f'].map((id) => ({
      id,
      type: 'call_back',
      capturedAt: '2026-11-28T09:30:00Z',
      vehicleModelName: 'Toyota Corolla 1.6',
    }))
    fetchKur({ ...varsayilan('manager'), '/api/admin/leads/recent': { status: 200, body: alti } })
    ekran('/admin')
    const parca = await hazir('dashboard-leads-recent')
    const satirlar = within(parca).getAllByRole('listitem')
    expect(satirlar).toHaveLength(5)
    for (const oge of satirlar) {
      const a = within(oge).getByRole('link')
      expect(a.getAttribute('href')).toMatch(/^\/admin\/leads\/[^/]+$/)
      expect(a.textContent).toContain('Geri arama')
      expect(a.textContent).toContain('Toyota Corolla 1.6')
      expect(a.textContent).toContain('28.11.2026')
    }
    expect(parca.textContent).not.toContain('Ayşe')
  })

  it('0032/AC-76: talep yokken "Henüz talep yok"', async () => {
    adres('/admin')
    fetchKur({ ...varsayilan('manager'), '/api/admin/leads/recent': { status: 200, body: [] } })
    ekran('/admin')
    expect((await screen.findByTestId('dashboard-leads-recent-empty')).textContent).toBe(
      'Henüz talep yok',
    )
  })

  it('0032/AC-77: bülten parçası iki sayıyı etiketiyle basar; Arapçada Latin rakam', async () => {
    adres('/admin')
    fetchKur(varsayilan('manager'))
    ekran('/admin', 'ar')
    const parca = await hazir('dashboard-leads-newsletter')
    expect(
      within(parca).getByTestId('dashboard-count-newsletter-active').querySelector('dd')
        ?.textContent,
    ).toBe('1,234')
    expect(
      within(parca).getByTestId('dashboard-count-newsletter-pending').querySelector('dd')
        ?.textContent,
    ).toBe('5')
    expect(parca.textContent).not.toMatch(/[٠-٩]/)
    expect(parca.textContent).not.toMatch(/admin\.dashboard\./)
  })

  it('0032/AC-78: bülten 500 → yalnız bülten parçası "Yeniden dene"; son talepler hazır; düğme yalnız bülten isteğini yineler', async () => {
    adres('/admin')
    let kez = 0
    fetchKur({
      ...varsayilan('manager'),
      '/api/admin/newsletter/summary': () =>
        ++kez === 1 ? { status: 500 } : { status: 200, body: { activeCount: 1, pendingCount: 0 } },
    })
    ekran('/admin')
    const hata = await screen.findByTestId('dashboard-leads-newsletter-error')
    await hazir('dashboard-leads-recent')
    const once = [...cagrilar]
    fireEvent.click(within(hata).getByRole('button', { name: 'Yeniden dene' }))
    await hazir('dashboard-leads-newsletter')
    expect(cagrilar.slice(once.length)).toEqual(['/api/admin/newsletter/summary'])
  })

  it('0032/AC-79: talep ucu 500 → yalnız son talepler parçası hata; bülten hazır', async () => {
    adres('/admin')
    fetchKur({ ...varsayilan('manager'), '/api/admin/leads/recent': { status: 500 } })
    ekran('/admin')
    expect(await screen.findByTestId('dashboard-leads-recent-error')).toBeTruthy()
    await hazir('dashboard-leads-newsletter')
  })

  it('0032/AC-80: bir parça 403 → yalnız o gizlenir; ikisi de 403 → kutu basılmaz; -error öğesi yok', async () => {
    adres('/admin')
    fetchKur({ ...varsayilan('manager'), '/api/admin/newsletter/summary': { status: 403 } })
    ekran('/admin')
    await hazir('dashboard-leads-recent')
    await waitFor(() => expect(screen.queryByTestId('dashboard-leads-newsletter')).toBeNull())
    expect(
      document.querySelector('[data-testid^="dashboard-leads"][data-testid$="-error"]'),
    ).toBeNull()
    cleanup()
    vi.restoreAllMocks()

    adres('/admin')
    fetchKur({
      ...varsayilan('manager'),
      '/api/admin/newsletter/summary': { status: 403 },
      '/api/admin/leads/recent': { status: 403 },
    })
    ekran('/admin')
    await screen.findByTestId('dashboard')
    await waitFor(() => expect(screen.queryByTestId('dashboard-leads')).toBeNull())
  })

  it('0032/AC-81: parçalardan biri gövdesiz 401 → kabuk bulunulan adrese gider', async () => {
    for (const yol of ['/api/admin/leads/recent', '/api/admin/newsletter/summary']) {
      const assign = adres('/admin')
      fetchKur({ ...varsayilan('manager'), [yol]: { status: 401 } })
      ekran('/admin')
      await waitFor(() => expect(assign, yol).toHaveBeenCalledWith('/admin'))
      cleanup()
      vi.restoreAllMocks()
    }
  })
})

// ---------------------------------------------------------------- 0033 kişisel bilgileri silme (D13, D6)

const SIL = `/api/admin/leads/${L1}/anonymize`
const SILINMIS = {
  isAnonymized: true,
  anonymizedAt: '2026-11-30T10:15:00Z',
  contact: { fullName: null, phone: null, email: null, message: null },
}

/**
 * Silme akışı: detay önce silinmemiş döner; silme yanıtı `silme`'dir. Silme `204` dönerse sonraki detay okuması silinmiş
 * hâli döner. `me` ve detay istekleri ayrıca sayılır (`403` yolunda yeniden okuma, AC-76).
 */
function silmeKur(
  silme: Yanit,
  ek: Partial<Record<string, Yanit | (() => Yanit)>> = {},
  role = 'manager',
) {
  let silindi = false
  adres(`/admin/leads/${L1}`)
  fetchKur({
    ...varsayilan(role),
    [`/api/admin/leads/${L1}`]: () => ({ status: 200, body: detay(silindi ? SILINMIS : {}) }),
    [SIL]: () => {
      if (silme !== 'asili' && silme.status === 204) {
        silindi = true
      }
      return silme
    },
    ...(ek as Yonlendirme),
  })
  ekran(`/admin/leads/${L1}`)
}

function silmeIstekleri(): number {
  return cagrilar.filter((yol) => yol === SIL).length
}

function detayIstekleri(): number {
  return cagrilar.filter((yol) => yol === `/api/admin/leads/${L1}`).length
}

async function gorunumuAc() {
  // Tarayıcıda tıklama düğmeye odaklanır; jsdom'da `fireEvent.click` odaklamaz. Görünüm açılırken odağın nerede
  // olduğu (dönüş hedefi) gerçek akıştaki gibi olsun.
  const dugme = await screen.findByTestId('lead-anonymize')
  dugme.focus()
  fireEvent.click(dugme)
  return screen.getByTestId('lead-anonymize-dialog')
}

describe('0033 D13 — kişisel bilgileri silme', () => {
  beforeAll(() => {
    // Tarayıcının `showModal()`'ı görünümdeki ilk odaklanabilir öğeye odaklanır; jsdom bunu taşımıyor.
    HTMLDialogElement.prototype.showModal = function showModal(this: HTMLDialogElement) {
      this.setAttribute('open', '')
      this.querySelector<HTMLElement>('button:not([disabled]), [href]')?.focus()
    }
    HTMLDialogElement.prototype.close = function close(this: HTMLDialogElement) {
      this.removeAttribute('open')
      this.dispatchEvent(new Event('close'))
    }
  })

  it('0033/AC-38: Yönetici silinmemiş talepte düğmeyi görür', async () => {
    silmeKur({ status: 204 })
    expect(await screen.findByTestId('lead-anonymize')).toBeTruthy()
  })

  it('0033/AC-38: satış danışmanı aynı talepte düğmeyi görmez', async () => {
    silmeKur({ status: 204 }, {}, 'sales_advisor')
    await screen.findByTestId('lead-detail')
    expect(screen.queryByTestId('lead-anonymize')).toBeNull()
  })

  it('0033/AC-38: silinmiş talepte Yönetici de düğmeyi görmez', async () => {
    await detayAc(SILINMIS)
    await screen.findByTestId('lead-anonymized')
    expect(screen.queryByTestId('lead-anonymize')).toBeNull()
  })

  it('0033/AC-39: onay görünümü başlık, silinecekler, kalacaklar ve geri alınamaz metnini, talebin tarihini ve araç adını basar; ziyaretçinin adı yok; ilk odak "Vazgeç"', async () => {
    silmeKur({ status: 204 })
    const gorunum = await gorunumuAc()
    const metin = gorunum.textContent ?? ''
    expect(metin).toContain('Kişisel bilgiler silinsin mi?')
    expect(metin).toContain('Silinecekler: ad, telefon, e-posta ve mesaj.')
    expect(metin).toContain('Kalacaklar: araç, şube ve tarih.')
    expect(metin).toContain('Bu işlem geri alınamaz.')
    expect(metin).toContain('Toyota Corolla 1.6')
    expect(metin).toMatch(/28\.11\.2026/)
    expect(metin).not.toContain('Ayşe Yılmaz')
    expect(document.activeElement).toBe(within(gorunum).getByTestId('lead-anonymize-cancel'))
  })

  it('0033/AC-40: "Vazgeç" ve tarayıcının kapatması (Esc) görünümü kapatır, istek gitmez, odak düğmeye döner', async () => {
    silmeKur({ status: 204 })
    let gorunum = await gorunumuAc()
    const dugme = screen.getByTestId('lead-anonymize')
    fireEvent.click(within(gorunum).getByTestId('lead-anonymize-cancel'))
    await waitFor(() => expect(gorunum.hasAttribute('open')).toBe(false))
    expect(document.activeElement).toBe(dugme)

    gorunum = await gorunumuAc()
    ;(gorunum as HTMLDialogElement).close()
    await waitFor(() => expect(within(gorunum).queryByTestId('lead-anonymize-cancel')).toBeNull())
    expect(document.activeElement).toBe(dugme)
    expect(silmeIstekleri()).toBe(0)
  })

  it('0033/AC-41: onayda tek istek gider (çift tıklama dâhil); gönderim sırasında iki düğme pasif ve "Siliniyor…"', async () => {
    silmeKur('asili')
    const gorunum = await gorunumuAc()
    const onay = within(gorunum).getByTestId('lead-anonymize-confirm')
    fireEvent.click(onay)
    fireEvent.click(onay)
    await waitFor(() => expect(onay.textContent).toBe('Siliniyor…'))
    expect(onay.hasAttribute('disabled')).toBe(true)
    expect(within(gorunum).getByTestId('lead-anonymize-cancel').hasAttribute('disabled')).toBe(true)
    expect(silmeIstekleri()).toBe(1)
  })

  it('0033/AC-42 (birim): 204 → detay yeniden okunur; not ve silme tarihi var, telefon/e-posta/mesaj yok, düğme yok; odak sayfa başlığında', async () => {
    silmeKur({ status: 204 })
    const gorunum = await gorunumuAc()
    fireEvent.click(within(gorunum).getByTestId('lead-anonymize-confirm'))
    expect((await screen.findByTestId('lead-anonymized-at')).textContent).toBe(
      '30.11.2026 tarihinde silindi',
    )
    expect(screen.queryByTestId('lead-anonymize')).toBeNull()
    expect(screen.queryByTestId('lead-phone')).toBeNull()
    expect(screen.queryByTestId('lead-email')).toBeNull()
    expect(screen.queryByTestId('lead-message')).toBeNull()
    expect(detayIstekleri()).toBe(2)
    await waitFor(() => expect(document.activeElement?.tagName).toBe('H1'))
  })

  it('0033/AC-43: 409 → görünüm kapanır, detay yeniden okunur, "zaten silinmiş" notu', async () => {
    silmeKur({ status: 409, body: { errorCode: 'lead.already_anonymized' } })
    const gorunum = await gorunumuAc()
    fireEvent.click(within(gorunum).getByTestId('lead-anonymize-confirm'))
    expect((await screen.findByTestId('lead-anonymize-note-already')).textContent).toBe(
      'Bu talebin bilgileri zaten silinmiş',
    )
    expect(gorunum.hasAttribute('open')).toBe(false)
    expect(detayIstekleri()).toBe(2)
  })

  it.each([
    ['500', { status: 500 } as Yanit],
    ['ağ hatası (gövdesiz 502)', { status: 502 } as Yanit],
  ])(
    '0033/AC-44: %s → görünüm açık kalır, "Silinemedi. Yeniden deneyin.", düğmeler etkin',
    async (_ad, yanit) => {
      silmeKur(yanit)
      const gorunum = await gorunumuAc()
      fireEvent.click(within(gorunum).getByTestId('lead-anonymize-confirm'))
      expect((await within(gorunum).findByTestId('lead-anonymize-failed')).textContent).toBe(
        'Silinemedi. Yeniden deneyin.',
      )
      expect(gorunum.hasAttribute('open')).toBe(true)
      expect(within(gorunum).getByTestId('lead-anonymize-confirm').hasAttribute('disabled')).toBe(
        false,
      )
      expect(within(gorunum).getByTestId('lead-anonymize-cancel').hasAttribute('disabled')).toBe(
        false,
      )
    },
  )

  it('0033/AC-44: fetch reddi (ağ yok) → görünüm açık, "Silinemedi"', async () => {
    silmeKur({ status: 204 })
    const gorunum = await gorunumuAc()
    const asil = globalThis.fetch
    vi.stubGlobal(
      'fetch',
      vi.fn((girdi: RequestInfo | URL) =>
        String(girdi).endsWith('/anonymize')
          ? Promise.reject(new TypeError('ağ yok'))
          : asil(girdi),
      ),
    )
    fireEvent.click(within(gorunum).getByTestId('lead-anonymize-confirm'))
    expect(await within(gorunum).findByTestId('lead-anonymize-failed')).toBeTruthy()
  })

  it('0033 QA 2 BULGU-3: istek sürerken Esc görünümü kapatmaz; geciken 500 görünümde hata olarak görünür ve düğme yeniden çalışır', async () => {
    silmeKur({ status: 204 })
    const gorunum = await gorunumuAc()
    let bitir: (yanit: Response) => void = () => {}
    let silmeCagrisi = 0
    const asil = globalThis.fetch
    vi.stubGlobal(
      'fetch',
      vi.fn((girdi: RequestInfo | URL, ayar?: RequestInit) => {
        if (String(girdi).endsWith('/anonymize')) {
          silmeCagrisi += 1
          return new Promise<Response>((coz) => {
            bitir = coz
          })
        }
        return asil(girdi, ayar)
      }),
    )
    fireEvent.click(within(gorunum).getByTestId('lead-anonymize-confirm'))
    await waitFor(() =>
      expect(within(gorunum).getByTestId('lead-anonymize-confirm').textContent).toBe('Siliniyor…'),
    )

    // Tarayıcının Esc'i: önce iptal edilebilir `cancel`, engellenmezse `close`.
    const iptal = new Event('cancel', { cancelable: true })
    gorunum.dispatchEvent(iptal)
    if (!iptal.defaultPrevented) {
      ;(gorunum as HTMLDialogElement).close()
    }
    expect(iptal.defaultPrevented).toBe(true)
    expect(gorunum.hasAttribute('open')).toBe(true)

    // `0034` D6 (genişleme) — çözücü istek yapılınca atanır; önce isteğin yapıldığı beklenir.
    await waitFor(() => expect(silmeCagrisi).toBe(1))
    bitir(new Response(null, { status: 500 }))
    expect(await within(gorunum).findByTestId('lead-anonymize-failed')).toBeTruthy()
    // BULGU-6 — tek uyarı: görünüm açıkken hata yalnız görünümde, sayfada ikinci uyarı yok.
    expect(screen.queryByTestId('lead-anonymize-page-failed')).toBeNull()
    expect(document.querySelectorAll('[role="alert"]')).toHaveLength(1)
    const onay = within(gorunum).getByTestId('lead-anonymize-confirm')
    await waitFor(() => expect(onay.hasAttribute('disabled')).toBe(false))
    fireEvent.click(onay)
    await waitFor(() => expect(silmeCagrisi).toBe(2))
  })

  it('0033 QA 2 BULGU-6: istek sürerken görünüm cancel olmadan kapanırsa (Chromium ikinci Esc) geciken 500 sayfada tek uyarı olarak görünür; düğme görünümü yeniden açar, uyarı kalkar ve istek yinelenir', async () => {
    silmeKur({ status: 204 })
    let gorunum = await gorunumuAc()
    let bitir: (yanit: Response) => void = () => {}
    let silmeCagrisi = 0
    const asil = globalThis.fetch
    vi.stubGlobal(
      'fetch',
      vi.fn((girdi: RequestInfo | URL, ayar?: RequestInit) => {
        if (String(girdi).endsWith('/anonymize')) {
          silmeCagrisi += 1
          return new Promise<Response>((coz) => {
            bitir = coz
          })
        }
        return asil(girdi, ayar)
      }),
    )
    fireEvent.click(within(gorunum).getByTestId('lead-anonymize-confirm'))
    await waitFor(() =>
      expect(within(gorunum).getByTestId('lead-anonymize-confirm').textContent).toBe('Siliniyor…'),
    )

    // Chromium'un CloseWatcher korumasında ikinci Esc `cancel` üretmeden `close` eder.
    ;(gorunum as HTMLDialogElement).close()
    await waitFor(() => expect(gorunum.hasAttribute('open')).toBe(false))

    await waitFor(() => expect(silmeCagrisi).toBe(1))
    bitir(new Response(null, { status: 500 }))
    const uyari = await screen.findByTestId('lead-anonymize-page-failed')
    expect(uyari.getAttribute('role')).toBe('alert')
    expect(uyari.textContent).toBe('Silinemedi. Yeniden deneyin.')
    expect(within(gorunum).queryByTestId('lead-anonymize-failed')).toBeNull()
    expect(document.querySelectorAll('[role="alert"]')).toHaveLength(1)

    gorunum = await gorunumuAc()
    expect(screen.queryByTestId('lead-anonymize-page-failed')).toBeNull()
    fireEvent.click(within(gorunum).getByTestId('lead-anonymize-confirm'))
    await waitFor(() => expect(silmeCagrisi).toBe(2))
  })

  it('0033 QA 2 BULGU-3: istek yokken Esc görünümü kapatır ve durum eşitlenir; düğme görünümü yeniden açar', async () => {
    silmeKur({ status: 204 })
    let gorunum = await gorunumuAc()
    const iptal = new Event('cancel', { cancelable: true })
    gorunum.dispatchEvent(iptal)
    expect(iptal.defaultPrevented).toBe(false)
    ;(gorunum as HTMLDialogElement).close()
    await waitFor(() => expect(gorunum.hasAttribute('open')).toBe(false))
    gorunum = await gorunumuAc()
    expect(gorunum.hasAttribute('open')).toBe(true)
  })

  it("0033/AC-45: silme ucunun 401'i → 0032 D17 oturum düştü yolu (bulunulan adrese tam gezinme)", async () => {
    silmeKur({ status: 401, body: { errorCode: 'identity.no_session' } })
    const assign = vi.mocked(window.location.assign)
    const gorunum = await gorunumuAc()
    fireEvent.click(within(gorunum).getByTestId('lead-anonymize-confirm'))
    await waitFor(() => expect(assign).toHaveBeenCalledWith(`/admin/leads/${L1}`))
  })

  it('0033/AC-76: silme ucu 403 → görünüm kapanmaz, istek yinelenmez; detay ve me yeniden okunur; rol düşmüşse düğme kaybolur ve "yetkiniz yok"; detay 200 iken admin-no-access yok', async () => {
    let meSayisi = 0
    silmeKur(
      { status: 403 },
      {
        '/api/admin/me': () => {
          meSayisi += 1
          return { status: 200, body: oturum(meSayisi === 1 ? 'manager' : 'sales_advisor') }
        },
      },
    )
    const gorunum = await gorunumuAc()
    fireEvent.click(within(gorunum).getByTestId('lead-anonymize-confirm'))
    expect((await within(gorunum).findByTestId('lead-anonymize-forbidden')).textContent).toBe(
      'Bu işlem için yetkiniz yok',
    )
    await waitFor(() => expect(screen.queryByTestId('lead-anonymize')).toBeNull())
    expect(gorunum.hasAttribute('open')).toBe(true)
    expect(screen.getByTestId('lead-anonymize-note-forbidden')).toBeTruthy()
    expect(screen.queryByTestId('admin-no-access')).toBeNull()
    expect(silmeIstekleri()).toBe(1)
    expect(detayIstekleri()).toBe(2)
    expect(meSayisi).toBe(2)
  })

  it('0033/AC-76: silme 403 sonrası detay okuması 403 → admin-no-access', async () => {
    let detaySayisi = 0
    silmeKur(
      { status: 403 },
      {
        [`/api/admin/leads/${L1}`]: () => {
          detaySayisi += 1
          return detaySayisi === 1 ? { status: 200, body: detay() } : { status: 403 }
        },
      },
    )
    const gorunum = await gorunumuAc()
    fireEvent.click(within(gorunum).getByTestId('lead-anonymize-confirm'))
    expect(await screen.findByTestId('admin-no-access')).toBeTruthy()
  })

  it('0033/AC-77: köken reddi (403 identity.no_session) → location.assign çağrılmaz, görünüm açık, "Silinemedi. Yeniden deneyin."', async () => {
    silmeKur({ status: 403, body: { errorCode: 'identity.no_session' } })
    const assign = vi.mocked(window.location.assign)
    const gorunum = await gorunumuAc()
    fireEvent.click(within(gorunum).getByTestId('lead-anonymize-confirm'))
    expect(await within(gorunum).findByTestId('lead-anonymize-failed')).toBeTruthy()
    expect(assign).not.toHaveBeenCalled()
    expect(gorunum.hasAttribute('open')).toBe(true)
  })
})

describe('0033 D6 — aynı iletişimle bırakılmış talepler', () => {
  const L2 = '0192c000-0000-7000-8000-0000000000l2'

  it('0033/AC-46: bölüm listelenir; her satır tarih, tip, araç adı ve detay bağlantısı; satırda ad yok', async () => {
    await detayAc({
      relatedLeads: [
        {
          id: L2,
          type: 'call_back',
          capturedAt: '2026-11-20T08:00:00Z',
          vehicleModelName: 'Fiat Egea',
        },
      ],
    })
    const bolum = await screen.findByTestId('lead-related')
    expect(bolum.textContent).toContain('Aynı e-posta ya da telefonla bırakılmış diğer talepler')
    const satirBag = within(bolum).getByTestId(`lead-related-${L2}`)
    expect(satirBag.getAttribute('href')).toBe(`/admin/leads/${L2}`)
    expect(satirBag.textContent).toContain('Fiat Egea')
    expect(satirBag.textContent).toContain('Geri arama')
    expect(satirBag.textContent).toMatch(/20\.11\.2026/)
    expect(bolum.textContent).not.toContain('Ayşe Yılmaz')
  })

  it("0033/AC-46: liste boşsa bölüm DOM'da yok", async () => {
    await detayAc()
    await screen.findByTestId('lead-detail')
    expect(screen.queryByTestId('lead-related')).toBeNull()
  })
})

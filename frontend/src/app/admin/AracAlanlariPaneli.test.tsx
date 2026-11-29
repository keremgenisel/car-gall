import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { StrictMode } from 'react'
import { afterEach, beforeAll, beforeEach, describe, expect, it, vi } from 'vitest'
import { LocaleProvider } from '../LocaleProvider'
import { ApiError } from '../../shared/api/client'
import type * as CatalogAdmin from '../../shared/api/catalogAdmin'
import type { CurrentSession, FieldSettingAdmin } from '../../shared/api/types'
import type { AppLocale } from '../../shared/lib/locale'
import type { AdminView } from '../../shared/lib/route'
import { AdminApp } from './AdminApp'

/**
 * `0030` **D5**, **D11** — panelin "Araç alanları" ekranı (AC-48–AC-60). Gerçek `AdminApp` ile:
 * menü bağlantısı ve "erişim yok" ekranı rol kapısından, kartlar ekranın kendisinden.
 */
vi.mock('../../shared/api/identity', () => ({
  fetchCurrentSession: vi.fn(),
  fetchStaff: vi.fn(),
  addStaff: vi.fn(),
  logout: vi.fn(),
  fetchTwoFactorStatus: vi.fn(),
  startTwoFactorEnrollment: vi.fn(),
  confirmTwoFactorEnrollment: vi.fn(),
  disableTwoFactor: vi.fn(),
  regenerateRecoveryCodes: vi.fn(),
  resetStaffTwoFactor: vi.fn(),
}))

vi.mock('../../shared/api/catalogAdmin', async (orijinal) => ({
  ...(await orijinal<typeof CatalogAdmin>()),
  fetchFieldSettings: vi.fn(),
  saveFieldSetting: vi.fn(),
}))

const { fetchCurrentSession, fetchStaff } = await import('../../shared/api/identity')
const api = await import('../../shared/api/catalogAdmin')

beforeAll(() => {
  Object.defineProperty(window, 'location', {
    configurable: true,
    value: { ...window.location, assign: vi.fn(), pathname: '/admin' },
  })
})

function oturum(role: string, preferredLocale: AppLocale = 'tr'): CurrentSession {
  return {
    staffId: '0192c000-0000-7000-8000-00000000a001',
    displayName: 'Ayşe Yılmaz',
    role,
    preferredLocale,
    mustChangePassword: false,
    twoFactorEnrolled: true,
  } as CurrentSession
}

const TRAMER: FieldSettingAdmin = {
  fieldKey: 'damage_record_amount',
  kind: 'Amount',
  formState: 'optional',
  publicVisibility: 'hidden',
  canBePublic: false,
  vehiclesWithValue: 3,
  version: 1,
}

const HARITA: FieldSettingAdmin = {
  fieldKey: 'paint_change_map',
  kind: 'PartMap',
  formState: 'optional',
  publicVisibility: 'visible',
  canBePublic: true,
  vehiclesWithValue: 2,
  version: 1,
}

async function panel(
  view: AdminView = 'field-settings',
  role = 'manager',
  locale: AppLocale = 'tr',
) {
  vi.mocked(fetchCurrentSession).mockResolvedValue(oturum(role, locale))
  render(
    <StrictMode>
      <LocaleProvider locale={locale}>
        <AdminApp view={view} />
      </LocaleProvider>
    </StrictMode>,
  )
  await screen.findByRole('navigation')
}

const kart = async (alan: string) => screen.findByTestId(`field-setting-${alan}`)

const radyo = (kok: HTMLElement, ad: string) =>
  within(kok).getByRole<HTMLInputElement>('radio', { name: ad })

beforeEach(() => {
  vi.mocked(api.fetchFieldSettings).mockResolvedValue([TRAMER, HARITA])
  vi.mocked(fetchStaff).mockResolvedValue([])
})

afterEach(() => {
  cleanup()
  vi.clearAllMocks()
})

describe('0030/AC-48: Yönetici oturumunda menüde "Araç alanları" bağlantısı var; satış danışmanı ve içerik editöründe yok', () => {
  it('Yönetici', async () => {
    await panel('staff')
    const baglanti = within(screen.getByRole('navigation')).getByRole('link', {
      name: 'Araç alanları',
    })
    expect(baglanti.getAttribute('href')).toBe('/admin/field-settings')
  })

  for (const rol of ['sales_advisor', 'content_editor']) {
    it(rol, async () => {
      await panel('staff', rol)
      expect(
        within(screen.getByRole('navigation')).queryByRole('link', { name: 'Araç alanları' }),
      ).toBeNull()
    })
  }
})

describe('0030/AC-49: Satış danışmanı /admin/field-settings adresini doğrudan açınca admin-no-access görünür ve field-settings isteği hiç gitmez', () => {
  it('erişim yok, istek yok', async () => {
    await panel('field-settings', 'sales_advisor')
    expect(await screen.findByTestId('admin-no-access')).toBeTruthy()
    expect(api.fetchFieldSettings).not.toHaveBeenCalled()
  })
})

describe('0030/AC-50: Yükleniyor iki kart iskeleti; okuma hatasında ErrorState ve "Yeniden dene", "Yeniden dene" isteği tekrar gönderir', () => {
  it('iki iskelet', async () => {
    vi.mocked(api.fetchFieldSettings).mockReturnValue(new Promise(() => undefined))
    await panel()
    expect(await screen.findAllByTestId('field-settings-skeleton')).toHaveLength(2)
  })

  it('hata ve yeniden dene', async () => {
    vi.mocked(api.fetchFieldSettings).mockRejectedValue(new ApiError('api.unavailable', null, 500))
    await panel()
    const hata = await screen.findByTestId('field-settings-error')
    const once = vi.mocked(api.fetchFieldSettings).mock.calls.length

    vi.mocked(api.fetchFieldSettings).mockResolvedValue([TRAMER, HARITA])
    fireEvent.click(within(hata).getByRole('button', { name: 'Yeniden dene' }))

    await kart('paint_change_map')
    expect(vi.mocked(api.fetchFieldSettings).mock.calls.length).toBeGreaterThan(once)
  })
})

describe('0030/AC-51: Her kartta iki fieldset, adları legend\'dan: "Araç formunda" üç, "Vitrinde" iki radyo', () => {
  it('iki kart, iki grup', async () => {
    await panel()
    for (const alan of ['damage_record_amount', 'paint_change_map']) {
      const k = await kart(alan)
      expect(
        within(within(k).getByRole('group', { name: 'Araç formunda' })).getAllByRole('radio'),
      ).toHaveLength(3)
      expect(
        within(within(k).getByRole('group', { name: 'Vitrinde' })).getAllByRole('radio'),
      ).toHaveLength(2)
    }
  })
})

describe('0030/AC-52: canBePublic:false tramerin görünürlük radyoları devre dışı; açıklama aria-describedby ile gruba bağlı', () => {
  it('devre dışı ve bağlı açıklama', async () => {
    await panel()
    const k = await kart('damage_record_amount')
    const grup = within(k).getByRole('group', { name: 'Vitrinde' })

    expect(radyo(grup, 'Gizli').matches(':disabled')).toBe(true)
    expect(radyo(grup, 'Görünür').matches(':disabled')).toBe(true)
    const aciklama = document.getElementById(grup.getAttribute('aria-describedby') ?? '')
    expect(aciklama?.textContent).toBe('Bu bilgi vitrinde gösterilemez.')
  })
})

describe('0030/AC-53: Parça haritasında Kapalı seçilince görünürlük devre dışı ve açıklama görünür; seçili görünürlük değişmez; gövde publicVisibility:"visible"', () => {
  it('kapalı + görünür kaydedilir', async () => {
    vi.mocked(api.saveFieldSetting).mockResolvedValue({
      ...HARITA,
      formState: 'closed',
      version: 2,
    })
    await panel()
    const k = await kart('paint_change_map')

    fireEvent.click(radyo(k, 'Kapalı'))

    const grup = within(k).getByRole('group', { name: 'Vitrinde' })
    expect(radyo(grup, 'Görünür').matches(':disabled')).toBe(true)
    expect(radyo(grup, 'Görünür').checked).toBe(true)
    expect(within(k).getByTestId('field-setting-visibility-note').textContent).toBe(
      'Alan kapalıyken vitrinde görünmez.',
    )

    fireEvent.click(within(k).getByTestId('field-setting-save'))
    await waitFor(() =>
      expect(api.saveFieldSetting).toHaveBeenCalledWith(
        'paint_change_map',
        'closed',
        'visible',
        1,
        'tr',
      ),
    )
  })
})

describe('0030/AC-54: Bilgi satırı vehiclesWithValue 0, 1 ve 2 için tr/en/ar ICU çoğuluyla; Arapçada 2 çift biçim', () => {
  const beklenen: Record<AppLocale, Record<0 | 1 | 2, string>> = {
    tr: {
      0: 'Hiçbir araçta kayıtlı değer yok. Kapatmak bu değerleri silmez.',
      1: '1 araçta kayıtlı değer var. Kapatmak bu değerleri silmez.',
      2: '2 araçta kayıtlı değer var. Kapatmak bu değerleri silmez.',
    },
    en: {
      0: 'No vehicle has a saved value. Turning the field off does not delete these values.',
      1: '1 vehicle has a saved value. Turning the field off does not delete these values.',
      2: '2 vehicles have a saved value. Turning the field off does not delete these values.',
    },
    ar: {
      0: 'لا توجد قيمة مسجلة في أي مركبة. إغلاق الحقل لا يحذف هذه القيم.',
      1: 'توجد قيمة مسجلة في مركبة واحدة. إغلاق الحقل لا يحذف هذه القيم.',
      2: 'توجد قيم مسجلة في مركبتين. إغلاق الحقل لا يحذف هذه القيم.',
    },
  } as Record<AppLocale, Record<0 | 1 | 2, string>>

  for (const dil of ['tr', 'en', 'ar'] as const) {
    for (const sayi of [0, 1, 2] as const) {
      it(`${dil} · ${sayi}`, async () => {
        vi.mocked(api.fetchFieldSettings).mockResolvedValue([
          { ...HARITA, vehiclesWithValue: sayi },
        ])
        await panel('field-settings', 'manager', dil)
        expect(
          within(await kart('paint_change_map')).getByTestId('field-setting-count').textContent,
        ).toBe(beklenen[dil][sayi])
      })
    }
  }
})

describe('0030/AC-55: "Zorunlu" seçilince zorunluluk notu görünür, başka seçime geçince kaybolur', () => {
  it('not', async () => {
    await panel()
    const k = await kart('paint_change_map')
    expect(within(k).queryByTestId('field-setting-required-note')).toBeNull()

    fireEvent.click(radyo(k, 'Zorunlu'))
    expect(within(k).getByTestId('field-setting-required-note').textContent).toBe(
      'Zorunluluk yalnız bundan sonraki yayına almalarda uygulanır; yayındaki ilanlar yayında kalır.',
    )

    fireEvent.click(radyo(k, 'İsteğe bağlı'))
    expect(within(k).queryByTestId('field-setting-required-note')).toBeNull()
  })
})

describe('0030/AC-56: Seçim kayıtlı değerle aynıyken Kaydet devre dışı; radyo değişince etkin, geri alınınca yeniden devre dışı', () => {
  it('kirli izleme', async () => {
    await panel()
    const k = await kart('paint_change_map')
    const kaydet = within(k).getByTestId<HTMLButtonElement>('field-setting-save')
    expect(kaydet.disabled).toBe(true)

    fireEvent.click(radyo(k, 'Gizli'))
    expect(kaydet.disabled).toBe(false)

    fireEvent.click(radyo(k, 'Görünür'))
    expect(kaydet.disabled).toBe(true)
  })
})

describe('0030/AC-57: Başarılı kayıttan sonra canlı bölgede "Kaydedildi"; aynı kartın ikinci kaydı yanıttaki yeni version\'ı gönderir', () => {
  it('sürüm yanıttan', async () => {
    vi.mocked(api.saveFieldSetting)
      .mockResolvedValueOnce({ ...HARITA, publicVisibility: 'hidden', version: 2 })
      .mockResolvedValueOnce({ ...HARITA, publicVisibility: 'visible', version: 3 })
    await panel()
    const k = await kart('paint_change_map')

    fireEvent.click(radyo(k, 'Gizli'))
    fireEvent.click(within(k).getByTestId('field-setting-save'))
    expect((await within(k).findByTestId('field-setting-saved')).textContent).toBe('Kaydedildi')
    expect(within(k).getByTestId('field-setting-live').getAttribute('aria-live')).toBe('polite')

    fireEvent.click(radyo(k, 'Görünür'))
    fireEvent.click(within(k).getByTestId('field-setting-save'))
    await waitFor(() =>
      expect(api.saveFieldSetting).toHaveBeenLastCalledWith(
        'paint_change_map',
        'optional',
        'visible',
        2,
        'tr',
      ),
    )
  })
})

describe('0030/AC-58: 409\'da kartta 409 metni ve "Yeniden yükle"; "Yeniden yükle" listeyi yeniden okur ve seçimi sunucu değerine döndürür', () => {
  it('çakışma', async () => {
    vi.mocked(api.saveFieldSetting).mockRejectedValue(new ApiError('concurrency.lost', null, 409))
    await panel()
    const k = await kart('paint_change_map')
    fireEvent.click(radyo(k, 'Gizli'))
    fireEvent.click(within(k).getByTestId('field-setting-save'))

    const cakisma = await within(k).findByTestId('field-setting-conflict')
    expect(within(cakisma).getByText('Bu ayar başka bir oturumda değişti.')).toBeTruthy()
    const once = vi.mocked(api.fetchFieldSettings).mock.calls.length

    vi.mocked(api.fetchFieldSettings).mockResolvedValue([
      TRAMER,
      { ...HARITA, formState: 'required', version: 4 },
    ])
    fireEvent.click(within(cakisma).getByRole('button', { name: 'Yeniden yükle' }))

    await waitFor(() =>
      expect(radyo(screen.getByTestId('field-setting-paint_change_map'), 'Zorunlu').checked).toBe(
        true,
      ),
    )
    const yeni = screen.getByTestId('field-setting-paint_change_map')
    expect(radyo(yeni, 'Görünür').checked).toBe(true)
    expect(vi.mocked(api.fetchFieldSettings).mock.calls.length).toBeGreaterThan(once)
    expect(within(yeni).queryByTestId('field-setting-conflict')).toBeNull()
  })
})

describe('0030/AC-59: 422 public_unsupported, invalid_form_state ve request.invalid_body kendi çevirisiyle; bilinmeyen kod genel metne düşer', () => {
  const metinler: [string, string][] = [
    [
      'field_setting.public_unsupported',
      'Bu bilgi vitrinde gösterilemez; görünürlük Gizli kalmalı.',
    ],
    [
      'field_setting.invalid_form_state',
      'Araç formundaki durum geçersiz. Bir seçenek seçip yeniden deneyin.',
    ],
    ['request.invalid_body', 'Gönderilen bilgi okunamadı. Sayfayı yenileyip yeniden deneyin.'],
    ['field_setting.something_new', 'Ayar kaydedilemedi. Yeniden deneyin.'],
  ]

  for (const [kod, metin] of metinler) {
    it(kod, async () => {
      vi.mocked(api.saveFieldSetting).mockRejectedValue(new ApiError(kod, null, 422))
      await panel()
      const k = await kart('paint_change_map')
      fireEvent.click(radyo(k, 'Gizli'))
      fireEvent.click(within(k).getByTestId('field-setting-save'))
      expect((await within(k).findByTestId('field-setting-error')).textContent).toBe(metin)
    })
  }
})

describe('0030/AC-60: Bir kartın hatası öbür kartta görünmez; bir kartın kaydı öbür kartın seçimini sıfırlamaz', () => {
  it('kartlar bağımsız', async () => {
    vi.mocked(api.saveFieldSetting).mockRejectedValueOnce(
      new ApiError('field_setting.invalid_form_state', null, 422),
    )
    await panel()
    const tramer = await kart('damage_record_amount')
    const harita = await kart('paint_change_map')

    fireEvent.click(radyo(tramer, 'Zorunlu'))
    fireEvent.click(radyo(harita, 'Gizli'))
    fireEvent.click(within(harita).getByTestId('field-setting-save'))

    await within(harita).findByTestId('field-setting-error')
    expect(within(tramer).queryByTestId('field-setting-error')).toBeNull()

    vi.mocked(api.saveFieldSetting).mockResolvedValueOnce({
      ...HARITA,
      publicVisibility: 'hidden',
      version: 2,
    })
    fireEvent.click(within(harita).getByTestId('field-setting-save'))
    await within(harita).findByTestId('field-setting-saved')

    expect(radyo(tramer, 'Zorunlu').checked).toBe(true)
    expect(within(tramer).queryByTestId('field-setting-saved')).toBeNull()
  })
})

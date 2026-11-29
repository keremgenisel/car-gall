import { describe, expect, it } from 'vitest'
import { ApiError } from '../api/client'
import { isSessionLost, returnTarget } from './adminSession'
import { adminPath, parseRoute, type AdminView } from './route'

const KOKEN = 'http://localhost'

function hedef(pathname: string, search = ''): string {
  return returnTarget({ pathname, search, origin: KOKEN })
}

describe('0031 D1/D3 — panel adresleri', () => {
  it("0031/AC-1: parseRoute('/admin') Pano'dur", () => {
    expect(parseRoute('/admin')).toEqual({ kind: 'admin', view: 'dashboard' })
  })

  it("0031/AC-2: parseRoute('/admin/staff') Personel ekranıdır", () => {
    expect(parseRoute('/admin/staff')).toEqual({ kind: 'admin', view: 'staff' })
  })

  it("0031/AC-3: tanınmayan alt yol Pano'ya çözülür, Personel'e değil", () => {
    for (const yol of ['/admin/yok', '/admin/staffx']) {
      expect(parseRoute(yol)).toEqual({ kind: 'admin', view: 'dashboard' })
    }
  })

  it('0031/AC-4: adminPath() = adminPath(dashboard) = /admin; staff = /admin/staff; öbürleri değişmedi', () => {
    expect(adminPath()).toBe('/admin')
    expect(adminPath('dashboard')).toBe('/admin')
    expect(adminPath('staff')).toBe('/admin/staff')

    const oburleri: readonly [AdminView, string][] = [
      ['password', '/admin/password'],
      ['vehicles', '/admin/vehicles'],
      ['vehicle-new', '/admin/vehicle-new'],
      ['two-factor', '/admin/two-factor'],
      ['content', '/admin/content'],
      ['content-home', '/admin/content/home'],
      ['gallery', '/admin/gallery'],
      ['branches', '/admin/branches'],
      ['branch-new', '/admin/branches/new'],
      ['brands', '/admin/brands'],
      ['field-settings', '/admin/field-settings'],
    ]
    for (const [view, yol] of oburleri) {
      expect(adminPath(view)).toBe(yol)
      expect(parseRoute(yol)).toMatchObject({ kind: 'admin', view })
    }
  })
})

describe('0031 D5/D6 — dönüş adresi', () => {
  it('0031/AC-26: kökeni, ilk parçası ya da biçimi tutmayan girdi /admin döner; panel içi yol kendisini döner', () => {
    for (const girdi of [
      '//evil.example/admin',
      '/\\evil.example',
      'https://evil.example/admin',
      'javascript:alert(1)',
      '/tr/cars',
      '',
    ]) {
      expect(hedef(girdi), girdi).toBe('/admin')
    }
    expect(hedef('/admin/brands/x', '?y=1')).toBe('/admin/brands/x?y=1')
  })

  it('0031/AC-26 (ek): yolu normalleşince panelden çıkan girdi de /admin döner', () => {
    expect(hedef('/admin/../tr/cars')).toBe('/admin')
    expect(hedef('/admin/..//evil.example')).toBe('/admin')
  })

  it('0031/AC-23: # parçası dönüşte atılır', () => {
    expect(
      returnTarget({
        pathname: '/admin/vehicles',
        search: '',
        origin: KOKEN,
        hash: '#ust',
      } as never),
    ).toBe('/admin/vehicles')
  })

  it("0031/AC-22 (yardımcı): /admin/password Pano'ya döner", () => {
    expect(hedef('/admin/password')).toBe('/admin')
    expect(hedef('/admin/password', '?x=1')).toBe('/admin')
    // QA 2 BULGU-3 — rotanın parola ekranına çözdüğü her biçim.
    for (const yol of ['/admin/password/', '/admin//password', '/admin/password/x']) {
      expect(parseRoute(yol), yol).toMatchObject({ kind: 'admin', view: 'password' })
      expect(hedef(yol), yol).toBe('/admin')
    }
  })

  it('0031/D6: sorgu dizesi taşınır ama yorumlanmaz', () => {
    expect(hedef('/admin', '?returnUrl=https://evil.example&next=//evil.example')).toBe(
      '/admin?returnUrl=https://evil.example&next=//evil.example',
    )
  })
})

describe('0031 D8 — "oturum düştü"nün tanımı', () => {
  const tablo: readonly [string, ApiError | Error, boolean][] = [
    ['gövdesiz 401 (politika reddi)', new ApiError('api.unavailable', null, 401), true],
    ['401 identity.no_session', new ApiError('identity.no_session', null, 401), true],
    [
      '401 identity.two_factor_invalid (AC-37)',
      new ApiError('identity.two_factor_invalid', null, 401),
      false,
    ],
    [
      '401 identity.two_factor_pending_expired',
      new ApiError('identity.two_factor_pending_expired', null, 401),
      false,
    ],
    [
      '401 identity.invalid_credentials',
      new ApiError('identity.invalid_credentials', null, 401),
      false,
    ],
    [
      '403 identity.no_session — CrossOriginGuard (AC-75)',
      new ApiError('identity.no_session', null, 403),
      false,
    ],
    ['403 gövdesiz (AC-38)', new ApiError('api.unavailable', null, 403), false],
    ['500 (AC-38)', new ApiError('api.unavailable', null, 500), false],
    ['ağ hatası', new ApiError('api.unavailable', null, null), false],
    ['ApiError olmayan hata', new Error('x'), false],
  ]

  for (const [ad, hata, beklenen] of tablo) {
    it(`${ad} → ${beklenen ? 'düştü' : 'düşmedi'}`, () => {
      expect(isSessionLost(hata)).toBe(beklenen)
    })
  }
})

import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { LocaleProvider } from '../LocaleProvider'
import { ApiError } from '../../shared/api/client'
import type { CurrentSession } from '../../shared/api/types'
import { parseRoute, type AdminView } from '../../shared/lib/route'
import { AdminApp } from './AdminApp'

/**
 * `0031` D5–D7, D11 — giriş sonrası dönüş adresi: BULUNULAN adres, parametre yok. Kabuk gerçek; yalnız
 * kimlik istemcisi sahtelenir. jsdom'da `pathname` `/`'dir (tuzak 4): adres her testte açıkça kurulur.
 */
vi.mock('../../shared/api/identity', () => ({
  fetchCurrentSession: vi.fn(),
  fetchStaff: vi.fn(),
  addStaff: vi.fn(),
  logout: vi.fn(),
  login: vi.fn(),
  verifyTwoFactor: vi.fn(),
  discardPendingLogin: vi.fn(),
  changeOwnPassword: vi.fn(),
  fetchTwoFactorStatus: vi.fn(),
  startTwoFactorEnrollment: vi.fn(),
  confirmTwoFactorEnrollment: vi.fn(),
  disableTwoFactor: vi.fn(),
  regenerateRecoveryCodes: vi.fn(),
  resetStaffTwoFactor: vi.fn(),
}))

vi.mock('../../shared/api/dealershipAdmin', () => ({
  fetchBranchList: vi.fn(),
}))

const identity = await import('../../shared/api/identity')

function oturum(role = 'manager'): CurrentSession {
  return {
    staffId: '0192c000-0000-7000-8000-00000000a001',
    displayName: 'Ayşe Yılmaz',
    // AC-9 — tanınmayan rol kodu da kurulabilsin.
    role: role as CurrentSession['role'],
    preferredLocale: 'tr',
    mustChangePassword: false,
    twoFactorEnrolled: true,
  }
}

/** Bulunulan adres; `assign` casusu döner. */
function adres(pathname: string, search = '', hash = '') {
  const assign = vi.fn()
  const origin = 'http://localhost'
  vi.spyOn(window, 'location', 'get').mockReturnValue({
    pathname,
    search,
    hash,
    origin,
    href: `${origin}${pathname}${search}${hash}`,
    assign,
  } as unknown as Location)
  return assign
}

/** Uygulamanın yaptığı gibi: görünüm adresten çözülür. */
function ekran(pathname: string) {
  const route = parseRoute(pathname)
  const props = route.kind === 'admin' ? route : { view: 'dashboard' as AdminView }
  render(
    <LocaleProvider locale="tr">
      <AdminApp {...props} />
    </LocaleProvider>,
  )
}

function oturumYok() {
  vi.mocked(identity.fetchCurrentSession).mockRejectedValue(
    new ApiError('identity.no_session', null, 401),
  )
}

async function parolaGir() {
  fireEvent.change(await screen.findByLabelText('E-posta'), { target: { value: 'ayse@ornek.com' } })
  fireEvent.change(screen.getByLabelText('Parola'), { target: { value: 'cok-guclu-parola' } })
  fireEvent.click(screen.getByRole('button', { name: 'Giriş yap' }))
}

afterEach(() => {
  cleanup()
  vi.clearAllMocks()
  vi.restoreAllMocks()
})

describe('0031 D5/D11 — giriş bulunulan adrese döner', () => {
  it('0031/AC-17: oturumsuz /admin/vehicles/abc?x=1 adresinde parola fazıyla tamamlanan giriş aynı adrese tam gezinme yapar', async () => {
    const assign = adres('/admin/vehicles/abc', '?x=1')
    oturumYok()
    vi.mocked(identity.login).mockResolvedValue({ status: 'completed', session: oturum() })

    ekran('/admin/vehicles/abc')
    await parolaGir()

    await waitFor(() => expect(assign).toHaveBeenCalledWith('/admin/vehicles/abc?x=1'))
  })

  it('0031/AC-18: aynı adreste ikinci adım KODU ile tamamlanan giriş aynı hedefe gider', async () => {
    const assign = adres('/admin/vehicles/abc', '?x=1')
    oturumYok()
    vi.mocked(identity.login).mockResolvedValue({ status: 'two_factor_required' })
    vi.mocked(identity.verifyTwoFactor).mockResolvedValue({
      status: 'completed',
      session: oturum(),
    })

    ekran('/admin/vehicles/abc')
    await parolaGir()
    fireEvent.change(await screen.findByLabelText('Doğrulama kodu'), {
      target: { value: '123456' },
    })
    fireEvent.click(screen.getByRole('button', { name: 'Doğrula' }))

    await waitFor(() => expect(assign).toHaveBeenCalledWith('/admin/vehicles/abc?x=1'))
  })

  it('0031/AC-19: aynı adreste KURTARMA KODU ile tamamlanan giriş aynı hedefe gider', async () => {
    const assign = adres('/admin/vehicles/abc', '?x=1')
    oturumYok()
    vi.mocked(identity.login).mockResolvedValue({ status: 'two_factor_required' })
    vi.mocked(identity.verifyTwoFactor).mockResolvedValue({
      status: 'completed',
      session: oturum(),
    })

    ekran('/admin/vehicles/abc')
    await parolaGir()
    fireEvent.click(await screen.findByTestId('two-factor-toggle-input'))
    fireEvent.change(screen.getByLabelText('Kurtarma kodu'), {
      target: { value: 'ABCD-EFGH-JKLM-NPQR' },
    })
    fireEvent.click(screen.getByRole('button', { name: 'Doğrula' }))

    await waitFor(() => expect(assign).toHaveBeenCalledWith('/admin/vehicles/abc?x=1'))
    expect(vi.mocked(identity.verifyTwoFactor).mock.calls[0]?.[0]).toBe('ABCD-EFGH-JKLM-NPQR')
  })

  it('0031/AC-20: kapılı oturumda kurulumu biten personelin "Devam et"i bulunulan adrese gider; kurulum zaten yapılmışsa da', async () => {
    const assign = adres('/admin/content/home')
    vi.mocked(identity.fetchCurrentSession).mockRejectedValue(
      new ApiError('identity.two_factor_setup_required', null, 403),
    )
    vi.mocked(identity.fetchTwoFactorStatus).mockResolvedValue({
      enrolled: false,
      required: true,
      remainingRecoveryCodes: 0,
    })
    vi.mocked(identity.startTwoFactorEnrollment).mockResolvedValue({
      secretUri: 'otpauth://totp/Galeri:ayse?secret=JBSWY3DPEHPK3PXP&issuer=Galeri',
      secret: 'JBSWY3DPEHPK3PXP',
    })
    vi.mocked(identity.confirmTwoFactorEnrollment).mockResolvedValue({
      codes: ['ABCD-EFGH-JKLM-NPQR'],
    })

    ekran('/admin/content/home')
    fireEvent.click(await screen.findByTestId('two-factor-start'))
    fireEvent.change(await screen.findByLabelText('Uygulamadaki kod'), {
      target: { value: '123456' },
    })
    fireEvent.click(screen.getByTestId('two-factor-confirm'))
    fireEvent.click(await screen.findByTestId('two-factor-enrolled-continue'))
    expect(assign).toHaveBeenCalledWith('/admin/content/home')

    cleanup()
    const ikinci = adres('/admin/content/home')
    vi.mocked(identity.fetchTwoFactorStatus).mockResolvedValue({
      enrolled: true,
      required: true,
      remainingRecoveryCodes: 10,
    })
    ekran('/admin/content/home')
    await waitFor(() => expect(ikinci).toHaveBeenCalledWith('/admin/content/home'))
  })

  it('0031/AC-21: zorunlu parola değişikliği bitince "Giriş ekranına dön" bulunulan adrese; elle yazılmış /admin yok', async () => {
    adres('/admin/vehicles/abc')
    vi.mocked(identity.fetchCurrentSession).mockRejectedValue(
      new ApiError('identity.password_change_required', null, 403),
    )
    vi.mocked(identity.changeOwnPassword).mockResolvedValue(undefined as never)

    ekran('/admin/vehicles/abc')
    fireEvent.change(await screen.findByLabelText('Mevcut parolanız'), {
      target: { value: 'eski-parola-1234' },
    })
    fireEvent.change(screen.getByLabelText('Yeni parolanız'), {
      target: { value: 'yeni-cok-guclu-parola' },
    })
    fireEvent.click(screen.getByRole('button', { name: 'Parolamı değiştir' }))

    const baglanti = (await screen.findByTestId('password-changed')).querySelector('a')
    expect(baglanti?.getAttribute('href')).toBe('/admin/vehicles/abc')
  })

  it('0031/AC-22: bulunulan adres /admin/password iken "Giriş ekranına dön" ve giriş dönüşü /admin', async () => {
    adres('/admin/password')
    vi.mocked(identity.fetchCurrentSession).mockRejectedValue(
      new ApiError('identity.password_change_required', null, 403),
    )
    vi.mocked(identity.changeOwnPassword).mockResolvedValue(undefined as never)

    ekran('/admin/password')
    fireEvent.change(await screen.findByLabelText('Mevcut parolanız'), {
      target: { value: 'eski-parola-1234' },
    })
    fireEvent.change(screen.getByLabelText('Yeni parolanız'), {
      target: { value: 'yeni-cok-guclu-parola' },
    })
    fireEvent.click(screen.getByRole('button', { name: 'Parolamı değiştir' }))
    expect(
      (await screen.findByTestId('password-changed')).querySelector('a')?.getAttribute('href'),
    ).toBe('/admin')

    cleanup()
    const assign = adres('/admin/password')
    oturumYok()
    vi.mocked(identity.login).mockResolvedValue({ status: 'completed', session: oturum() })
    ekran('/admin/password')
    await parolaGir()
    await waitFor(() => expect(assign).toHaveBeenCalledWith('/admin'))
  })

  it("0031/AC-24: çıkış her adreste /admin'e tam gezinme yapar (dönüş yardımcısı değil)", async () => {
    for (const yol of ['/admin/vehicles/abc', '/admin/staff', '/admin/content/home']) {
      const assign = adres(yol, '?x=1')
      vi.mocked(identity.fetchCurrentSession).mockResolvedValue(oturum())
      vi.mocked(identity.logout).mockResolvedValue(undefined)
      vi.mocked(identity.fetchStaff).mockReturnValue(new Promise(() => {}))

      ekran(yol)
      fireEvent.click(await screen.findByRole('button', { name: 'Çıkış yap' }))
      await waitFor(() => expect(assign).toHaveBeenCalledWith('/admin'))
      cleanup()
    }
  })
})

describe('0031 D6 — açık yönlendirme yok', () => {
  it('0031/AC-27: oturumsuz /admin?returnUrl=…&next=…&redirect=… adresinde giriş sonrası hedef aynı kökenli /admin?returnUrl=…', async () => {
    const sorgu =
      '?returnUrl=https://evil.example&next=//evil.example&redirect=https://evil.example'
    const assign = adres('/admin', sorgu)
    oturumYok()
    vi.mocked(identity.login).mockResolvedValue({ status: 'completed', session: oturum() })

    ekran('/admin')
    await parolaGir()

    await waitFor(() => expect(assign).toHaveBeenCalledTimes(1))
    const hedef = String(assign.mock.calls[0]?.[0])
    expect(hedef).toBe(`/admin${sorgu}`)
    expect(hedef.startsWith('/')).toBe(true)
    expect(hedef.startsWith('//')).toBe(false)
    expect(new URL(hedef, 'http://localhost').origin).toBe('http://localhost')
  })
})

describe('0031 D7 — yetkisiz dönüş adresi "erişim yok" basar', () => {
  it('0031/AC-30: oturumsuz /admin/branches adresinde giriş yapan Satış Danışmanı, sayfa yeniden açılınca admin-no-access görür; şube isteği gitmez', async () => {
    const dealership = await import('../../shared/api/dealershipAdmin')
    const assign = adres('/admin/branches')
    oturumYok()
    vi.mocked(identity.login).mockResolvedValue({
      status: 'completed',
      session: oturum('sales_advisor'),
    })
    ekran('/admin/branches')
    await parolaGir()
    await waitFor(() => expect(assign).toHaveBeenCalledWith('/admin/branches'))
    cleanup()

    // Tam gezinmeden sonraki açılış: oturum var.
    adres('/admin/branches')
    vi.mocked(identity.fetchCurrentSession).mockResolvedValue(oturum('sales_advisor'))
    ekran('/admin/branches')

    expect(await screen.findByTestId('admin-no-access')).toBeTruthy()
    expect(screen.queryByTestId('login-form')).toBeNull()
    expect(vi.mocked(dealership.fetchBranchList)).not.toHaveBeenCalled()

    // Pozitif kontrol: aynı casus Yöneticinin şube isteğini YAKALIYOR (ölçü boş geçmiyor).
    cleanup()
    adres('/admin/branches')
    vi.mocked(identity.fetchCurrentSession).mockResolvedValue(oturum('manager'))
    vi.mocked(dealership.fetchBranchList).mockReturnValue(new Promise(() => {}))
    ekran('/admin/branches')
    await waitFor(() => expect(vi.mocked(dealership.fetchBranchList)).toHaveBeenCalled())
  })

  it('0031/AC-31: oturumsuz /admin/staff adresinde giriş yapan İçerik Editörü admin-no-access görür; staff-table yok, personel isteği gitmez', async () => {
    const assign = adres('/admin/staff')
    oturumYok()
    vi.mocked(identity.login).mockResolvedValue({
      status: 'completed',
      session: oturum('content_editor'),
    })
    ekran('/admin/staff')
    await parolaGir()
    await waitFor(() => expect(assign).toHaveBeenCalledWith('/admin/staff'))
    cleanup()

    adres('/admin/staff')
    vi.mocked(identity.fetchCurrentSession).mockResolvedValue(oturum('content_editor'))
    ekran('/admin/staff')

    expect(await screen.findByTestId('admin-no-access')).toBeTruthy()
    expect(screen.queryByTestId('staff-table')).toBeNull()
    expect(vi.mocked(identity.fetchStaff)).not.toHaveBeenCalled()

    cleanup()
    adres('/admin/staff')
    vi.mocked(identity.fetchCurrentSession).mockResolvedValue(oturum('manager'))
    vi.mocked(identity.fetchStaff).mockReturnValue(new Promise(() => {}))
    ekran('/admin/staff')
    await waitFor(() => expect(vi.mocked(identity.fetchStaff)).toHaveBeenCalled())
  })
})

describe('0031 D8 — 401 her zaman oturum düşmesi değil', () => {
  it('0031/AC-37: kurulumda yanlış onay kodu (401 identity.two_factor_invalid) gezinme yapmaz; ekran kendi hatasını gösterir', async () => {
    const assign = adres('/admin/two-factor')
    vi.mocked(identity.fetchCurrentSession).mockResolvedValue(oturum())
    vi.mocked(identity.fetchTwoFactorStatus).mockResolvedValue({
      enrolled: false,
      required: false,
      remainingRecoveryCodes: 0,
    })
    vi.mocked(identity.startTwoFactorEnrollment).mockResolvedValue({
      secretUri: 'otpauth://totp/Galeri:ayse?secret=JBSWY3DPEHPK3PXP&issuer=Galeri',
      secret: 'JBSWY3DPEHPK3PXP',
    })
    vi.mocked(identity.confirmTwoFactorEnrollment).mockRejectedValue(
      new ApiError('identity.two_factor_invalid', null, 401),
    )

    ekran('/admin/two-factor')
    fireEvent.click(await screen.findByTestId('two-factor-start'))
    fireEvent.change(await screen.findByLabelText('Uygulamadaki kod'), {
      target: { value: '123456' },
    })
    fireEvent.click(screen.getByTestId('two-factor-confirm'))

    expect(await screen.findByTestId('two-factor-error')).toBeTruthy()
    expect(assign).not.toHaveBeenCalled()
  })
})

describe("0031 D5 (QA 2 BULGU-3) — parola ekranının her biçiminden giriş Pano'ya döner", () => {
  for (const yol of ['/admin/password/', '/admin//password', '/admin/password/x']) {
    it(`oturumsuz ${yol} adresinde giriş /admin'e tam gezinme yapar`, async () => {
      const assign = adres(yol)
      oturumYok()
      vi.mocked(identity.login).mockResolvedValue({ status: 'completed', session: oturum() })

      ekran(yol)
      await parolaGir()

      await waitFor(() => expect(assign).toHaveBeenCalledWith('/admin'))
    })
  }
})

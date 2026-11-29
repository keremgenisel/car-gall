// İLK import: panel kataloğu panelin herhangi bir modülü değerlendirilmeden kaydedilir (ADR 0013).
import '../../shared/i18n/panel'
import { useEffect, useState } from 'react'
import { useLocale } from '../localeContext'
import { ApiError } from '../../shared/api/client'
import { fetchCurrentSession, logout } from '../../shared/api/identity'
import type { CurrentSession } from '../../shared/api/types'
import { adminPath, type AdminView } from '../../shared/lib/route'
import { FieldSettingsPage } from '../../features/catalog/admin/FieldSettingsPage'
import { VehicleEditPage } from '../../features/catalog/admin/VehicleEditPage'
import { VehicleFormPage } from '../../features/catalog/admin/VehicleFormPage'
import { VehicleListPage } from '../../features/catalog/admin/VehicleListPage'
import { VehicleMediaPage } from '../../features/catalog/admin/VehicleMediaPage'
import { ForcePasswordChangePage } from '../../features/identity/ForcePasswordChangePage'
import { LoginPage } from '../../features/identity/LoginPage'
import { StaffListPage } from '../../features/identity/StaffListPage'
import { TwoFactorPage } from '../../features/identity/TwoFactorPage'
import { ContentAdminPage } from '../../features/content/admin/ContentAdminPage'
import { ContentEditPage } from '../../features/content/admin/ContentEditPage'
import { HomeTextsPage } from '../../features/content/admin/HomeTextsPage'
import { BranchEditPage } from '../../features/dealership/admin/BranchEditPage'
import { BranchListPage } from '../../features/dealership/admin/BranchListPage'
import { GalleryProfilePage } from '../../features/dealership/admin/GalleryProfilePage'
import { BrandEditPage } from '../../features/reference/admin/BrandEditPage'
import { BrandListPage } from '../../features/reference/admin/BrandListPage'
import { EmptyState } from '../../shared/ui'

type Gate =
  | { readonly kind: 'checking' }
  | { readonly kind: 'signedOut' }
  | { readonly kind: 'mustChangePassword' }
  /**
   * 0013 D13/D36 — kurulumu olmayan zorunlu rol. Kabuk bunu `/me`'nin `403`'ünden
   * öğreniyor: kapının beyaz listesi D13'ün üç yolu olarak kaldı ve `/me` orada yok.
   * Desen `mustChangePassword`'ün aynısı.
   */
  | { readonly kind: 'mustEnrollTwoFactor' }
  | { readonly kind: 'signedIn'; readonly session: CurrentSession }

/**
 * Panelin korumalı kabuğu (0006 R7).
 *
 * Oturum durumu SUNUCUDAN öğrenilir; uç oturum çerezini okuyamaz (C17, AC-29) ve
 * "giriş yapmış mıyım" sorusunun cevabı yalnız bir istekle alınabilir.
 *
 * `401` giriş ekranına götürür; `403` GÖTÜRMEZ (C19, AC-27) — yetkisi olmayan personel
 * aksi hâlde giriş–yönlendirme döngüsüne girerdi. Tek istisna
 * `identity.password_change_required`: o bir yetki reddi değil, zorunlu bir adımdır
 * (R10) ve kendi ekranına götürür.
 */
export function AdminApp({
  view = 'staff',
  vehicleId,
  pageId,
  branchId,
  brandId,
}: {
  readonly view?: AdminView
  readonly vehicleId?: string
  readonly pageId?: string
  /** `0020` — `branch-edit` görünümünün şube kimliği. */
  readonly branchId?: string
  /** `0021` — `brand-edit` görünümünün marka kimliği. */
  readonly brandId?: string
}) {
  const { locale, t } = useLocale()
  const [gate, setGate] = useState<Gate>({ kind: 'checking' })

  useEffect(() => {
    const controller = new AbortController()

    fetchCurrentSession(locale, controller.signal)
      .then((session) =>
        setGate(
          session.mustChangePassword
            ? { kind: 'mustChangePassword' }
            : { kind: 'signedIn', session },
        ),
      )
      .catch((cause: unknown) => {
        if (cause instanceof DOMException && cause.name === 'AbortError') {
          return
        }

        if (cause instanceof ApiError && cause.errorCode === 'identity.password_change_required') {
          setGate({ kind: 'mustChangePassword' })
          return
        }

        if (cause instanceof ApiError && cause.errorCode === 'identity.two_factor_setup_required') {
          setGate({ kind: 'mustEnrollTwoFactor' })
          return
        }

        setGate({ kind: 'signedOut' })
      })

    return () => controller.abort()
  }, [locale])

  if (gate.kind === 'checking') {
    return (
      <div className="admin-page admin-page--narrow" data-testid="admin-loading">
        <p>{t('admin.loading')}</p>
      </div>
    )
  }

  if (gate.kind === 'signedOut') {
    return (
      <LoginPage
        onSignedIn={() => {
          // 0013 D14 — ikinci adım giriş ekranının bir FAZI; buraya ancak adım geçildikten
          // (ya da kurulumsuz hesapta kapılı oturum verildikten) sonra geliniyor.
          // TAM GEZİNME, istemci tarafı geçiş değil: panelin dili `<html lang dir>` ile
          // SUNUCUDAN basılır (R16, AC-54, AC-55) ve o ancak oturum varken personelin
          // tercihine göre çözülebilir. İstemci tarafında geçilseydi panel, giriş
          // ekranının dilinde — yani kurulum varsayılanında — kalırdı ve uçta yeniden
          // hesaplamak `docs/frontend.md` § 6'yı ihlal ederdi.
          window.location.assign(adminPath())
        }}
      />
    )
  }

  if (gate.kind === 'mustChangePassword') {
    return <ForcePasswordChangePage />
  }

  // D6/D13 — SIRA: parola kapısı yukarıda, kurulum kapısı burada. İkisi birden bekleyen
  // personel önce parolasını değiştirir; sunucudaki iki ara katman da bu sırada çalışıyor.
  if (gate.kind === 'mustEnrollTwoFactor') {
    // Kurulum bitince TAM GEZİNME — girişteki gerekçeyle aynı: kapı yeniden sorulur ve
    // panelin dili sunucudan basılır (D14). Yalnız ekranı tazelemek kapıyı bu hâlde
    // bırakıyordu ve panele dönülemiyordu.
    return <TwoFactorPage onEnrolled={() => window.location.assign(adminPath())} />
  }

  return (
    <div className="admin-shell" data-testid="admin-shell">
      <header className="admin-shell__bar">
        <span className="admin-shell__brand">{t('admin.title')}</span>
        <span className="admin-shell__user" dir="auto">
          {gate.session.displayName}
        </span>
        <button
          type="button"
          className="ui-button ui-button--text"
          onClick={async () => {
            await logout(locale)

            // Çıkışta da tam gezinme: oturum gittiği için kabuk artık kurulum
            // varsayılan diliyle basılmalı.
            window.location.assign(adminPath())
          }}
        >
          {t('admin.logout')}
        </button>
      </header>

      {/*
        0010a — panelin ikinci yüzeyi geldi ve gezinme artık gerekiyor: araç kaydı
        ekranından listeye dönecek bir yol olmadan iki ekran birbirine bakmaz.

        Personel yönetimi bağlantısı YALNIZ Yöneticiye basılır (0008/AC-4): yetkisi
        olmayana basılan bir bağlantı, sunucunun `403`'üne yürüyen bir davet olurdu.
        Araç yüzeyi her role açık — R1 "oturum açmış personel" diyor, rol ayırmıyor.
      */}
      <nav className="admin-shell__nav" aria-label={t('admin.nav.label')}>
        {gate.session.role === 'manager' ? (
          <a
            className="admin-shell__nav-link"
            href={adminPath('staff')}
            aria-current={view === 'staff' ? 'page' : undefined}
          >
            {t('admin.nav.staff')}
          </a>
        ) : null}
        {/* 0013 D44 — her role basılıyor: ikinci adım opsiyonel rolde de kurulabilir. */}
        <a
          className="admin-shell__nav-link"
          href={adminPath('two-factor')}
          aria-current={view === 'two-factor' ? 'page' : undefined}
        >
          {t('admin.nav.twoFactor')}
        </a>
        <a
          className="admin-shell__nav-link"
          href={adminPath('vehicles')}
          aria-current={
            view === 'vehicles' ||
            view === 'vehicle-new' ||
            view === 'vehicle-edit' ||
            view === 'vehicle-media'
              ? 'page'
              : undefined
          }
        >
          {t('admin.nav.vehicles')}
        </a>
        {/*
          `0017` R24 — "İçerik" yalnız İçerik Editörü ve Yöneticiye basılır (D24). Diğer
          bağlantılar bu spec'ten önceki hâlinde kalır (AC-111).
        */}
        {canEditContent(gate.session.role) ? (
          <a
            className="admin-shell__nav-link"
            href={adminPath('content')}
            aria-current={isContentView(view) ? 'page' : undefined}
          >
            {t('admin.nav.content')}
          </a>
        ) : null}
        {/*
          `0020` R17 · D2 — galeri ve şubeler yalnız Yöneticiye basılır (AC-64): yetkisi
          olmayana basılan bağlantı sunucunun `403`'üne yürüyen bir davet olurdu.
        */}
        {gate.session.role === 'manager' ? (
          <>
            <a
              className="admin-shell__nav-link"
              href={adminPath('gallery')}
              aria-current={view === 'gallery' ? 'page' : undefined}
            >
              {t('admin.nav.gallery')}
            </a>
            <a
              className="admin-shell__nav-link"
              href={adminPath('branches')}
              aria-current={isBranchView(view) ? 'page' : undefined}
            >
              {t('admin.nav.branches')}
            </a>
            {/* `0021` R15 · D4 — marka ve model yönetimi yalnız Yöneticiye basılır (AC-52). */}
            <a
              className="admin-shell__nav-link"
              href={adminPath('brands')}
              aria-current={isBrandView(view) ? 'page' : undefined}
            >
              {t('admin.nav.brands')}
            </a>
            {/* `0030` D5 — araç alanları yalnız Yöneticiye basılır (AC-48, SS4). */}
            <a
              className="admin-shell__nav-link"
              href={adminPath('field-settings')}
              aria-current={view === 'field-settings' ? 'page' : undefined}
            >
              {t('admin.nav.fieldSettings')}
            </a>
          </>
        ) : null}
      </nav>

      <main className="admin-shell__content">
        {view === 'vehicles' ? <VehicleListPage /> : null}
        {view === 'vehicle-new' ? <VehicleFormPage /> : null}
        {view === 'vehicle-edit' && vehicleId !== undefined ? (
          <VehicleEditPage vehicleId={vehicleId} staffRole={gate.session.role} />
        ) : null}
        {/* 0012a D17 — medya yüzeyi düzenlemenin alt yolu; kendi ekranı, kendi kaydetme akışı. */}
        {view === 'vehicle-media' && vehicleId !== undefined ? (
          <VehicleMediaPage vehicleId={vehicleId} />
        ) : null}
        {view === 'password' ? <ForcePasswordChangePage /> : null}
        {view === 'content' && canEditContent(gate.session.role) ? <ContentAdminPage /> : null}
        {view === 'content-edit' && pageId !== undefined && canEditContent(gate.session.role) ? (
          <ContentEditPage pageId={pageId} />
        ) : null}
        {/* `0022` R9 — ana sayfa metinleri İçerik bölümünde, aynı rol kısıtıyla (D8, D9). */}
        {view === 'content-home' && canEditContent(gate.session.role) ? <HomeTextsPage /> : null}
        {isContentView(view) && !canEditContent(gate.session.role) ? (
          <div className="admin-page">
            <EmptyState
              title={t('admin.noAccess.title')}
              description={t('admin.noAccess.body')}
              testId="admin-no-access"
            />
          </div>
        ) : null}
        {view === 'two-factor' ? <TwoFactorPage /> : null}

        {/*
          `0020` D23 — Satış Danışmanı ve İçerik Editörü adresi doğrudan açtığında "erişim
          yok" görür (AC-65): ekran basılmaz, istek hiç gitmez ve `403` "getirilemedi" diye
          gösterilmez. Sınır sunucudadır (AC-66); bu dürüstlük meselesidir.
        */}
        {gate.session.role === 'manager' ? (
          <>
            {view === 'gallery' ? <GalleryProfilePage /> : null}
            {view === 'branches' ? <BranchListPage /> : null}
            {view === 'branch-new' ? <BranchEditPage /> : null}
            {view === 'branch-edit' && branchId !== undefined ? (
              <BranchEditPage key={branchId} branchId={branchId} />
            ) : null}
            {view === 'brands' ? <BrandListPage /> : null}
            {view === 'brand-edit' && brandId !== undefined ? (
              <BrandEditPage key={brandId} brandId={brandId} />
            ) : null}
            {view === 'field-settings' ? <FieldSettingsPage /> : null}
          </>
        ) : null}
        {/* `0030` D5 — doğrudan açılan adreste "erişim yok"; istek hiç gitmez (AC-49). */}
        {(view === 'gallery' ||
          isBranchView(view) ||
          isBrandView(view) ||
          view === 'field-settings') &&
        gate.session.role !== 'manager' ? (
          <div className="admin-page">
            <EmptyState
              title={t('admin.noAccess.title')}
              description={t('admin.noAccess.body')}
              testId="admin-no-access"
            />
          </div>
        ) : null}

        {/*
          R8 — erişilebilen işlemler ROLE göre belirlenir. Personel yönetimi yalnız
          Yöneticinindir (R9); başka rollerin bu ekranda yapabileceği bir şey yok.

          Ekranı yine de basıp sunucunun `403`'üne güvenmek YANLIŞ olurdu: liste ucu
          reddedince ekran "getirilemedi, tekrar dene" derdi ve bu yalan olurdu — istek
          başarısız olmadı, izin yok. `docs/frontend.md` § 3 boş durumun NEDENİNİ ve
          kullanıcının ne yapabileceğini söylemeyi zorunlu kılıyor.

          Bu bir güvenlik sınırı DEĞİL, dürüstlük meselesidir: sınır sunucuda ve
          AC-25/AC-26 onu orada sınıyor.
        */}
        {view === 'staff' && gate.session.role === 'manager' ? (
          <StaffListPage session={gate.session} />
        ) : null}

        {view === 'staff' && gate.session.role !== 'manager' ? (
          <div className="admin-page">
            <EmptyState
              title={t('admin.noAccess.title')}
              description={t('admin.noAccess.body')}
              testId="admin-no-access"
            />
          </div>
        ) : null}
      </main>
    </div>
  )
}

/**
 * `0017` D24/D25 — "İçerik" bölümünü görebilen roller. Bu bir güvenlik sınırı DEĞİL:
 * sınır sunucudaki `admin.content` politikasıdır (AC-109). Burada yalnız, yetkisi olmayana
 * `403`'e yürüyen bir bağlantı basılmaz.
 */
function canEditContent(role: string): boolean {
  return role === 'manager' || role === 'content_editor'
}

/** `0021` — markalar bölümünün iki görünümü; gezinmede tek bağlantı. */
function isBrandView(view: AdminView): boolean {
  return view === 'brands' || view === 'brand-edit'
}

/** "İçerik" bölümünün görünümleri; gezinmede tek bağlantı (`0017`, `0022` D9). */
function isContentView(view: AdminView): boolean {
  return view === 'content' || view === 'content-edit' || view === 'content-home'
}

/** `0020` — şubeler bölümünün üç görünümü; gezinmede tek bağlantı. */
function isBranchView(view: AdminView): boolean {
  return view === 'branches' || view === 'branch-new' || view === 'branch-edit'
}

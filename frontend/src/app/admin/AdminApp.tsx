// İLK import: panel kataloğu panelin herhangi bir modülü değerlendirilmeden kaydedilir (ADR 0013).
import '../../shared/i18n/panel'
import { useEffect, useState } from 'react'
import { useLocale } from '../localeContext'
import { ApiError } from '../../shared/api/client'
import { fetchCurrentSession, logout } from '../../shared/api/identity'
import type { CurrentSession } from '../../shared/api/types'
import { adminPath, type AdminView } from '../../shared/lib/route'
import { canAccess } from '../../shared/lib/adminAccess'
import { returnTarget } from '../../shared/lib/adminSession'
import { DashboardPage } from '../../features/dashboard/admin/DashboardPage'
import { LeadDetailPage } from '../../features/leads/admin/LeadDetailPage'
import { LeadListPage } from '../../features/leads/admin/LeadListPage'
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
  leadId,
}: {
  readonly view?: AdminView
  readonly vehicleId?: string
  readonly pageId?: string
  /** `0020` — `branch-edit` görünümünün şube kimliği. */
  readonly branchId?: string
  /** `0021` — `brand-edit` görünümünün marka kimliği. */
  readonly brandId?: string
  /** `0032` D13 — `lead-detail` görünümünün talep kimliği. */
  readonly leadId?: string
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
        // oturum-düştü: muaf — `/me`'nin `401`'i "oturum yok" demektir ve giriş formunu BURADA
        // basar; gezinmek döngü olurdu (`0031` D5, AC-14).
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

  // `0031` D3 — oturum açıkken tanınmayan alt yol Pano'yu basar ve adres `/admin`'e DÜZELTİLİR:
  // geçmişe kayıt eklenmez, tam gezinme yok (oturum durumu değişmedi, C3). Kökün kendisinde
  // düzeltme yok; oturum yoksa adres korunur, giriş sonrası dönüş D5'e göredir.
  const signedIn = gate.kind === 'signedIn'

  useEffect(() => {
    if (
      signedIn &&
      view === 'dashboard' &&
      window.location.pathname.replace(/\/+$/, '') !== adminPath()
    ) {
      window.history.replaceState(window.history.state, '', adminPath())
    }
  }, [signedIn, view])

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
          //
          // `0031` D5 — hedef BULUNULAN adres: giriş formu oradaydı (AC-17–AC-19).
          window.location.assign(returnTarget())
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
    // `0031` D5 — kurulumdan sonra da bulunulan adrese (AC-20).
    return <TwoFactorPage onEnrolled={() => window.location.assign(returnTarget())} />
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
            // varsayılan diliyle basılmalı. `0031` D5 (B6) — dönüş yardımcısı DEĞİL: çıkan kişi
            // bir sonraki kişiye kendi ekranını bırakmaz (AC-24).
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
        {/* `0031` D13 — Pano her rolün gezinmesinde ilk sıradadır. */}
        <a
          className="admin-shell__nav-link"
          href={adminPath('dashboard')}
          aria-current={view === 'dashboard' ? 'page' : undefined}
        >
          {t('admin.nav.dashboard')}
        </a>
        {/*
          Bağlantı yalnız erişebilen role basılır (`0008` AC-4, `0017` D24, `0020` D2, `0021` D4,
          `0030` D5): yetkisi olmayana basılan bağlantı sunucunun `403`'üne yürüyen bir davet olurdu.
          `0031` D2 — yüklem tek yerde (`canAccess`).
        */}
        {canAccess(gate.session.role, 'staff') ? (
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
        {/* `0032` D13 — "Talepler" Araçlar'dan hemen sonra; yalnız erişen role (D2). */}
        {canAccess(gate.session.role, 'leads') ? (
          <a
            className="admin-shell__nav-link"
            href={adminPath('leads')}
            aria-current={view === 'leads' || view === 'lead-detail' ? 'page' : undefined}
          >
            {t('admin.nav.leads')}
          </a>
        ) : null}
        {canAccess(gate.session.role, 'content') ? (
          <a
            className="admin-shell__nav-link"
            href={adminPath('content')}
            aria-current={isContentView(view) ? 'page' : undefined}
          >
            {t('admin.nav.content')}
          </a>
        ) : null}
        {canAccess(gate.session.role, 'gallery') ? (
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
        {/*
          `0020` D23, `0030` D5, `0031` D7 — rolüne kapalı ekranın adresi doğrudan açıldığında (giriş
          sonrası dönüşte de) "erişim yok" basılır: ekran basılmaz, isteği hiç gitmez ve `403`
          "getirilemedi" diye gösterilmez. Giriş ekranına dönülmez, sessizce Pano'ya da gidilmez.
          Bu bir güvenlik sınırı DEĞİL; sınır sunucudadır (`0006` C19).
        */}
        {canAccess(gate.session.role, view) ? (
          <>
            {view === 'dashboard' ? <DashboardPage role={gate.session.role} /> : null}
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
            {view === 'content' ? <ContentAdminPage /> : null}
            {view === 'content-edit' && pageId !== undefined ? (
              <ContentEditPage pageId={pageId} />
            ) : null}
            {/* `0022` R9 — ana sayfa metinleri İçerik bölümünde, aynı rol kısıtıyla (D8, D9). */}
            {view === 'content-home' ? <HomeTextsPage /> : null}
            {view === 'two-factor' ? <TwoFactorPage /> : null}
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
            {/*
              R8 — Personel yönetimi yalnız Yöneticinindir (R9). Ekranı basıp sunucunun `403`'üne
              güvenmek YANLIŞ olurdu: liste ucu reddedince ekran "getirilemedi" derdi ve bu yalan
              olurdu — istek başarısız olmadı, izin yok (`docs/frontend.md` § 3).
            */}
            {view === 'staff' ? <StaffListPage session={gate.session} /> : null}
            {/* `0032` D14, D15 — talepler. */}
            {view === 'leads' ? <LeadListPage /> : null}
            {view === 'lead-detail' && leadId !== undefined ? (
              <LeadDetailPage key={leadId} leadId={leadId} role={gate.session.role} />
            ) : null}
          </>
        ) : (
          <div className="admin-page">
            <EmptyState
              title={t('admin.noAccess.title')}
              description={t('admin.noAccess.body')}
              testId="admin-no-access"
            />
          </div>
        )}
      </main>
    </div>
  )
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

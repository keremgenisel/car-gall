import { useCallback, useEffect, useRef, useState, type ReactNode } from 'react'
import { useLocale } from '../../../app/localeContext'
import { ApiError } from '../../../shared/api/client'
import { fetchBranchList } from '../../../shared/api/dealershipAdmin'
import { fetchCurrentSession } from '../../../shared/api/identity'
import { anonymizeLead, fetchLead, type LeadDetail } from '../../../shared/api/leadsAdmin'
import { formatDateTime, formatMoney } from '../../../shared/i18n/format'
import { leaveIfSessionLost } from '../../../shared/lib/adminSession'
import { intlLocale } from '../../../shared/lib/locale'
import { adminPath, leadDetailPath, vehicleEditPath } from '../../../shared/lib/route'
import { EmptyState, ErrorState, Skeleton } from '../../../shared/ui'
import { Button } from '../../../shared/ui/Button'
import { Dialog } from '../../../shared/ui/Dialog'
import { leadTypeKey } from './leadTypeKey'
import './leads.css'

type Load =
  | { readonly kind: 'loading' }
  | { readonly kind: 'ready'; readonly lead: LeadDetail }
  | { readonly kind: 'missing' }
  | { readonly kind: 'error' }
  | { readonly kind: 'forbidden' }

/**
 * `0032` D15 — talep detayı: müşterinin adı, telefonu, e-postası ve mesajı; talebin tipi, durumu, tarihi, dili,
 * şubesi; izin ve aydınlatma metni kaydı; talep anındaki araç ve fiyat.
 *
 * <p>Telefon `tel:`, e-posta `mailto:`; ikisi de `dir="ltr"` ve `<bdi>` ile yalıtılır (RTL). Anonim talepte dört
 * kişisel alan yerine tek bir not basılır; bağlantı yok (R4).</p>
 *
 * <p>`0033` D13 — Yönetici silinmemiş talepte "Kişisel bilgileri sil" düğmesini görür; onay görünümü silinecekleri,
 * kalacakları ve geri alınamazlığı söyler (ad basılmaz). Sonuçtan sonra detay YERİNDE yeniden okunur: ekran
 * yükleniyor hâline düşmez, görünüm açıksa açık kalır. Aynı iletişimle bırakılmış talepler bağlantı olarak listelenir
 * (D6); eşleşme sunucudadır.</p>
 */
export function LeadDetailPage({
  leadId,
  role,
}: {
  readonly leadId: string
  readonly role: string
}) {
  const { locale, t } = useLocale()
  const [attempt, setAttempt] = useState(0)
  const key = `${locale}:${leadId}:${attempt}`
  const [result, setResult] = useState<{ readonly key: string; readonly value: Load } | null>(null)
  const [branches, setBranches] = useState<ReadonlyMap<string, string>>(new Map())
  // D20 — düğmenin görünürlüğü oturumun rol kodundan; silme ucunun `403`'ünden sonra `me` yeniden okunur.
  const [currentRole, setCurrentRole] = useState(role)
  const [confirming, setConfirming] = useState(false)
  const [submitting, setSubmitting] = useState(false)
  const [dialogNote, setDialogNote] = useState<'failed' | 'forbidden' | null>(null)
  const [pageNote, setPageNote] = useState<'already' | 'forbidden' | null>(null)
  // QA 2 BULGU-6 — görünüm istek sürerken kapandıysa (Chromium ikinci Esc'te `cancel` vermeden kapatır) hata sayfada
  // gösterilir; görünüm açıksa yalnız görünümde. Ref: sonuç geldiğinde görünümün GÜNCEL durumu okunur.
  const [pageFailed, setPageFailed] = useState(false)
  const dialogOpen = useRef(false)
  const inFlight = useRef(false)
  const title = useRef<HTMLHeadingElement>(null)
  const focusTitle = useRef(false)

  useEffect(() => {
    const controller = new AbortController()

    fetchLead(leadId, locale, controller.signal)
      .then((lead) => setResult({ key, value: { kind: 'ready', lead } }))
      .catch((cause: unknown) => {
        if (cause instanceof DOMException && cause.name === 'AbortError') {
          return
        }

        if (leaveIfSessionLost(cause)) {
          return
        }

        const status = cause instanceof ApiError ? cause.status : null
        setResult({
          key,
          value:
            status === 404
              ? { kind: 'missing' }
              : status === 403
                ? { kind: 'forbidden' }
                : { kind: 'error' },
        })
      })

    return () => controller.abort()
  }, [key, leadId, locale])

  useEffect(() => {
    const controller = new AbortController()

    fetchBranchList(locale, controller.signal)
      .then((list) => setBranches(new Map(list.map((branch) => [branch.branchId, branch.name]))))
      .catch((cause: unknown) => {
        if (cause instanceof DOMException && cause.name === 'AbortError') {
          return
        }

        if (leaveIfSessionLost(cause)) {
          return
        }

        // D7 — şube adı okunamazsa hücre "—"; talep basılır.
        setBranches(new Map())
      })

    return () => controller.abort()
  }, [locale])

  /**
   * D13 — detayı YERİNDE yeniden okur: sonuç aynı anahtara yazılır, ekran yükleniyor hâline düşmez (açık görünüm
   * kapanmaz). Detay `403` alırsa `admin-no-access` (`0032` D17), `404` "bulunamadı".
   */
  const reload = useCallback(async () => {
    try {
      const lead = await fetchLead(leadId, locale)
      setResult({ key, value: { kind: 'ready', lead } })
    } catch (cause: unknown) {
      if (leaveIfSessionLost(cause)) {
        return
      }

      const status = cause instanceof ApiError ? cause.status : null
      setResult({
        key,
        value:
          status === 404
            ? { kind: 'missing' }
            : status === 403
              ? { kind: 'forbidden' }
              : { kind: 'error' },
      })
    }
  }, [key, leadId, locale])

  const state: Load = result !== null && result.key === key ? result.value : { kind: 'loading' }

  // QA 2 BULGU-3 — istek sürerken Esc görünümü KAPATMAZ: tarayıcının iptal edilebilir `cancel` olayı yakalama
  // aşamasında durdurulur ("Vazgeç" de pasif). Sonuç ve hata görünümde kalır. Ortak `Dialog`'a seçenek eklenmedi:
  // vitrin girişine bayt eklerdi (ölçüldü: +48 B).
  useEffect(() => {
    if (!submitting) {
      return
    }

    function onCancel(event: Event) {
      if (
        event.target instanceof HTMLElement &&
        event.target.dataset['testid'] === 'lead-anonymize-dialog'
      ) {
        event.preventDefault()
      }
    }

    document.addEventListener('cancel', onCancel, true)
    return () => document.removeEventListener('cancel', onCancel, true)
  }, [submitting])

  // D13 — `204`'ten sonra odak sayfa başlığına: düğme kaybolduğu için açan öğeye dönülemez.
  useEffect(() => {
    if (result?.value.kind === 'ready' && focusTitle.current) {
      focusTitle.current = false
      title.current?.focus()
    }
  }, [result])

  async function confirm() {
    // AC-41 — çift tıklama tek istek: kilit eşzamanlı (state bir sonraki render'a kadar eski kalır).
    if (inFlight.current) {
      return
    }

    inFlight.current = true
    setSubmitting(true)
    setDialogNote(null)
    setPageFailed(false)

    try {
      await anonymizeLead(leadId, locale)
      focusTitle.current = true
      setConfirming(false)
      setPageNote(null)
      await reload()
    } catch (cause: unknown) {
      if (leaveIfSessionLost(cause)) {
        return
      }

      const status = cause instanceof ApiError ? cause.status : null
      const code = cause instanceof ApiError ? cause.errorCode : null

      if (status === 409) {
        setConfirming(false)
        setPageNote('already')
        await reload()
      } else if (status === 404) {
        setConfirming(false)
        await reload()
      } else if (status === 403 && code !== 'identity.no_session') {
        // AC-76 — görünüm kapanmaz, istek yinelenmez; detay ve `me` yeniden okunur.
        setDialogNote('forbidden')
        setPageNote('forbidden')
        await Promise.all([
          reload(),
          fetchCurrentSession(locale)
            .then((session) => setCurrentRole(session.role))
            .catch((sessionCause: unknown) => {
              if (leaveIfSessionLost(sessionCause)) {
                return
              }
            }),
        ])
      } else {
        // AC-44, AC-77 — ağ hatası, `5xx` ve köken reddi (`403 identity.no_session`, gezinme yok): görünüm açık.
        // BULGU-6 — görünüm o arada kapandıysa hata sayfada (tek uyarı: ikisi birden gösterilmez).
        if (dialogOpen.current) {
          setDialogNote('failed')
        } else {
          setPageFailed(true)
        }
      }
    } finally {
      inFlight.current = false
      setSubmitting(false)
    }
  }

  if (state.kind === 'forbidden') {
    return (
      <div className="admin-page">
        <EmptyState
          title={t('admin.noAccess.title')}
          description={t('admin.noAccess.body')}
          testId="admin-no-access"
        />
      </div>
    )
  }

  if (state.kind === 'missing') {
    return (
      <div className="admin-page">
        <EmptyState
          title={t('leads.detail.notFound.title')}
          description={t('leads.detail.notFound.body')}
          testId="lead-detail-missing"
          action={
            <a className="ui-button ui-button--secondary" href={adminPath('leads')}>
              {t('leads.detail.backToList')}
            </a>
          }
        />
      </div>
    )
  }

  if (state.kind === 'loading') {
    return (
      <div className="admin-page" data-testid="lead-detail-loading">
        <Skeleton shape="line" />
        <Skeleton shape="line" />
        <Skeleton shape="line" />
      </div>
    )
  }

  if (state.kind === 'error') {
    return (
      <div className="admin-page">
        <ErrorState
          testId="lead-detail-error"
          title={t('leads.detail.error.title')}
          description={t('leads.error.body')}
          retryLabel={t('leads.retry')}
          onRetry={() => setAttempt((value) => value + 1)}
        />
      </div>
    )
  }

  const { lead } = state
  const canAnonymize = currentRole === 'manager' && !lead.isAnonymized
  const fiyat = lead.vehicle.price
  const fiyatMetni =
    fiyat === null
      ? t('leads.none')
      : fiyat.onRequest
        ? t('vehicle.price.onRequest')
        : (formatMoney(fiyat, locale) ?? t('leads.none'))

  return (
    <div className="admin-page" data-testid="lead-detail">
      <h1 className="admin-page__title" ref={title} tabIndex={-1}>
        {t('leads.detail.title')}
      </h1>

      {pageNote !== null ? (
        <p
          className="lead-detail__note"
          role="status"
          data-testid={`lead-anonymize-note-${pageNote}`}
        >
          {t(pageNote === 'already' ? 'leads.anonymize.already' : 'leads.anonymize.forbidden')}
        </p>
      ) : null}

      {pageFailed ? (
        <p className="lead-detail__note" role="alert" data-testid="lead-anonymize-page-failed">
          {t('leads.anonymize.failed')}
        </p>
      ) : null}

      {canAnonymize ? (
        <div className="lead-detail__actions">
          <Button
            variant="secondary"
            data-testid="lead-anonymize"
            onClick={() => {
              setDialogNote(null)
              setPageFailed(false)
              dialogOpen.current = true
              setConfirming(true)
            }}
          >
            {t('leads.anonymize.button')}
          </Button>
        </div>
      ) : null}

      <section className="lead-detail__section" aria-labelledby="lead-contact">
        <h2 className="lead-detail__heading" id="lead-contact">
          {t('leads.detail.contact')}
        </h2>
        {lead.isAnonymized ? (
          <div data-testid="lead-anonymized">
            <p className="lead-detail__anonymized">{t('leads.detail.anonymized')}</p>
            {lead.anonymizedAt !== null ? (
              <p data-testid="lead-anonymized-at">
                {t('leads.anonymize.deletedOn', { date: formatDate(lead.anonymizedAt, locale) })}
              </p>
            ) : null}
          </div>
        ) : (
          <dl className="lead-detail__fields">
            <Satir ad={t('leads.detail.name')} testId="lead-name">
              <span dir="auto">{lead.contact.fullName ?? t('leads.none')}</span>
            </Satir>
            <Satir ad={t('leads.detail.phone')} testId="lead-phone">
              {lead.contact.phone === null ? (
                t('leads.none')
              ) : (
                <a href={`tel:${lead.contact.phone}`} dir="ltr">
                  <bdi>{lead.contact.phone}</bdi>
                </a>
              )}
            </Satir>
            <Satir ad={t('leads.detail.email')} testId="lead-email">
              {lead.contact.email === null ? (
                t('leads.none')
              ) : (
                <a href={`mailto:${lead.contact.email}`} dir="ltr">
                  <bdi>{lead.contact.email}</bdi>
                </a>
              )}
            </Satir>
            <Satir ad={t('leads.detail.message')} testId="lead-message">
              {lead.contact.message === null ? (
                t('leads.none')
              ) : (
                <span className="lead-detail__message" dir="auto">
                  {lead.contact.message}
                </span>
              )}
            </Satir>
          </dl>
        )}
      </section>

      <section className="lead-detail__section" aria-labelledby="lead-request">
        <h2 className="lead-detail__heading" id="lead-request">
          {t('leads.detail.request')}
        </h2>
        <dl className="lead-detail__fields">
          <Satir ad={t('leads.column.type')} testId="lead-type">
            {t(leadTypeKey(lead.type))}
          </Satir>
          <Satir ad={t('leads.column.status')} testId="lead-status">
            {t(`lead.status.${lead.status}`)}
          </Satir>
          <Satir ad={t('leads.column.date')} testId="lead-date">
            {formatDateTime(lead.capturedAt, locale)}
          </Satir>
          <Satir ad={t('leads.detail.locale')} testId="lead-locale">
            {t(`leads.locale.${lead.submittedLocale}`)}
          </Satir>
          <Satir ad={t('leads.column.branch')} testId="lead-branch">
            <span dir="auto">{branches.get(lead.branchId) ?? t('leads.none')}</span>
          </Satir>
          <Satir ad={t('leads.detail.consent')} testId="lead-consent">
            {lead.consentGiven ? t('leads.detail.consent.yes') : t('leads.detail.consent.no')}
          </Satir>
          <Satir ad={t('leads.detail.privacy')} testId="lead-privacy">
            {t(`leads.privacy.${lead.privacyNoticeStatus}`)}
          </Satir>
        </dl>
      </section>

      <section className="lead-detail__section" aria-labelledby="lead-vehicle">
        <h2 className="lead-detail__heading" id="lead-vehicle">
          {t('leads.column.vehicle')}
        </h2>
        <dl className="lead-detail__fields">
          <Satir ad={t('leads.detail.model')} testId="lead-model">
            {lead.vehicle.vehicleId === null ? (
              <span dir="auto">{lead.vehicle.modelName}</span>
            ) : (
              <a href={vehicleEditPath(lead.vehicle.vehicleId)} dir="auto">
                {lead.vehicle.modelName}
              </a>
            )}
          </Satir>
          <Satir ad={t('leads.detail.price')} testId="lead-price">
            {fiyatMetni}
          </Satir>
        </dl>
      </section>

      {lead.relatedLeads.length > 0 ? (
        <section
          className="lead-detail__section"
          aria-labelledby="lead-related"
          data-testid="lead-related"
        >
          <h2 className="lead-detail__heading" id="lead-related">
            {t('leads.related.title')}
          </h2>
          <ul className="lead-related">
            {lead.relatedLeads.map((related) => (
              <li key={related.id}>
                <a
                  className="lead-related__link"
                  href={leadDetailPath(related.id)}
                  data-testid={`lead-related-${related.id}`}
                >
                  <span>{formatDateTime(related.capturedAt, locale)}</span>
                  <span>{t(leadTypeKey(related.type))}</span>
                  <span dir="auto">{related.vehicleModelName}</span>
                </a>
              </li>
            ))}
          </ul>
        </section>
      ) : null}

      <Dialog
        open={confirming}
        // QA 2 BULGU-3 — her yerel kapanış durumu eşitler; istek sürerken Esc görünümü kapatamaz (`cancelable`),
        // "Vazgeç" de pasif. Sonuç ve hata görünümde kalır, düğme yeniden çalışır.
        onClose={() => {
          dialogOpen.current = false
          setConfirming(false)
        }}
        label={t('leads.anonymize.title')}
        className="lead-anonymize"
        testId="lead-anonymize-dialog"
      >
        <h2 className="lead-anonymize__title">{t('leads.anonymize.title')}</h2>
        <p className="lead-anonymize__subject">
          <span>{formatDateTime(lead.capturedAt, locale)}</span>
          <span dir="auto">{lead.vehicle.modelName}</span>
        </p>
        <p>{t('leads.anonymize.removed')}</p>
        <p>{t('leads.anonymize.kept')}</p>
        <p className="lead-anonymize__warning">{t('leads.anonymize.irreversible')}</p>
        {dialogNote !== null ? (
          <p role="alert" data-testid={`lead-anonymize-${dialogNote}`}>
            {t(dialogNote === 'failed' ? 'leads.anonymize.failed' : 'leads.anonymize.forbidden')}
          </p>
        ) : null}
        <div className="lead-anonymize__buttons">
          {/*
            İlk odak "Vazgeç": `showModal()` görünümdeki İLK odaklanabilir öğeye odaklanır (tarayıcı). `autoFocus`
            KULLANILMAZ: odağı Dialog açanı kaydetmeden önce taşır ve kapanınca odak açan düğmeye dönmezdi (ölçüldü).
          */}
          <Button
            variant="secondary"
            disabled={submitting}
            data-testid="lead-anonymize-cancel"
            onClick={() => setConfirming(false)}
          >
            {t('leads.anonymize.cancel')}
          </Button>
          <span className="lead-anonymize__danger">
            <Button
              disabled={submitting || currentRole !== 'manager'}
              data-testid="lead-anonymize-confirm"
              onClick={() => void confirm()}
            >
              {submitting ? t('leads.anonymize.submitting') : t('leads.anonymize.confirm')}
            </Button>
          </span>
        </div>
      </Dialog>
    </div>
  )
}

/** D13 — silme tarihi yalnız tarih, ekranın dilinde ve Latin rakamla (`intlLocale`). */
function formatDate(iso: string, locale: Parameters<typeof intlLocale>[0]): string {
  const value = new Date(iso)
  return Number.isNaN(value.getTime())
    ? ''
    : new Intl.DateTimeFormat(intlLocale(locale), { dateStyle: 'short' }).format(value)
}

function Satir({
  ad,
  testId,
  children,
}: {
  readonly ad: string
  readonly testId: string
  readonly children: ReactNode
}) {
  return (
    <div className="lead-detail__row" data-testid={testId}>
      <dt>{ad}</dt>
      <dd>{children}</dd>
    </div>
  )
}

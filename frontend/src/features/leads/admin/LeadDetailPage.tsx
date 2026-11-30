import { useEffect, useState, type ReactNode } from 'react'
import { useLocale } from '../../../app/localeContext'
import { ApiError } from '../../../shared/api/client'
import { fetchBranchList } from '../../../shared/api/dealershipAdmin'
import { fetchLead, type LeadDetail } from '../../../shared/api/leadsAdmin'
import { formatDateTime, formatMoney } from '../../../shared/i18n/format'
import { leaveIfSessionLost } from '../../../shared/lib/adminSession'
import { adminPath, vehicleEditPath } from '../../../shared/lib/route'
import { EmptyState, ErrorState, Skeleton } from '../../../shared/ui'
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
 */
export function LeadDetailPage({ leadId }: { readonly leadId: string }) {
  const { locale, t } = useLocale()
  const [attempt, setAttempt] = useState(0)
  const key = `${locale}:${leadId}:${attempt}`
  const [result, setResult] = useState<{ readonly key: string; readonly value: Load } | null>(null)
  const [branches, setBranches] = useState<ReadonlyMap<string, string>>(new Map())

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

  const state: Load = result !== null && result.key === key ? result.value : { kind: 'loading' }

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
  const fiyat = lead.vehicle.price
  const fiyatMetni =
    fiyat === null
      ? t('leads.none')
      : fiyat.onRequest
        ? t('vehicle.price.onRequest')
        : (formatMoney(fiyat, locale) ?? t('leads.none'))

  return (
    <div className="admin-page" data-testid="lead-detail">
      <h1 className="admin-page__title">{t('leads.detail.title')}</h1>

      <section className="lead-detail__section" aria-labelledby="lead-contact">
        <h2 className="lead-detail__heading" id="lead-contact">
          {t('leads.detail.contact')}
        </h2>
        {lead.isAnonymized ? (
          <p data-testid="lead-anonymized">{t('leads.detail.anonymized')}</p>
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
    </div>
  )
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

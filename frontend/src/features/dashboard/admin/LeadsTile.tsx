import type { ReactNode } from 'react'
import { useLocale } from '../../../app/localeContext'
import { formatDateTime } from '../../../shared/i18n/format'
import { intlLocale } from '../../../shared/lib/locale'
import { adminPath, leadDetailPath } from '../../../shared/lib/route'
import { ErrorState, Skeleton } from '../../../shared/ui'
import { loadNewsletterSummary, loadRecentLeads, RECENT_LEAD_LIMIT } from './leadsLoaders'
import { useTileData, type TileState } from './useTileData'
import { leadTypeKey } from '../../leads/admin/leadTypeKey'

/**
 * `0032` D16 — Pano'nun talep ve bülten kutusu: TEK kayıt, iki bağımsız parça. Her parçanın kendi `useTileData`'sı
 * ve dört durumu var; iki istek paralel gider (`0031` D18). Bir parçanın hatası öbürünü düşürmez. Bir parça
 * `403` alırsa yalnız o gizlenir; ikisi de `403` alırsa kutu hiç basılmaz.
 *
 * <p>Müşterinin ADI yok (SS2 (a)): Pano her girişte açılan ekran ve omuz üstünden okunur. Ad gizlenmez, hiç
 * gelmez; dar uç onu taşımıyor (D24).</p>
 */
export function LeadsTile() {
  const { locale, t } = useLocale()
  const [recent, retryRecent] = useTileData(loadRecentLeads)
  const [newsletter, retryNewsletter] = useTileData(loadNewsletterSummary)

  if (recent.kind === 'hidden' && newsletter.kind === 'hidden') {
    return null
  }

  const sayi = (deger: number) => new Intl.NumberFormat(intlLocale(locale)).format(deger)

  return (
    <section className="dashboard__tile" data-testid="dashboard-leads">
      <h2 className="dashboard__tile-title">{t('admin.dashboard.leads.title')}</h2>

      <TilePart
        testId="dashboard-leads-recent"
        title={t('admin.dashboard.leads.recent.title')}
        errorTitle={t('admin.dashboard.leads.recent.error')}
        state={recent}
        onRetry={retryRecent}
      >
        {(items) =>
          items.length === 0 ? (
            <p className="dashboard__empty" data-testid="dashboard-leads-recent-empty">
              {t('admin.dashboard.leads.recent.empty')}
            </p>
          ) : (
            <>
              <ul className="dashboard__rows">
                {items.slice(0, RECENT_LEAD_LIMIT).map((item) => (
                  <li key={item.id}>
                    <a
                      className="dashboard__row"
                      href={leadDetailPath(item.id)}
                      data-testid={`dashboard-lead-${item.id}`}
                    >
                      <span className="dashboard__row-name" dir="auto">
                        {item.vehicleModelName}
                      </span>
                      <span className="dashboard__row-meta">
                        <span>{t(leadTypeKey(item.type))}</span>
                        <span>{formatDateTime(item.capturedAt, locale)}</span>
                      </span>
                    </a>
                  </li>
                ))}
              </ul>
              <a className="dashboard__link" href={adminPath('leads')}>
                {t('admin.dashboard.leads.all')}
              </a>
            </>
          )
        }
      </TilePart>

      <TilePart
        testId="dashboard-leads-newsletter"
        title={t('admin.dashboard.leads.newsletter.title')}
        errorTitle={t('admin.dashboard.leads.newsletter.error')}
        state={newsletter}
        onRetry={retryNewsletter}
      >
        {(ozet) => (
          <dl className="dashboard__counts">
            <div className="dashboard__count" data-testid="dashboard-count-newsletter-active">
              <dt>{t('admin.dashboard.leads.newsletter.active')}</dt>
              <dd>{sayi(ozet.activeCount)}</dd>
            </div>
            <div className="dashboard__count" data-testid="dashboard-count-newsletter-pending">
              <dt>{t('admin.dashboard.leads.newsletter.pending')}</dt>
              <dd>{sayi(ozet.pendingCount)}</dd>
            </div>
          </dl>
        )}
      </TilePart>
    </section>
  )
}

/** Kutunun bir parçası: kendi iskeleti, kendi hatası ve "Yeniden dene"si; `403`'te basılmaz. */
function TilePart<T>({
  testId,
  title,
  errorTitle,
  state,
  onRetry,
  children,
}: {
  readonly testId: string
  readonly title: string
  readonly errorTitle: string
  readonly state: TileState<T>
  readonly onRetry: () => void
  readonly children: (data: T) => ReactNode
}) {
  const { t } = useLocale()

  if (state.kind === 'hidden') {
    return null
  }

  return (
    <div
      className="dashboard__part"
      data-testid={testId}
      data-state={state.kind}
      aria-busy={state.kind === 'loading'}
    >
      <h3 className="dashboard__part-title">{title}</h3>
      {state.kind === 'loading' ? (
        <div data-testid={`${testId}-loading`}>
          <Skeleton shape="line" />
          <Skeleton shape="line" />
        </div>
      ) : null}
      {state.kind === 'error' ? (
        <ErrorState
          testId={`${testId}-error`}
          title={errorTitle}
          description={t('admin.dashboard.error.body')}
          retryLabel={t('admin.dashboard.leads.retry')}
          onRetry={onRetry}
        />
      ) : null}
      {state.kind === 'ready' ? children(state.data) : null}
    </div>
  )
}

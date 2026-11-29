import { useLocale } from '../../../app/localeContext'
import type { AppLocale } from '../../../shared/lib/locale'
import { intlLocale } from '../../../shared/lib/locale'
import { formatDateTime } from '../../../shared/i18n/format'
import { adminPath, vehicleEditPath } from '../../../shared/lib/route'
import { codeKey } from '../../catalog/admin/vehicleFormState'
import { DashboardTile } from './DashboardTile'
import {
  loadDraftContent,
  loadRecentVehicles,
  loadVehicleCounts,
  RECENT_VEHICLE_LIMIT,
} from './loaders'
import { useTileData } from './useTileData'

function formatCount(value: number, locale: AppLocale): string {
  return new Intl.NumberFormat(intlLocale(locale)).format(value)
}

// -------------------------------------------------------------------- araç sayıları

export function VehicleCountsTile() {
  const { locale, t } = useLocale()
  const [state, retry] = useTileData(loadVehicleCounts)

  return (
    <DashboardTile
      testId="dashboard-vehicle-counts"
      title={t('admin.dashboard.vehicles.title')}
      errorTitle={t('admin.dashboard.vehicles.error')}
      state={state}
      onRetry={retry}
    >
      {(summary) =>
        summary.totalCount === 0 && summary.archivedCount === 0 ? (
          <div className="dashboard__empty" data-testid="dashboard-vehicle-counts-empty">
            <p>{t('admin.dashboard.vehicles.empty')}</p>
            <a className="dashboard__link" href={adminPath('vehicle-new')}>
              {t('admin.dashboard.vehicles.add')}
            </a>
          </div>
        ) : (
          <>
            <dl className="dashboard__counts">
              {(
                [
                  ['published', summary.statusCounts.published],
                  ['reserved', summary.statusCounts.reserved],
                  ['draft', summary.statusCounts.draft],
                  ['sold', summary.statusCounts.sold],
                  ['archived', summary.archivedCount],
                ] as const
              ).map(([status, count]) => (
                <div
                  className="dashboard__count"
                  key={status}
                  data-testid={`dashboard-count-${status}`}
                >
                  <dt>{t(codeKey('vehicle.status', status))}</dt>
                  <dd>{formatCount(count, locale)}</dd>
                </div>
              ))}
              <div className="dashboard__count" data-testid="dashboard-count-missing">
                <dt>{t('admin.dashboard.vehicles.missing')}</dt>
                <dd>{formatCount(summary.missingRequiredInfoCount, locale)}</dd>
              </div>
            </dl>
            <a className="dashboard__link" href={adminPath('vehicles')}>
              {t('admin.dashboard.vehicles.all')}
            </a>
          </>
        )
      }
    </DashboardTile>
  )
}

// -------------------------------------------------------------------- son araçlar

export function RecentVehiclesTile() {
  const { locale, t } = useLocale()
  const [state, retry] = useTileData(loadRecentVehicles)

  return (
    <DashboardTile
      testId="dashboard-recent-vehicles"
      title={t('admin.dashboard.recent.title')}
      errorTitle={t('admin.dashboard.recent.error')}
      state={state}
      onRetry={retry}
    >
      {(page) => {
        // AC-74 — sunucu arşivli bir kayıt dönse bile basılmaz; liste zaten `archived=false`.
        const rows = page.items
          .filter((item) => item.listingStatus.toLowerCase() !== 'archived')
          .slice(0, RECENT_VEHICLE_LIMIT)

        return rows.length === 0 ? (
          <p className="dashboard__empty" data-testid="dashboard-recent-vehicles-empty">
            {t('admin.dashboard.recent.empty')}
          </p>
        ) : (
          <>
            <ul className="dashboard__rows">
              {rows.map((item) => (
                <li key={item.vehicleId}>
                  <a
                    className="dashboard__row"
                    href={vehicleEditPath(item.vehicleId)}
                    data-testid={`dashboard-recent-${item.vehicleId}`}
                  >
                    <span className="dashboard__row-name" dir="auto">
                      {item.modelName}
                    </span>
                    <span className="dashboard__row-meta">
                      <span>{item.modelYear}</span>
                      <span>{t(codeKey('vehicle.status', item.listingStatus))}</span>
                      <span>{formatDateTime(item.updatedAt, locale)}</span>
                    </span>
                  </a>
                </li>
              ))}
            </ul>
            <a className="dashboard__link" href={adminPath('vehicles')}>
              {t('admin.dashboard.vehicles.all')}
            </a>
          </>
        )
      }}
    </DashboardTile>
  )
}

// -------------------------------------------------------------------- taslak içerik

export function DraftContentTile() {
  const { locale, t } = useLocale()
  const [state, retry] = useTileData(loadDraftContent)

  return (
    <DashboardTile
      testId="dashboard-draft-content"
      title={t('admin.dashboard.content.title')}
      errorTitle={t('admin.dashboard.content.error')}
      state={state}
      onRetry={retry}
    >
      {(counts) => (
        <>
          {counts.pages === 0 && counts.faq === 0 ? (
            <p className="dashboard__empty" data-testid="dashboard-draft-content-empty">
              {t('admin.dashboard.content.empty')}
            </p>
          ) : (
            <dl className="dashboard__counts">
              <div className="dashboard__count" data-testid="dashboard-count-draft-pages">
                <dt>{t('admin.dashboard.content.pages')}</dt>
                <dd>{formatCount(counts.pages, locale)}</dd>
              </div>
              <div className="dashboard__count" data-testid="dashboard-count-draft-faq">
                <dt>{t('admin.dashboard.content.faq')}</dt>
                <dd>{formatCount(counts.faq, locale)}</dd>
              </div>
            </dl>
          )}
          <a className="dashboard__link" href={adminPath('content')}>
            {t('admin.dashboard.content.all')}
          </a>
        </>
      )}
    </DashboardTile>
  )
}

import { configure } from '@testing-library/react'
// Testler panelin gördüğü birleşik kataloğu görür (ADR 0013). Vitrinin panel anahtarı kullanmadığını birim
// testi değil `check:locales` ölçer.
import '../shared/i18n/panel'

/**
 * `0034` D6 — vitest kurulumu. Ürün modülü (`panel.ts`) artık doğrudan `setupFiles` değil; bu dosya onu içe
 * aktarır ve Testing Library'yi yapılandırır.
 *
 * `asyncUtilTimeout` 3000 ms: varsayılan 1000 ms yük altında bir CI koşusunda (45868654020) 1026 ms ile aşıldı.
 * Bedel: gerçekten asılı kalan bir bekleme 2 saniye geç düşer.
 */
configure({ asyncUtilTimeout: 3000 })

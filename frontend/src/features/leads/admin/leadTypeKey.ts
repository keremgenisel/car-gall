/**
 * `0032` D18 — talep tipinin çeviri anahtarı. Tip etiketleri vitrin kataloğundan okunur (`lead.type.*`).
 * `trade_in` kodu tabloda var ama kabul edilmiyor; ham anahtar basılmasın diye etiketi PANEL kataloğunda,
 * `leads.type.trade_in` adıyla durur (AP-08: `lead.type.` önekiyle panelde dursaydı vitrin sınırı kapısı
 * `check:locales` vitrinin tembel bir anahtar okuduğunu söylüyordu, çünkü vitrin formu aynı öneki kuruyor).
 */
export function leadTypeKey(type: string): string {
  return type === 'trade_in' ? 'leads.type.trade_in' : `lead.type.${type}`
}

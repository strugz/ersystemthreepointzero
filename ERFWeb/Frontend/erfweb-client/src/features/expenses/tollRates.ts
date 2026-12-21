import type { TollRateOption } from './types';

const same = (a: string | null | undefined, b: string) => (a ?? '').trim().toLowerCase() === b.trim().toLowerCase();

/**
 * The toll matrix fare for a Toll leg on `date` (YYYY-MM-DD): a rate for the same expressway and the two gates in
 * either direction (the leg's own direction wins), the latest one in effect on that date. Null when none matches.
 * The employee may change the filled-in toll; nothing is checked against it.
 */
export function findTollRate(
  rates: readonly TollRateOption[],
  expressway: string | null | undefined,
  entry: string | null | undefined,
  exit: string | null | undefined,
  date: string,
): TollRateOption | null {
  if (!(expressway ?? '').trim() || !(entry ?? '').trim() || !(exit ?? '').trim()) return null;
  const inEffect = rates.filter((r) => same(expressway, r.expressway) && r.effectiveFrom <= date);
  const latest = (list: TollRateOption[]) => list.reduce<TollRateOption | null>((best, r) => (!best || r.effectiveFrom > best.effectiveFrom ? r : best), null);
  return (
    latest(inEffect.filter((r) => same(entry, r.entryGate) && same(exit, r.exitGate))) ??
    latest(inEffect.filter((r) => same(entry, r.exitGate) && same(exit, r.entryGate)))
  );
}

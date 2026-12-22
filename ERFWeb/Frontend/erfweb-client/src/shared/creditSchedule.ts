// Finance's weekly credit schedule as the API returns it (Domain CreditWeek): an ER fully approved before
// cutoffAt is credited on creditDate. Shared by the Finance page, the Dashboard and the report editor.

export interface CreditWeek {
  /** yyyy-MM-dd */
  creditDate: string;
  /** ISO timestamp with the business offset (+08:00). */
  cutoffAt: string;
  /** A holiday week: Finance moved this week's cutoff. */
  isOverride: boolean;
  note: string | null;
}

export type Weekday = 'Monday' | 'Tuesday' | 'Wednesday' | 'Thursday' | 'Friday';

export const WEEKDAYS: readonly Weekday[] = ['Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday'];

const dayDate = new Intl.DateTimeFormat('en-PH', { weekday: 'short', month: 'short', day: 'numeric' });
const dayDateTime = new Intl.DateTimeFormat('en-PH', {
  weekday: 'short',
  month: 'short',
  day: 'numeric',
  hour: 'numeric',
  minute: '2-digit',
  timeZone: 'Asia/Manila',
});

/** "2026-12-25" -> "Fri, Dec 25". */
export function creditDayText(isoDate: string): string {
  const [y, m, d] = isoDate.split('-').map(Number);
  return y && m && d ? dayDate.format(new Date(y, m - 1, d)) : isoDate;
}

/** The cutoff in Philippine time, "Wed, Dec 23, 12:00 PM", whatever the device's time zone. */
export function cutoffText(isoTimestamp: string): string {
  return dayDateTime.format(new Date(isoTimestamp));
}

/** The weekday name of a yyyy-MM-dd date. */
export function weekdayOf(isoDate: string): Weekday | null {
  const [y, m, d] = isoDate.split('-').map(Number);
  if (!y || !m || !d) return null;
  const day = new Date(y, m - 1, d).getDay();
  return day >= 1 && day <= 5 ? WEEKDAYS[day - 1] : null;
}

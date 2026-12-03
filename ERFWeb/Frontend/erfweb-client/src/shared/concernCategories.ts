/** What a Contact IMS concern is about (server Domain ConcernCategory); shared by the form and the Rules page routing. */
export type ConcernCategory = 'SignIn' | 'Error' | 'RatesAndRules' | 'ReportStuck' | 'Other';

/** Same labels as the server's SupportConcernRules.CategoryLabel, in the form's order. */
export const CONCERN_CATEGORIES: { value: ConcernCategory; title: string }[] = [
  { value: 'SignIn', title: 'Sign-in or account' },
  { value: 'Error', title: 'Error or problem' },
  { value: 'RatesAndRules', title: 'Rates and rules' },
  { value: 'ReportStuck', title: 'Report stuck' },
  { value: 'Other', title: 'Other' },
];

export const concernCategoryLabel = (c: ConcernCategory): string => CONCERN_CATEGORIES.find((x) => x.value === c)?.title ?? c;

import { createRouter, createWebHistory } from 'vue-router';
import type { RouteRecordRaw } from 'vue-router';
import { useSessionStore } from '@/app/stores/session';
import type { UserRole } from '@/features/auth/types';
import { entitlementReaderRoles } from '@/features/entitlements/access';

declare module 'vue-router' {
  interface RouteMeta {
    requiresAuth?: boolean;
    roles?: UserRole[];
  }
}

const routes: RouteRecordRaw[] = [
  {
    path: '/login',
    name: 'login',
    component: () => import('@/views/auth/LoginView.vue'),
  },
  {
    path: '/',
    name: 'home',
    component: () => import('@/views/HomeView.vue'),
    meta: { requiresAuth: true },
  },
  {
    path: '/reports',
    name: 'reports',
    component: () => import('@/views/reports/MyReportsView.vue'),
    meta: { requiresAuth: true },
  },
  {
    path: '/reports/new',
    name: 'report-new',
    component: () => import('@/views/reports/NewReportView.vue'),
    meta: { requiresAuth: true },
  },
  {
    path: '/reports/:id',
    name: 'report-edit',
    component: () => import('@/views/reports/ReportEditorView.vue'),
    meta: { requiresAuth: true },
  },
  {
    path: '/open/:id',
    name: 'report-open',
    component: () => import('@/views/reports/ReportOpenView.vue'),
    meta: { requiresAuth: true },
  },
  {
    path: '/reports/:id/pdf',
    name: 'report-pdf',
    component: () => import('@/views/reports/ReportPdfView.vue'),
    meta: { requiresAuth: true },
  },
  {
    path: '/summaries',
    name: 'expense-summary',
    component: () => import('@/views/reports/ExpenseSummaryView.vue'),
    meta: { requiresAuth: true },
  },
  {
    path: '/summaries/budgets',
    name: 'cost-center-budgets',
    component: () => import('@/views/reports/CostCenterBudgetView.vue'),
    meta: { requiresAuth: true, roles: ['SignatoryLevel1', 'SignatoryLevel2', 'Finance'] },
  },
  {
    path: '/summaries/meals',
    name: 'daily-meal-claims',
    component: () => import('@/views/reports/DailyMealClaimsView.vue'),
    meta: { requiresAuth: true, roles: ['Finance'] },
  },
  {
    path: '/approvals',
    name: 'approvals',
    component: () => import('@/views/approvals/ApprovalInboxView.vue'),
    meta: { requiresAuth: true, roles: ['SignatoryLevel1', 'SignatoryLevel2'] },
  },
  {
    path: '/more',
    name: 'more',
    component: () => import('@/views/MoreView.vue'),
    meta: { requiresAuth: true },
  },
  {
    path: '/help',
    name: 'help',
    component: () => import('@/views/HelpView.vue'),
    meta: { requiresAuth: true },
  },
  {
    path: '/concerns',
    name: 'concerns',
    component: () => import('@/views/support/ConcernsView.vue'),
    meta: { requiresAuth: true },
  },
  {
    path: '/account/password',
    name: 'change-password',
    component: () => import('@/views/auth/ChangePasswordView.vue'),
    meta: { requiresAuth: true },
  },
  {
    path: '/delegations',
    name: 'delegations',
    component: () => import('@/views/delegations/DelegationsView.vue'),
    meta: { requiresAuth: true, roles: ['SignatoryLevel1', 'SignatoryLevel2'] },
  },
  {
    path: '/review/:id',
    name: 'report-review',
    component: () => import('@/views/approvals/ReportReviewView.vue'),
    meta: { requiresAuth: true, roles: ['SignatoryLevel1', 'SignatoryLevel2', 'Finance', 'ExpenseVerifier'] },
  },
  {
    path: '/verifications',
    name: 'verifications',
    component: () => import('@/views/verification/VerificationQueueView.vue'),
    meta: { requiresAuth: true, roles: ['ExpenseVerifier'] },
  },
  {
    path: '/finance',
    name: 'finance-queue',
    component: () => import('@/views/finance/FinanceQueueView.vue'),
    meta: { requiresAuth: true, roles: ['Finance'] },
  },
  {
    path: '/credit-schedule',
    name: 'credit-schedule',
    component: () => import('@/views/finance/CreditScheduleView.vue'),
    meta: { requiresAuth: true, roles: ['Finance'] },
  },
  {
    path: '/signatures',
    name: 'signature-approvals',
    component: () => import('@/views/finance/SignatureApprovalsView.vue'),
    meta: { requiresAuth: true, roles: ['Finance'] },
  },
  {
    path: '/admin/users',
    name: 'admin-users',
    component: () => import('@/views/admin/UsersView.vue'),
    meta: { requiresAuth: true, roles: ['SystemAdministrator'] },
  },
  {
    path: '/admin/users/new',
    name: 'admin-user-new',
    component: () => import('@/views/admin/UserCreateView.vue'),
    meta: { requiresAuth: true, roles: ['SystemAdministrator'] },
  },
  {
    path: '/admin/users/:id',
    name: 'admin-user',
    component: () => import('@/views/admin/UserDetailView.vue'),
    meta: { requiresAuth: true, roles: ['SystemAdministrator'] },
  },
  {
    path: '/admin/master-data',
    name: 'admin-master-data',
    component: () => import('@/views/admin/MasterDataView.vue'),
    meta: { requiresAuth: true, roles: ['SystemAdministrator'] },
  },
  {
    path: '/admin/settings',
    name: 'admin-settings',
    component: () => import('@/views/admin/SettingsView.vue'),
    meta: { requiresAuth: true, roles: ['SystemAdministrator'] },
  },
  {
    path: '/admin/r47-designer',
    name: 'admin-r47-designer',
    component: () => import('@/views/admin/R47DesignerView.vue'),
    meta: { requiresAuth: true, roles: ['SystemAdministrator'] },
  },
  {
    path: '/admin/audit',
    name: 'admin-audit',
    component: () => import('@/views/admin/AuditView.vue'),
    meta: { requiresAuth: true, roles: ['SystemAdministrator', 'Finance'] },
  },
  {
    path: '/scope',
    name: 'scope',
    component: () => import('@/views/entitlements/ScopeView.vue'),
    meta: { requiresAuth: true, roles: entitlementReaderRoles },
  },
  {
    path: '/rates',
    name: 'rate-profiles',
    component: () => import('@/views/entitlements/RateProfilesView.vue'),
    meta: { requiresAuth: true, roles: entitlementReaderRoles },
  },
  {
    path: '/rates/:id',
    name: 'rate-profile',
    component: () => import('@/views/entitlements/RateProfileDetailView.vue'),
    meta: { requiresAuth: true, roles: entitlementReaderRoles },
  },
  {
    path: '/random-quotes',
    name: 'random-quotes',
    // Public: no sign-in needed.
    component: () => import('@/views/HealthyLivingView.vue'),
  },
  // The page's first address (PR #36); kept so links already shared still work.
  { path: '/healthy-living', redirect: { name: 'random-quotes' } },
  {
    path: '/forbidden',
    name: 'forbidden',
    component: () => import('@/views/ForbiddenView.vue'),
  },
  { path: '/:pathMatch(.*)*', redirect: '/' },
];

const router = createRouter({
  history: createWebHistory(),
  routes,
});

router.beforeEach(async (to) => {
  const session = useSessionStore();
  await session.initialize();

  if (to.meta.requiresAuth && !session.isAuthenticated) {
    return { name: 'login', query: { redirect: to.fullPath } };
  }

  if (to.name === 'login' && session.isAuthenticated) {
    return { name: 'home' };
  }

  // An administrator-set password must be replaced first; the API refuses everything else until then.
  if (session.user?.mustChangePassword && to.name !== 'change-password') {
    return { name: 'change-password', query: { redirect: to.fullPath } };
  }

  if (to.meta.roles && !to.meta.roles.some((role) => session.hasRole(role))) {
    return { name: 'forbidden' };
  }

  return true;
});

export default router;

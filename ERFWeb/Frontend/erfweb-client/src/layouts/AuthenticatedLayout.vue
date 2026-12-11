<script setup lang="ts">
import { computed, ref, toValue } from 'vue';
import { useRoute } from 'vue-router';
import type { RouteLocationRaw } from 'vue-router';
import { useLayoutMode } from '@/shared/composables/useLayoutMode';
import { useSessionStore } from '@/app/stores/session';
import { useThemeStore } from '@/app/stores/theme';
import DailyQuoteDialog from '@/features/wellness/components/DailyQuoteDialog.vue';
import WhatsNewDialog from '@/features/whats-new/components/WhatsNewDialog.vue';
import { useWhatsNew } from '@/features/whats-new/useWhatsNew';
import AppErsMark from '@/shared/ui/AppErsMark.vue';
import AppMovedNotice from '@/shared/ui/AppMovedNotice.vue';
import AppSnackbar from '@/shared/ui/AppSnackbar.vue';
import { appVersionLabel } from '@/shared/appVersion';
import { isTestMode } from '@/shared/appMode';
import { formatDate } from '@/shared/format';
import { useSnackbar } from '@/shared/composables/useSnackbar';
import { expensesApi } from '@/features/expenses/api';
import { reportStatusLabel, reportTypeLabel } from '@/features/expenses/labels';
import ContactImsHost from '@/features/support/components/ContactImsHost.vue';
import { capturePage } from '@/features/support/screenshots';
import type { ConcernReportOption } from '@/features/support/types';
import { useContactIms } from '@/features/support/useContactIms';
import { useSupportOptions } from '@/features/support/useSupportOptions';
import { themeOptions, useAppNavigation } from './useAppNavigation';

/**
 * Application shell.
 *  - Desktop (>= 960px): a left navigation pane the user opens or closes: a 72px icon rail
 *    (closed) or a 248px pane with labels (open). The choice is remembered in this browser.
 *    64px white header with a breadcrumb.
 *  - Phone and tablet (`compact`, useLayoutMode): no rail; a 56px header with a back button, and a bottom
 *    bar — either the page's own sticky actions (#bottom slot) or the global bottom navigation. Tablets
 *    get their own content width below.
 */
export interface Crumb {
  title: string;
  to?: RouteLocationRaw;
  mono?: boolean;
}

const props = withDefaults(
  defineProps<{
    crumbs?: Crumb[];
    /** Where the phone back button goes; defaults to the previous crumb. */
    back?: RouteLocationRaw;
    /** Narrow content column (forms) instead of the full-width page grid. */
    narrow?: boolean;
  }>(),
  { crumbs: () => [], back: undefined, narrow: false },
);

const session = useSessionStore();
const theme = useThemeStore();
const route = useRoute();
const { compact } = useLayoutMode();

const { nav, navGroups, roleSummary, initials, logout } = useAppNavigation();

// What's new after a version change; not while a password change is forced. The quote of the day waits for it.
const whatsNew = session.user && !session.user.mustChangePassword ? useWhatsNew(session.user.userId, session.user.roles) : null;
const whatsNewOpen = computed(() => whatsNew?.open.value ?? false);

// Report a problem: capture the page as the user sees it, then open the Contact IMS form with it attached.
const snack = useSnackbar();
const { options: supportOptions } = useSupportOptions();
const contact = useContactIms();
const capturing = ref(false);

async function reportProblem() {
  if (capturing.value) return;
  capturing.value = true;
  let shot: Blob | null = null;
  try {
    shot = await capturePage();
  } catch {
    snack.info('The page could not be captured. Add a screenshot with Add image instead.');
  } finally {
    capturing.value = false;
  }
  contact.openContact({ page: route.fullPath, screenshots: shot ? [shot] : [] });
}

/** The sender's own reports for the form's Report picker (the latest 50). */
async function loadMyReports(): Promise<ConcernReportOption[]> {
  const list = await expensesApi.list({ page: 1, pageSize: 50 });
  return list.items.map((r) => ({
    id: r.id,
    title: r.referenceNo ?? `Draft ${reportTypeLabel[r.reportType]}`,
    subtitle: [reportStatusLabel[r.status], r.dateFrom ? `${formatDate(r.dateFrom)} to ${formatDate(r.dateTo)}` : null, r.purpose]
      .filter(Boolean)
      .join(' · '),
  }));
}

const entitlementRouteNames = new Set(['scope', 'rate-profiles', 'rate-profile', 'approvals', 'delegations', 'report-review', 'finance-queue', 'verifications', 'cost-center-budgets', 'daily-meal-claims', 'random-quotes', 'more', 'change-password', 'concerns']);


// Open/closed navigation pane: a per-browser convenience, so storage failures just fall back to closed.
const NAV_KEY = 'erfweb.nav.expanded';
function readExpanded(): boolean {
  try {
    return localStorage.getItem(NAV_KEY) === '1';
  } catch {
    return false;
  }
}
const expanded = ref(readExpanded());
function toggleNav() {
  expanded.value = !expanded.value;
  try {
    localStorage.setItem(NAV_KEY, expanded.value ? '1' : '0');
  } catch {
    // Storage blocked (private window): the toggle still works for this page view.
  }
}
// More lights up for the pages it lists, never for one that has its own bottom-bar tab (Approvals, when the
// main nav carries it); a report review belongs to Approvals.
const moreRouteActive = computed(() => {
  const name = String(route.name ?? '');
  const mainNames = new Set(toValue(nav).map((i) => (i.to as { name?: string }).name));
  if (mainNames.has(name === 'report-review' ? 'approvals' : name)) return false;
  return name.startsWith('admin-') || entitlementRouteNames.has(name);
});

// Pages listed on the phone More page; on a phone they have no other way back, so Back returns to More.
const moreSectionNames = computed(
  () => new Set(['change-password', ...navGroups.value.flatMap((g) => g.items.map((i) => (i.to as { name?: string }).name ?? ''))]),
);

const backTarget = computed<RouteLocationRaw | undefined>(() => {
  if (props.back) return props.back;
  const prev = props.crumbs.length > 1 ? props.crumbs[props.crumbs.length - 2] : undefined;
  if (prev?.to) return prev.to;
  return moreSectionNames.value.has(String(route.name ?? '')) ? { name: 'more' } : undefined;
});

const lastCrumb = computed(() => props.crumbs[props.crumbs.length - 1]);

</script>

<template>
  <!-- Navigation pane: tablet and desktop. Closed = icon rail, open = icons with labels. -->
  <v-navigation-drawer
    v-if="!compact"
    permanent
    :rail="!expanded"
    rail-width="72"
    width="248"
    class="rail"
    :class="{ 'rail--open': expanded }"
    theme="erDark"
  >
    <div class="rail__inner">
      <div class="rail__top">
        <router-link :to="{ name: 'home' }" class="rail__logo press" aria-label="ERFWeb home">
          <AppErsMark :size="40" inverse />
        </router-link>
        <span v-if="expanded" class="rail__brand">ERFWeb</span>
      </div>

      <v-tooltip :text="expanded ? 'Close navigation' : 'Open navigation'" location="end" open-delay="300" :disabled="expanded">
        <template #activator="{ props: tip }">
          <button
            v-bind="tip"
            type="button"
            class="rail__btn rail__toggle press"
            :aria-label="expanded ? 'Close navigation' : 'Open navigation'"
            :aria-expanded="expanded"
            @click="toggleNav"
          >
            <v-icon :icon="expanded ? 'mdi-menu-open' : 'mdi-menu'" size="22" />
            <span v-if="expanded" class="rail__label">Close menu</span>
          </button>
        </template>
      </v-tooltip>

      <nav class="rail__nav" aria-label="Main">
        <v-tooltip v-for="item in nav" :key="item.title" :text="item.title" location="end" open-delay="300" :disabled="expanded">
          <template #activator="{ props: tip }">
            <router-link v-bind="tip" :to="item.to" custom>
              <template #default="{ navigate, isActive, isExactActive, href }">
                <a
                  :href="href"
                  class="rail__btn press"
                  :class="{ 'rail__btn--on': item.exact ? isExactActive : isActive }"
                  :aria-label="item.title"
                  @click.prevent="navigate()"
                >
                  <v-icon :icon="item.icon" size="22" />
                  <span v-if="expanded" class="rail__label">{{ item.title }}</span>
                </a>
              </template>
            </router-link>
          </template>
        </v-tooltip>

        <template v-for="group in navGroups" :key="group.label">
          <div v-if="expanded" class="rail__group">{{ group.label }}</div>
          <div v-else class="rail__sep" role="separator" :aria-label="group.label" />
          <v-tooltip v-for="item in group.items" :key="item.title" :text="item.title" location="end" open-delay="300" :disabled="expanded">
            <template #activator="{ props: tip }">
              <router-link v-bind="tip" :to="item.to" custom>
                <template #default="{ navigate, isActive, isExactActive, href }">
                  <a
                    :href="href"
                    class="rail__btn press"
                    :class="{ 'rail__btn--on': item.exact ? isExactActive : isActive }"
                    :aria-label="item.title"
                    @click.prevent="navigate()"
                  >
                    <v-icon :icon="item.icon" size="22" />
                    <span v-if="expanded" class="rail__label">{{ item.title }}</span>
                  </a>
                </template>
              </router-link>
            </template>
          </v-tooltip>
        </template>
      </nav>

      <v-menu location="end bottom" :offset="8" :theme="theme.isDark ? 'erDark' : 'erLight'">
        <template #activator="{ props: menu }">
          <button v-bind="menu" class="rail__account press" type="button" :aria-label="`Account: ${session.user?.fullName ?? ''}`">
            <span class="rail__avatar">{{ initials }}</span>
            <span v-if="expanded" class="rail__who">
              <span class="rail__who-name">{{ session.user?.fullName }}</span>
              <span class="rail__who-roles">{{ roleSummary }}</span>
            </span>
          </button>
        </template>
        <v-card min-width="240" class="pa-1">
          <v-list density="compact" class="py-0">
            <v-list-item :title="session.user?.fullName" :subtitle="roleSummary" />
            <v-divider class="my-1" />
            <div class="theme-pick" role="radiogroup" aria-label="Appearance">
              <span class="lbl theme-pick__lbl">Appearance</span>
              <div class="theme-pick__seg">
                <button
                  v-for="o in themeOptions"
                  :key="o.value"
                  type="button"
                  role="radio"
                  class="theme-pick__opt press"
                  :class="{ 'theme-pick__opt--on': theme.preference === o.value }"
                  :aria-checked="theme.preference === o.value"
                  @click="theme.setPreference(o.value)"
                >
                  <v-icon :icon="o.icon" size="16" />
                  <span>{{ o.label }}</span>
                </button>
              </div>
            </div>
            <v-divider class="my-1" />
            <v-list-item prepend-icon="mdi-lock-reset" title="Change password" :to="{ name: 'change-password' }" />
            <v-list-item prepend-icon="mdi-logout" title="Sign out" @click="logout" />
          </v-list>
        </v-card>
      </v-menu>
    </div>
  </v-navigation-drawer>

  <!-- Header -->
  <v-app-bar flat color="surface" :height="compact ? 56 : 64" class="shell-header">
    <template v-if="compact">
      <v-btn
        v-if="backTarget"
        class="press"
        icon="mdi-chevron-left"
        variant="text"
        :to="backTarget"
        aria-label="Back"
      />
      <div v-else class="rail__logo rail__logo--sm ml-3" aria-hidden="true"><AppErsMark :size="32" :inverse="theme.isDark" /></div>
      <div class="shell-header__title">
        <slot name="title-mobile">
          <div class="text-body-1 font-weight-medium text-truncate" :class="{ mono: lastCrumb?.mono }">
            {{ lastCrumb?.title ?? 'ERFWeb' }}
          </div>
        </slot>
      </div>
      <v-spacer />
      <v-btn
        v-if="supportOptions?.enabled"
        class="press"
        icon="mdi-message-alert-outline"
        variant="text"
        size="small"
        aria-label="Report a problem"
        :loading="capturing"
        @click="reportProblem"
      />
      <slot name="actions-mobile" />
    </template>

    <template v-else>
      <nav class="crumbs ml-8" aria-label="Breadcrumb">
        <template v-for="(c, i) in crumbs" :key="i">
          <router-link v-if="c.to && i < crumbs.length - 1" :to="c.to" class="crumbs__link">{{ c.title }}</router-link>
          <span v-else class="crumbs__current" :class="{ mono: c.mono }">{{ c.title }}</span>
          <v-icon v-if="i < crumbs.length - 1" icon="mdi-chevron-right" size="14" class="crumbs__sep" />
        </template>
      </nav>
      <v-spacer />
      <v-chip v-if="isTestMode" size="small" label color="error" variant="flat" class="mr-3">TEST</v-chip>
      <span v-if="session.user" class="text-body-2 text-medium-emphasis mr-3 d-none d-md-inline">
        {{ session.user.fullName }}
      </span>
      <v-tooltip v-if="supportOptions?.enabled" text="Report a problem to IMS (captures this page)" location="bottom" open-delay="300">
        <template #activator="{ props: tip }">
          <v-btn
            v-bind="tip"
            class="press mr-2"
            icon="mdi-message-alert-outline"
            variant="text"
            size="small"
            aria-label="Report a problem"
            :loading="capturing"
            @click="reportProblem"
          />
        </template>
      </v-tooltip>
      <v-tooltip :text="theme.isDark ? 'Switch to light mode' : 'Switch to dark mode'" location="bottom" open-delay="300">
        <template #activator="{ props: tip }">
          <button
            v-bind="tip"
            type="button"
            class="theme-btn press mr-3"
            :aria-label="theme.isDark ? 'Switch to light mode' : 'Switch to dark mode'"
            @click="theme.toggle()"
          >
            <v-icon :icon="theme.isDark ? 'mdi-white-balance-sunny' : 'mdi-weather-night'" size="20" />
          </button>
        </template>
      </v-tooltip>
      <div class="d-flex align-center ga-2 mr-8">
        <slot name="actions" />
      </div>
    </template>
  </v-app-bar>

  <v-main>
    <div class="page page-enter" :class="{ 'page--narrow': narrow }">
      <AppMovedNotice />
      <slot />
      <p class="app-version">{{ appVersionLabel }}</p>
    </div>
  </v-main>

  <!-- Phone bottom: page actions when provided, otherwise global navigation -->
  <v-footer v-if="compact && $slots.bottom" app class="bottom-bar" color="surface">
    <slot name="bottom" />
  </v-footer>
  <v-bottom-navigation v-else-if="compact" grow color="primary" bg-color="surface" class="bottom-nav" :elevation="0">
    <v-btn v-for="item in nav" :key="item.title" :to="item.to" :exact="item.exact" :aria-label="item.title" class="press bottom-nav__btn">
      <span v-if="item.primary" class="bottom-nav__new"><v-icon :icon="item.icon" size="20" /></span>
      <v-icon v-else :icon="item.icon" />
      <span class="bottom-nav__label">{{ item.short ?? item.title }}</span>
    </v-btn>
    <!-- Phones have no rail or avatar menu: account, the other sections, appearance and sign-out are on the More page. -->
    <v-btn :to="{ name: 'more' }" class="press bottom-nav__btn" :active="moreRouteActive" aria-label="More">
      <v-icon icon="mdi-dots-horizontal" />
      <span class="bottom-nav__label">More</span>
    </v-btn>
  </v-bottom-navigation>

  <AppSnackbar />
  <ContactImsHost :load-reports="loadMyReports" />
  <WhatsNewDialog v-if="whatsNew" :open="whatsNewOpen" :slides="whatsNew.slides.value" @done="whatsNew.finish()" />
  <!-- First signed-in page of the day; not while a password change is forced or on the page that already shows it. -->
  <DailyQuoteDialog
    v-if="session.user && !session.user.mustChangePassword && !whatsNewOpen && route.name !== 'random-quotes'"
    :user-id="session.user.userId"
  />
</template>

<style scoped>
/* The rail is a navy brand surface in both themes (rendered with the dark Vuetify theme so icons,
   tooltips and ripples read on it); --rail-* tokens keep it a touch brighter in light mode. */
.rail {
  background: linear-gradient(180deg, var(--rail-1), var(--rail-2)) !important;
  border-right: 1px solid var(--brand-line) !important;
  color: var(--on-brand);
}
.rail__inner {
  height: 100%;
  display: flex;
  flex-direction: column;
  align-items: center;
  padding: 16px 0;
  gap: 8px;
}
.rail__top {
  display: flex;
  align-items: center;
  gap: 12px;
  margin-bottom: 8px;
}
.rail__brand {
  font-weight: 600;
  font-size: 16px;
  letter-spacing: -0.01em;
  color: var(--on-brand);
  white-space: nowrap;
}
.rail__brand::after {
  content: '';
  display: block;
  width: 18px;
  height: 2px;
  margin-top: 3px;
  border-radius: 2px;
  background: var(--brand-accent);
}
.rail__logo {
  flex: none;
  width: 40px;
  height: 40px;
  /* Matches the mark's own corner (rx 15 of 64) so the shadow and focus ring follow the tile. */
  border-radius: 23%;
  box-shadow: 0 2px 8px rgba(0, 0, 0, 0.25);
  display: flex;
  align-items: center;
  justify-content: center;
  text-decoration: none;
}
.rail__logo--sm {
  width: 32px;
  height: 32px;
  box-shadow: none;
  margin-bottom: 0;
}
.rail__nav {
  display: flex;
  flex-direction: column;
  gap: 6px;
  flex: 1;
}
.rail__sep {
  width: 28px;
  height: 1px;
  margin: 6px auto;
  background: var(--brand-line);
}
.rail__btn {
  position: relative;
  width: 44px;
  height: 44px;
  border-radius: 10px;
  display: flex;
  align-items: center;
  justify-content: center;
  gap: 12px;
  flex: none;
  border: 0;
  background: none;
  cursor: pointer;
  font: inherit;
  color: var(--on-brand-2);
  text-decoration: none;
  transition: background-color 120ms ease, color 120ms ease, transform var(--dur-press) var(--ease-out);
}
.rail__btn--on {
  background: rgba(255, 255, 255, 0.12);
  color: var(--on-brand);
}
/* Brass marker on the active entry (inside the button, since the drawer clips overflow). */
.rail__btn--on::before {
  content: '';
  position: absolute;
  left: 0;
  top: 12px;
  bottom: 12px;
  width: 3px;
  border-radius: 0 3px 3px 0;
  background: var(--brand-accent);
}
@media (hover: hover) and (pointer: fine) {
  .rail__btn:hover {
    color: var(--on-brand);
    background: rgba(255, 255, 255, 0.07);
  }
  .rail__btn--on:hover {
    background: rgba(255, 255, 255, 0.12);
  }
}
.rail__btn:focus-visible,
.rail__logo:focus-visible {
  outline: 2px solid var(--brand-accent);
  outline-offset: 2px;
}
.rail__toggle {
  margin-bottom: 4px;
}
.rail__account {
  display: flex;
  align-items: center;
  gap: 10px;
  border: 0;
  background: none;
  padding: 0;
  font: inherit;
  color: var(--on-brand);
  text-align: left;
  border-radius: 10px;
  cursor: pointer;
}
.rail__account:focus-visible {
  outline: 2px solid var(--brand-accent);
  outline-offset: 2px;
}
.rail__avatar {
  flex: none;
  width: 36px;
  height: 36px;
  border-radius: 50%;
  background: linear-gradient(135deg, #f0cd85, #c79236);
  color: #2a1d05;
  font-size: 12px;
  font-weight: 600;
  display: flex;
  align-items: center;
  justify-content: center;
  box-shadow: 0 0 0 2px rgba(255, 255, 255, 0.12);
}
.rail__label {
  flex: 1;
  min-width: 0;
  text-align: left;
  font-size: 14px;
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
}
.rail__group {
  margin: 12px 12px 2px;
  font-size: 11px;
  letter-spacing: 0.06em;
  text-transform: uppercase;
  color: rgba(255, 255, 255, 0.42);
  white-space: nowrap;
}
.rail__who {
  display: flex;
  flex-direction: column;
  min-width: 0;
}
.rail__who-name {
  font-size: 13px;
  font-weight: 500;
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
}
.rail__who-roles {
  font-size: 11px;
  color: var(--on-brand-2);
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
}

/* Open pane: rows span the width, icon then label. */
.rail--open .rail__inner {
  align-items: stretch;
  padding: 16px 12px;
}
.rail--open .rail__top {
  padding: 0 2px;
}
.rail--open .rail__btn {
  width: 100%;
  justify-content: flex-start;
  padding: 0 10px;
}
.rail--open .rail__account {
  padding: 4px;
}

.shell-header {
  border-bottom: 1px solid var(--line) !important;
  /* Frosted header: content scrolls under it instead of being cut by a solid bar. */
  background: color-mix(in srgb, rgb(var(--v-theme-surface)) 78%, transparent) !important;
  backdrop-filter: saturate(1.6) blur(14px);
  -webkit-backdrop-filter: saturate(1.6) blur(14px);
}
.theme-btn {
  width: 38px;
  height: 38px;
  border-radius: 10px;
  border: 1px solid var(--line);
  background: var(--card);
  color: var(--ink-2);
  display: inline-flex;
  align-items: center;
  justify-content: center;
  cursor: pointer;
  transition: color 120ms ease, border-color 120ms ease, transform var(--dur-press) var(--ease-out);
}
@media (hover: hover) and (pointer: fine) {
  .theme-btn:hover {
    color: var(--ink);
    border-color: var(--line-2);
  }
}
.theme-btn:focus-visible {
  outline: 2px solid var(--navy);
  outline-offset: 2px;
}
.theme-pick {
  padding: 6px 12px 8px;
}
.theme-pick__lbl {
  display: block;
  margin-bottom: 6px;
}
.theme-pick__seg {
  display: grid;
  grid-template-columns: repeat(3, 1fr);
  gap: 2px;
  padding: 3px;
  border-radius: 10px;
  background: var(--line);
}
.theme-pick__opt {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 5px;
  height: 30px;
  border: 0;
  border-radius: 8px;
  background: none;
  font: inherit;
  font-size: 12px;
  color: var(--ink-2);
  cursor: pointer;
  transition: background-color 120ms ease, color 120ms ease, transform var(--dur-press) var(--ease-out);
}
.theme-pick__opt--on {
  background: var(--card);
  color: var(--ink);
  font-weight: 500;
  box-shadow: var(--shadow-1);
}
.theme-pick__opt:focus-visible {
  outline: 2px solid var(--navy);
  outline-offset: 1px;
}
.shell-header__title {
  min-width: 0;
  margin-left: 4px;
}
.crumbs {
  display: flex;
  align-items: center;
  gap: 8px;
  font-size: 13px;
  color: var(--ink-3);
  min-width: 0;
}
.crumbs__link {
  color: var(--ink-3);
  text-decoration: none;
}
.crumbs__link:hover {
  color: var(--ink);
}
.crumbs__current {
  color: var(--ink);
  font-weight: 600;
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
}
.crumbs__sep {
  color: var(--line-2);
}

.page {
  padding: 28px 40px 40px;
  max-width: 1600px;
}
.page--narrow {
  max-width: 940px;
}
@media (max-width: 959.98px) {
  .page {
    padding: 22px 24px 32px;
  }
}
@media (max-width: 599.98px) {
  .page {
    padding: 16px 16px 24px;
  }
}
/* Tablet in the phone layout: a centred column, so rows and forms do not stretch across a wide screen. */
@media (min-width: 600px) and (max-width: 959.98px) {
  .page {
    max-width: 760px;
    margin-inline: auto;
  }
}

.bottom-bar {
  border-top: 1px solid var(--line) !important;
  padding: 12px 16px calc(12px + env(safe-area-inset-bottom)) !important;
  gap: 10px;
}
.bottom-bar :deep(.v-btn) {
  flex: 1;
  height: 48px;
  font-size: 15px;
}
.bottom-nav {
  border-top: 1px solid var(--line) !important;
}
/* Vuetify gives each item min-width 80px, so five items overflowed 360px and clipped the end labels. */
.bottom-nav__btn {
  min-width: 0 !important;
  flex: 1 1 0 !important;
  padding: 0 2px !important;
}
.bottom-nav__label {
  margin-top: 2px;
  font-size: 11px;
  line-height: 14px;
  letter-spacing: 0;
  white-space: nowrap;
}
.bottom-nav__new {
  display: grid;
  place-items: center;
  width: 36px;
  height: 24px;
  border-radius: 8px;
  background: rgb(var(--v-theme-primary));
  color: rgb(var(--v-theme-on-primary));
}
.app-version {
  margin: 32px 0 0;
  text-align: center;
  font-size: 0.75rem;
  color: rgba(var(--v-theme-on-surface), 0.5);
  font-variant-numeric: tabular-nums;
}
</style>

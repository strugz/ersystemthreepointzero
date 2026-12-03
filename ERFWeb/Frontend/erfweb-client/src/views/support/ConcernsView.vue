<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue';
import { useRoute, useRouter } from 'vue-router';
import { useSessionStore } from '@/app/stores/session';
import AuthenticatedLayout from '@/layouts/AuthenticatedLayout.vue';
import { APP_VERSION } from '@/shared/appVersion';
import { useLayoutMode } from '@/shared/composables/useLayoutMode';
import { describeError, useSnackbar } from '@/shared/composables/useSnackbar';
import { formatDate } from '@/shared/format';
import AppEmptyState from '@/shared/ui/AppEmptyState.vue';
import { expensesApi } from '@/features/expenses/api';
import { reportStatusLabel, reportTypeLabel } from '@/features/expenses/labels';
import type { PagedResult } from '@/features/expenses/types';
import { supportApi } from '@/features/support/api';
import ConcernDetailDialog from '@/features/support/components/ConcernDetailDialog.vue';
import ConcernList from '@/features/support/components/ConcernList.vue';
import ContactImsDialog from '@/features/support/components/ContactImsDialog.vue';
import type { Concern, ConcernListItem, ConcernListView, ConcernReportOption, SubmitConcernInput } from '@/features/support/types';
import { useSupportOptions } from '@/features/support/useSupportOptions';

// Contact IMS: everyone follows their own concerns here; the Rules page recipients and the System Administrator
// also answer the open ones. ?new=1 opens the form (the Help page's button), ?id=<id> a concern (email links).
const route = useRoute();
const router = useRouter();
const session = useSessionStore();
const snack = useSnackbar();
const { compact } = useLayoutMode();
const { options, ensure, refresh } = useSupportOptions();

const canAnswer = computed(() => options.value?.canAnswer ?? false);
const views = computed<ConcernListView[]>(() => (canAnswer.value ? ['Open', 'Closed', 'Mine'] : ['Mine']));
const view = ref<ConcernListView>('Mine');
const page = ref(1);
const pageSize = 20;
const loading = ref(true);
const error = ref<string | null>(null);
const result = ref<PagedResult<ConcernListItem> | null>(null);

async function load() {
  loading.value = true;
  error.value = null;
  try {
    result.value = await supportApi.list(view.value, page.value, pageSize);
  } catch (err) {
    error.value = describeError(err, 'Unable to load the concerns.');
  } finally {
    loading.value = false;
  }
}

// The view is settled once the options say whether the user answers concerns; the watcher waits for that.
let ready = false;
onMounted(async () => {
  await ensure(session.user?.userId);
  const asked = route.query.view as ConcernListView;
  view.value = views.value.includes(asked) ? asked : views.value[0];
  ready = true;
  await load();
  if (typeof route.query.id === 'string' && Number(route.query.id) > 0) void openConcern(Number(route.query.id));
  if (route.query.new === '1') {
    if (typeof route.query.from === 'string') fromPage.value = route.query.from.slice(0, 200);
    void router.replace({ query: { ...route.query, new: undefined, from: undefined } });
    openForm();
  }
});
watch(page, load);
watch(view, (v) => {
  if (!ready) return;
  page.value = 1;
  void router.replace({ query: { ...route.query, view: v } });
  void load();
});

const empty: Record<ConcernListView, { title: string; hint: string }> = {
  Mine: { title: 'No concerns yet', hint: 'Send IMS a concern with Contact IMS; their replies show here and reach you by SMS and email.' },
  Open: { title: 'Nothing waiting', hint: 'New concerns for your categories appear here, oldest first.' },
  Closed: { title: 'Nothing closed yet', hint: 'Concerns you or other IMS staff closed are listed here.' },
};
const viewLabel: Record<ConcernListView, string> = { Open: 'Open', Closed: 'Closed', Mine: 'My concerns' };

// ---- the form ----
const formOpen = ref(false);
const sending = ref(false);
const formError = ref<string | null>(null);
const reports = ref<ConcernReportOption[]>([]);
// The page the user came from (?from= on the Help button), else this page.
const fromPage = ref(route.path);

async function loadReports() {
  try {
    const list = await expensesApi.list({ page: 1, pageSize: 50 });
    reports.value = list.items.map((r) => ({
      id: r.id,
      title: r.referenceNo ?? `Draft ${reportTypeLabel[r.reportType]}`,
      subtitle: [reportStatusLabel[r.status], r.dateFrom ? `${formatDate(r.dateFrom)} to ${formatDate(r.dateTo)}` : null, r.purpose].filter(Boolean).join(' · '),
    }));
  } catch {
    reports.value = [];
  }
}

function openForm() {
  formError.value = null;
  formOpen.value = true;
  void refresh();
  void loadReports();
}

function contactFromHere() {
  fromPage.value = route.path;
  openForm();
}

async function submit(input: SubmitConcernInput) {
  sending.value = true;
  formError.value = null;
  try {
    const concern = await supportApi.submit(input);
    formOpen.value = false;
    snack.success(`Sent to IMS as ${concern.referenceNo}.`);
    void refresh();
    if (view.value === 'Mine') await load();
    else view.value = 'Mine';
  } catch (err) {
    formError.value = describeError(err, 'Unable to send the concern.');
  } finally {
    sending.value = false;
  }
}

// ---- one concern ----
const detailOpen = ref(false);
const detail = ref<Concern | null>(null);
const detailLoading = ref(false);
const detailSaving = ref(false);
const detailError = ref<string | null>(null);

async function openConcern(id: number) {
  detail.value = null;
  detailError.value = null;
  detailOpen.value = true;
  detailLoading.value = true;
  try {
    detail.value = await supportApi.get(id);
  } catch (err) {
    detailOpen.value = false;
    snack.fromError(err, 'Unable to open the concern.');
  } finally {
    detailLoading.value = false;
  }
}

async function act(run: () => Promise<Concern>, done: string) {
  detailSaving.value = true;
  detailError.value = null;
  try {
    detail.value = await run();
    snack.success(done);
    await load();
  } catch (err) {
    detailError.value = describeError(err, 'Unable to save. Please try again.');
  } finally {
    detailSaving.value = false;
  }
}

function reply(message: string) {
  if (detail.value) void act(() => supportApi.reply(detail.value!.id, message), 'Reply sent.');
}

function closeConcern(note: string | null) {
  if (detail.value) void act(() => supportApi.close(detail.value!.id, note), 'Concern closed.');
}

watch(detailOpen, (open) => {
  if (!open && route.query.id) void router.replace({ query: { ...route.query, id: undefined } });
});
</script>

<template>
  <AuthenticatedLayout :crumbs="[{ title: 'Help', to: { name: 'help' } }, { title: 'Concerns' }]">
    <div v-if="!compact" class="d-flex align-baseline ga-3 flex-wrap mb-5">
      <h1 class="page-title">Concerns</h1>
      <span class="text-body-2 text-medium-emphasis">
        {{ canAnswer ? 'Answer the concerns sent to IMS, and follow your own.' : 'Your concerns to IMS and their replies.' }}
      </span>
    </div>

    <v-alert v-if="options && !options.enabled" type="info" variant="tonal" density="compact" class="mb-4">
      Contact IMS is switched off.<template v-if="options.officePhone"> Please call IMS at {{ options.officePhone }}.</template>
    </v-alert>

    <v-card>
      <div class="filters">
        <v-btn-toggle v-if="views.length > 1" v-model="view" mandatory density="comfortable" variant="outlined" divided color="primary">
          <v-btn v-for="v in views" :key="v" :value="v" class="press">{{ viewLabel[v] }}</v-btn>
        </v-btn-toggle>
        <span v-if="result" class="card-meta">{{ result.total }} concern{{ result.total === 1 ? '' : 's' }}</span>
        <v-spacer />
        <v-btn v-if="options?.enabled" class="press" color="primary" variant="flat" prepend-icon="mdi-message-alert-outline" @click="contactFromHere">
          Contact IMS
        </v-btn>
      </div>
      <v-divider />

      <v-progress-linear v-if="loading" indeterminate color="primary" height="2" />

      <v-alert v-if="error && !loading" type="error" class="ma-4">
        {{ error }}
        <template #append><v-btn class="press" size="small" variant="text" @click="load">Retry</v-btn></template>
      </v-alert>

      <AppEmptyState
        v-else-if="result && result.items.length === 0 && !loading"
        icon="mdi-message-text-outline"
        :title="empty[view].title"
        :hint="empty[view].hint"
      />

      <ConcernList v-else-if="result" :items="result.items" :show-sender="view !== 'Mine'" @open="(item) => openConcern(item.id)" />

      <div v-if="result && result.totalPages > 1" class="d-flex justify-center py-2">
        <v-pagination v-model="page" :length="result.totalPages" density="comfortable" :total-visible="compact ? 5 : 7" />
      </div>
    </v-card>

    <ContactImsDialog
      v-model="formOpen"
      :options="options"
      :reports="reports"
      :page="fromPage"
      :app-version="APP_VERSION"
      :saving="sending"
      :error="formError"
      @submit="submit"
    />
    <ConcernDetailDialog
      v-model="detailOpen"
      :concern="detail"
      :loading="detailLoading"
      :saving="detailSaving"
      :error="detailError"
      @reply="reply"
      @close="closeConcern"
      @open-report="(id) => router.push({ name: 'report-edit', params: { id } })"
    />
  </AuthenticatedLayout>
</template>

<style scoped>
.filters {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 12px;
  padding: 12px;
}
</style>

<script setup lang="ts">
import { computed, onMounted, ref } from 'vue';
import AuthenticatedLayout from '@/layouts/AuthenticatedLayout.vue';
import { ApiError } from '@/shared/api/client';
import { describeError, useSnackbar } from '@/shared/composables/useSnackbar';
import { addDaysIso, formatDateTime } from '@/shared/format';
import { WEEKDAYS, creditDayText, cutoffText, weekdayOf } from '@/shared/creditSchedule';
import { creditScheduleApi } from '@/features/finance/api';
import type { CreditSchedule, CreditScheduleResponse } from '@/features/finance/types';

// Finance's weekly credit schedule. An ER fully approved before the week's cutoff is credited that week's credit
// day; in a holiday week Finance sets an earlier last date and time. The server validates and computes the weeks.
const snack = useSnackbar();

const loading = ref(true);
const saving = ref(false);
const loadError = ref<string | null>(null);
const data = ref<CreditScheduleResponse | null>(null);
const form = ref<CreditSchedule | null>(null);
const errors = ref<Record<string, string[]>>({});
let snapshot = '';

const isDirty = computed(() => !!form.value && JSON.stringify(form.value) !== snapshot);

function apply(response: CreditScheduleResponse) {
  data.value = response;
  form.value = structuredClone(response.schedule);
  snapshot = JSON.stringify(form.value);
  errors.value = {};
}

async function load() {
  loading.value = true;
  loadError.value = null;
  try {
    apply(await creditScheduleApi.get());
  } catch (err) {
    loadError.value = describeError(err, 'Unable to load the credit schedule.');
  } finally {
    loading.value = false;
  }
}

onMounted(load);

function err(field: string) {
  return errors.value[field];
}

// A new holiday week starts on the next credit day without one, with its cutoff the day before at the usual time.
function addOverride() {
  const f = form.value;
  if (!f) return;
  const taken = new Set(f.overrides.map((o) => o.creditDate));
  const week = data.value?.upcoming.find((w) => !taken.has(w.creditDate));
  const creditDate = week?.creditDate ?? '';
  f.overrides.push({ creditDate, cutoffDate: creditDate ? addDaysIso(creditDate, -1) : '', cutoffTime: f.cutoffTime, note: null });
}

function removeOverride(index: number) {
  form.value?.overrides.splice(index, 1);
}

async function save() {
  if (!form.value) return;
  saving.value = true;
  errors.value = {};
  try {
    apply(await creditScheduleApi.save({ ...form.value, overrides: form.value.overrides.map((o) => ({ ...o, note: o.note?.trim() || null })) }));
    snack.success('Credit schedule saved. Employees see it on their Dashboard.');
  } catch (e) {
    if (e instanceof ApiError && e.problem?.errors) errors.value = e.problem.errors;
    snack.fromError(e, 'Unable to save the credit schedule.');
  } finally {
    saving.value = false;
  }
}
</script>

<template>
  <AuthenticatedLayout :crumbs="[{ title: 'Credit schedule' }]">
    <template #actions>
      <v-btn class="press" color="primary" variant="flat" prepend-icon="mdi-content-save-outline" :disabled="!isDirty" :loading="saving" @click="save">
        Save schedule
      </v-btn>
    </template>

    <v-progress-linear v-if="loading" indeterminate color="primary" height="2" />
    <v-alert v-else-if="loadError" type="error" variant="tonal">{{ loadError }}</v-alert>

    <template v-else-if="form && data">
      <v-card class="mb-4">
        <div class="card-h"><span class="card-t">Regular week</span></div>
        <div class="pa-4">
          <div class="text-caption text-medium-emphasis mb-2">
            An ER fully approved before the cutoff is credited that week's credit day; approved later, the next week's. Employees see the next
            weeks on their Dashboard and when filing. Nothing is ever blocked.
            <template v-if="!data.isSaved"> Not saved yet: these are the cutoff values from the Rules page.</template>
            <template v-else-if="data.updatedAt">
              Last saved {{ formatDateTime(data.updatedAt) }}<template v-if="data.updatedByName"> by {{ data.updatedByName }}</template>.
            </template>
          </div>
          <v-switch v-model="form.enabled" color="primary" label="Show the credit schedule to employees" hide-details />
          <v-row dense class="mt-2">
            <v-col cols="12" sm="4">
              <v-select v-model="form.creditWeekday" :items="WEEKDAYS" label="Credit day" :disabled="!form.enabled" :error-messages="err('creditWeekday')" />
            </v-col>
            <v-col cols="6" sm="4">
              <v-select v-model="form.cutoffWeekday" :items="WEEKDAYS" label="Approval cutoff day" :disabled="!form.enabled" :error-messages="err('cutoffWeekday')" />
            </v-col>
            <v-col cols="6" sm="4">
              <v-text-field v-model="form.cutoffTime" type="time" label="Cutoff time" :disabled="!form.enabled" :error-messages="err('cutoffTime')" />
            </v-col>
          </v-row>
        </div>
      </v-card>

      <v-card class="mb-4">
        <div class="card-h">
          <span class="card-t">Holiday weeks</span>
          <v-btn class="press" size="small" variant="text" color="primary" prepend-icon="mdi-plus" :disabled="!form.enabled" @click="addOverride">
            Add holiday week
          </v-btn>
        </div>
        <div class="pa-4">
          <div class="text-caption text-medium-emphasis mb-3">
            For a week with a holiday, set the last date and time an ER must be fully approved to make that week's credit day. The credit day
            stays. Weeks more than 60 days past are removed when you save.
          </div>
          <v-alert v-if="err('overrides')" type="error" variant="tonal" density="compact" class="mb-3">{{ err('overrides')?.[0] }}</v-alert>
          <div v-if="form.overrides.length === 0" class="text-body-2 text-medium-emphasis">No holiday weeks.</div>
          <div v-for="(o, i) in form.overrides" :key="i" class="hw">
            <v-row dense>
              <v-col cols="12" sm="3">
                <v-text-field
                  v-model="o.creditDate"
                  type="date"
                  label="Credit day"
                  :hint="o.creditDate && weekdayOf(o.creditDate) !== form.creditWeekday ? `Pick a ${form.creditWeekday}` : undefined"
                  persistent-hint
                  :error-messages="err(`overrides[${i}].creditDate`)"
                />
              </v-col>
              <v-col cols="7" sm="3">
                <v-text-field v-model="o.cutoffDate" type="date" label="Last approval date" :error-messages="err(`overrides[${i}].cutoffDate`)" />
              </v-col>
              <v-col cols="5" sm="2">
                <v-text-field v-model="o.cutoffTime" type="time" label="Time" :error-messages="err(`overrides[${i}].cutoffTime`)" />
              </v-col>
              <v-col cols="10" sm="3">
                <v-text-field v-model="o.note" label="Note for employees" placeholder="e.g. Christmas Day" maxlength="120" :error-messages="err(`overrides[${i}].note`)" />
              </v-col>
              <v-col cols="2" sm="1" class="d-flex align-center justify-end">
                <v-btn icon="mdi-delete-outline" variant="text" color="error" size="small" :aria-label="'Remove holiday week'" @click="removeOverride(i)" />
              </v-col>
            </v-row>
          </div>
        </div>
      </v-card>

      <v-card>
        <div class="card-h"><span class="card-t">Next weeks</span></div>
        <div class="pa-4">
          <div v-if="isDirty" class="text-caption text-medium-emphasis mb-2">Shows the saved schedule; save to see your changes here.</div>
          <div v-if="!data.schedule.enabled || data.upcoming.length === 0" class="text-body-2 text-medium-emphasis">The schedule is off.</div>
          <div v-for="week in data.upcoming" :key="week.creditDate" class="wk">
            <span class="wk__day">{{ creditDayText(week.creditDate) }}</span>
            <span class="wk__cut">
              approved by {{ cutoffText(week.cutoffAt) }}
              <span v-if="week.isOverride" class="pill pill--warning ml-1">{{ week.note || 'Holiday' }}</span>
            </span>
          </div>
        </div>
      </v-card>
    </template>
  </AuthenticatedLayout>
</template>

<style scoped>
.hw + .hw {
  border-top: 1px solid var(--line);
  padding-top: 8px;
  margin-top: 4px;
}
.wk {
  display: flex;
  flex-wrap: wrap;
  gap: 4px 12px;
  padding: 8px 0;
  border-top: 1px solid var(--line);
  font-size: 13px;
}
.wk__day {
  font-weight: 600;
  min-width: 110px;
}
.wk__cut {
  color: var(--ink-2);
}
</style>

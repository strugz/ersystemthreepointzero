<script setup lang="ts">
import { onMounted, ref } from 'vue';
import { creditDayText, cutoffText } from '@/shared/creditSchedule';
import { creditScheduleApi } from '../api';
import type { CreditScheduleView } from '../types';

// Finance's credit schedule for every employee: which credit day an ER approved now makes, and the weeks after.
// Hidden while the schedule is off or cannot be loaded (best-effort, like the rest of the Dashboard).
const view = ref<CreditScheduleView | null>(null);
const showAll = ref(false);

onMounted(async () => {
  try {
    view.value = await creditScheduleApi.upcoming();
  } catch {
    view.value = null;
  }
});
</script>

<template>
  <v-card v-if="view?.enabled && view.weeks.length > 0" class="mt-5 credit">
    <div class="card-h">
      <span class="card-t">Next Finance credit</span>
      <v-btn class="press" size="small" variant="text" color="primary" :append-icon="showAll ? 'mdi-chevron-up' : 'mdi-chevron-down'" @click="showAll = !showAll">
        {{ showAll ? 'Hide schedule' : 'See schedule' }}
      </v-btn>
    </div>
    <div class="pa-4">
      <div class="credit__next">
        Fully approved by <strong>{{ cutoffText(view.weeks[0].cutoffAt) }}</strong>
        <v-icon icon="mdi-arrow-right" size="16" class="mx-1" />
        credited <strong>{{ creditDayText(view.weeks[0].creditDate) }}</strong>
      </div>
      <div v-if="view.weeks[0].isOverride" class="credit__note mt-2">
        <v-icon icon="mdi-calendar-alert" size="16" class="mr-1" />{{ view.weeks[0].note || 'Earlier cutoff this week' }}
      </div>
      <div class="text-caption text-medium-emphasis mt-2">
        Usually every {{ view.creditWeekday }} for ERs fully approved by {{ view.regularCutoffText }}. File early so your approvers have time.
      </div>

      <div v-if="showAll" class="credit__list mt-3">
        <div v-for="week in view.weeks" :key="week.creditDate" class="credit__row">
          <span class="credit__day">{{ creditDayText(week.creditDate) }}</span>
          <span class="credit__cut">
            approved by {{ cutoffText(week.cutoffAt) }}
            <span v-if="week.isOverride" class="pill pill--warning ml-1">{{ week.note || 'Holiday' }}</span>
          </span>
        </div>
      </div>
    </div>
  </v-card>
</template>

<style scoped>
.credit__next {
  font-size: 15px;
}
.credit__note {
  color: rgb(var(--v-theme-warning));
  font-size: 13px;
}
.credit__row {
  display: flex;
  flex-wrap: wrap;
  gap: 4px 12px;
  padding: 8px 0;
  border-top: 1px solid var(--line);
  font-size: 13px;
}
.credit__day {
  font-weight: 600;
  min-width: 110px;
}
.credit__cut {
  color: var(--ink-2);
}
</style>

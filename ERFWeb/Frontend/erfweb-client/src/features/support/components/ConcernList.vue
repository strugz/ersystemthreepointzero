<script setup lang="ts">
import { formatDateTime } from '@/shared/format';
import { concernCategoryLabel } from '@/shared/concernCategories';
import { concernStatusLabel, concernStatusTone } from '../labels';
import type { ConcernListItem } from '../types';

// Rows of the Concerns page; the sender's name only when the rows are other people's concerns.
defineProps<{ items: ConcernListItem[]; showSender?: boolean }>();

const emit = defineEmits<{ open: [item: ConcernListItem] }>();
</script>

<template>
  <div class="rows">
    <button
      v-for="(item, i) in items"
      :key="item.id"
      type="button"
      class="row row--link press stagger-in"
      :style="{ '--i': Math.min(i, 10) }"
      @click="emit('open', item)"
    >
      <div class="row__top">
        <span class="mono row__ref">{{ item.referenceNo }}</span>
        <span class="pill" :class="concernStatusTone[item.status]">{{ concernStatusLabel[item.status] }}</span>
        <span class="pill pill--neutral">{{ concernCategoryLabel(item.category) }}</span>
      </div>
      <div class="row__subject">{{ item.subject }}</div>
      <div class="row__meta">
        <template v-if="showSender">{{ item.senderName }} · </template>
        {{ formatDateTime(item.createdAt) }}
        <template v-if="item.reportReferenceNo"> · {{ item.reportReferenceNo }}</template>
        <template v-if="item.replyCount">
          · {{ item.replyCount }} repl{{ item.replyCount === 1 ? 'y' : 'ies' }}, last {{ formatDateTime(item.lastReplyAt) }}
        </template>
        <template v-else> · no reply yet</template>
      </div>
    </button>
  </div>
</template>

<style scoped>
.rows {
  display: flex;
  flex-direction: column;
}
.row {
  display: flex;
  flex-direction: column;
  gap: 3px;
  width: 100%;
  padding: 14px 16px;
  border: 0;
  border-bottom: 1px solid var(--line);
  background: none;
  font: inherit;
  color: inherit;
  text-align: left;
  cursor: pointer;
}
.row:last-child {
  border-bottom: 0;
}
.row:focus-visible {
  outline: 2px solid var(--navy);
  outline-offset: -2px;
}
.row__top {
  display: flex;
  align-items: center;
  gap: 8px;
  flex-wrap: wrap;
}
.row__ref {
  font-size: 13px;
  font-weight: 500;
}
.row__subject {
  font-size: 14px;
  font-weight: 500;
  overflow-wrap: anywhere;
}
.row__meta {
  font-size: 12px;
  color: var(--ink-3);
}
</style>

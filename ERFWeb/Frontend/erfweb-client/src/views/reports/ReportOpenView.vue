<script setup lang="ts">
import { onMounted } from 'vue';
import { useRoute, useRouter } from 'vue-router';
import type { RouteLocationRaw } from 'vue-router';
import { useSessionStore } from '@/app/stores/session';
import { expensesApi } from '@/features/expenses/api';

// The link in every report email (`/open/{id}`): one email goes to the claimant and the signatories
// together, so this page picks the screen. The claimant gets their report; a signatory, Finance or
// Expense Verifier the review page. Those pages and the API still decide what the reader may see.
const route = useRoute();
const router = useRouter();
const session = useSessionStore();
const reportId = String(route.params.id);

function reviewTarget(): RouteLocationRaw | null {
  const review = (from?: string): RouteLocationRaw => ({ name: 'report-review', params: { id: reportId }, query: from ? { from } : {} });
  if (session.hasRole('SignatoryLevel1') || session.hasRole('SignatoryLevel2')) return review();
  if (session.hasRole('Finance')) return review('finance');
  if (session.hasRole('ExpenseVerifier')) return review('verifications');
  return null;
}

onMounted(async () => {
  const editor: RouteLocationRaw = { name: 'report-edit', params: { id: reportId } };
  let isClaimant = false;
  try {
    isClaimant = (await expensesApi.get(reportId)).employeeUserId === session.user?.userId;
  } catch {
    // Not found or not allowed: the page chosen below shows that message.
  }
  await router.replace(isClaimant ? editor : (reviewTarget() ?? editor));
});
</script>

<template>
  <v-main class="d-flex align-center justify-center" style="min-height: 100vh; background: var(--paper)">
    <v-progress-circular indeterminate color="primary" aria-label="Opening the report" />
  </v-main>
</template>

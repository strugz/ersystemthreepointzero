<script setup lang="ts">
import { computed, onMounted, ref } from 'vue';
import { CONCERN_CATEGORIES } from '@/shared/concernCategories';
import { adminApi } from '../api';
import type { SupportConcernRouting, SupportRecipient, UserListItem } from '../types';

/**
 * The Contact IMS card on the Rules page: on/off, who receives concerns (SMS, email, which categories), the sender's
 * confirmation, the daily limit and the office line. Part of the Rules form; the parent saves.
 */
const props = defineProps<{
  modelValue: SupportConcernRouting;
  fieldErrors: (field: string) => string[] | undefined;
  /** The parent's own check, shown under the recipients. */
  localError: string | null;
}>();

const emit = defineEmits<{ 'update:modelValue': [value: SupportConcernRouting] }>();

// Same limits as the server (Domain SupportConcernRoutingRules).
const MAX_RECIPIENTS = 10;

const users = ref<UserListItem[]>([]);
const usersLoading = ref(false);
const usersError = ref<string | null>(null);

// Every active account, a page at a time (the list endpoint caps a page at 100).
onMounted(async () => {
  usersLoading.value = true;
  try {
    const all: UserListItem[] = [];
    for (let page = 1; page <= 20; page++) {
      const result = await adminApi.listUsers({ page, pageSize: 100, isActive: true, sort: 'fullname', direction: 'Asc' });
      all.push(...result.items);
      if (page >= result.totalPages) break;
    }
    users.value = all;
  } catch {
    usersError.value = 'Unable to load the accounts.';
  } finally {
    usersLoading.value = false;
  }
});

const byId = computed(() => new Map(users.value.map((u) => [u.id, u])));
const noEmailRecipient = computed(
  () => props.modelValue.enabled && props.modelValue.recipients.length > 0 && !props.modelValue.recipients.some((r) => r.email),
);

function itemsFor(current: number) {
  const taken = new Set(props.modelValue.recipients.map((r) => r.userId));
  return users.value
    .filter((u) => u.id === current || !taken.has(u.id))
    .map((u) => ({ value: u.id, title: u.fullName, subtitle: [u.position, u.departmentName].filter(Boolean).join(' · ') || u.username }));
}

/** Why a recipient will not get a message: no number, no email, or an account that is no longer active. */
function warnings(r: SupportRecipient): string[] {
  if (!r.userId) return [];
  const u = byId.value.get(r.userId);
  if (!u) return usersLoading.value ? [] : ['Inactive or removed: gets nothing'];
  const out: string[] = [];
  if (r.sms && !u.mobileNo) out.push('No mobile number: SMS skipped');
  if (r.email && !u.email) out.push('No email: email skipped');
  return out;
}

function patch(p: Partial<SupportConcernRouting>) {
  emit('update:modelValue', { ...props.modelValue, ...p });
}

function patchRecipient(index: number, p: Partial<SupportRecipient>) {
  patch({ recipients: props.modelValue.recipients.map((r, i) => (i === index ? { ...r, ...p } : r)) });
}

function addRecipient() {
  patch({ recipients: [...props.modelValue.recipients, { userId: 0, sms: true, email: true, categories: [] }] });
}

function removeRecipient(index: number) {
  patch({ recipients: props.modelValue.recipients.filter((_, i) => i !== index) });
}
</script>

<template>
  <div>
    <p class="text-body-2 text-medium-emphasis mb-3">
      Users send IMS a concern from the Help page. It goes by SMS and email to the recipients below whose categories match;
      they answer it on the Concerns page, and the sender gets each reply by SMS and email. The System Administrator sees every concern but only views it; to answer, add yourself as a recipient.
    </p>

    <v-switch
      :model-value="modelValue.enabled"
      color="primary"
      label="Contact IMS is on"
      hide-details
      class="mb-2"
      @update:model-value="(v) => patch({ enabled: !!v })"
    />

    <div class="lbl mb-1">Recipients</div>
    <v-alert v-if="usersError" type="error" variant="tonal" density="compact" class="mb-2">{{ usersError }}</v-alert>
    <div v-for="(r, i) in modelValue.recipients" :key="i" class="recipient">
      <v-autocomplete
        :model-value="r.userId || null"
        :items="itemsFor(r.userId)"
        item-props
        label="Account *"
        :loading="usersLoading"
        hide-details
        class="recipient__who"
        @update:model-value="(v) => patchRecipient(i, { userId: Number(v) || 0 })"
      />
      <div class="recipient__channels">
        <v-checkbox :model-value="r.sms" label="SMS" density="compact" hide-details @update:model-value="(v) => patchRecipient(i, { sms: !!v })" />
        <v-checkbox :model-value="r.email" label="Email" density="compact" hide-details @update:model-value="(v) => patchRecipient(i, { email: !!v })" />
      </div>
      <v-select
        :model-value="r.categories"
        :items="CONCERN_CATEGORIES"
        label="Categories"
        placeholder="All categories"
        persistent-placeholder
        multiple
        chips
        closable-chips
        hide-details
        class="recipient__cats"
        @update:model-value="(v) => patchRecipient(i, { categories: v })"
      />
      <v-btn icon="mdi-close" variant="text" size="small" :aria-label="`Remove recipient ${i + 1}`" @click="removeRecipient(i)" />
      <div v-if="warnings(r).length" class="recipient__warn">
        <span v-for="w in warnings(r)" :key="w" class="pill pill--sm pill--warning">{{ w }}</span>
      </div>
    </div>
    <v-btn class="press mb-1" variant="text" prepend-icon="mdi-plus" :disabled="modelValue.recipients.length >= MAX_RECIPIENTS" @click="addRecipient">
      Add recipient
    </v-btn>
    <div v-if="noEmailRecipient" class="text-caption text-warning mb-2">
      No recipient has Email ticked: screenshots users attach go by email only, so nobody will see them.
    </div>
    <div v-if="fieldErrors('supportConcerns.recipients') || localError" class="text-caption text-error mb-2">
      {{ fieldErrors('supportConcerns.recipients')?.[0] ?? localError }}
    </div>

    <v-row dense class="mt-2">
      <v-col cols="12" sm="6">
        <v-text-field
          :model-value="modelValue.dailyLimitPerUser"
          type="number"
          min="1"
          max="20"
          step="1"
          label="Concerns per user in 24 hours"
          hint="Protects the SMS modem; past it the user is asked to call"
          persistent-hint
          :error-messages="fieldErrors('supportConcerns.dailyLimitPerUser')"
          @update:model-value="(v) => patch({ dailyLimitPerUser: Number(v) })"
        />
      </v-col>
      <v-col cols="12" sm="6" class="d-flex align-center">
        <v-switch
          :model-value="modelValue.confirmToSender"
          color="primary"
          label="Tell the sender IMS received it (SMS and email)"
          hide-details
          @update:model-value="(v) => patch({ confirmToSender: !!v })"
        />
      </v-col>
      <v-col cols="12" sm="6">
        <v-text-field
          :model-value="modelValue.officePhone"
          label="IMS office phone"
          placeholder="e.g. (02) 8123 4567 local 123"
          hint="Shown on the form and the sign-in page. Use an office line, not a personal mobile."
          persistent-hint
          maxlength="40"
          :error-messages="fieldErrors('supportConcerns.officePhone')"
          @update:model-value="(v) => patch({ officePhone: v })"
        />
      </v-col>
      <v-col cols="12" sm="6">
        <v-text-field
          :model-value="modelValue.officeHours"
          label="Office hours"
          placeholder="e.g. Mon to Fri, 8 AM to 5 PM"
          maxlength="80"
          :error-messages="fieldErrors('supportConcerns.officeHours')"
          @update:model-value="(v) => patch({ officeHours: v })"
        />
      </v-col>
    </v-row>
  </div>
</template>

<style scoped>
.lbl {
  font-size: 12px;
  color: var(--ink-3);
}
.recipient {
  display: grid;
  grid-template-columns: minmax(200px, 2fr) auto minmax(180px, 2fr) auto;
  align-items: center;
  gap: 8px 12px;
  padding: 8px 0;
  border-bottom: 1px solid var(--line);
}
.recipient__channels {
  display: flex;
  gap: 4px;
}
.recipient__warn {
  grid-column: 1 / -1;
  display: flex;
  gap: 6px;
  flex-wrap: wrap;
}
@media (max-width: 959.98px) {
  .recipient {
    grid-template-columns: 1fr auto;
  }
  .recipient__who,
  .recipient__cats {
    grid-column: 1 / 2;
  }
}
</style>

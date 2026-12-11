<script setup lang="ts">
import { computed, ref } from 'vue';
import { useRoute, useRouter } from 'vue-router';
import { useSessionStore } from '@/app/stores/session';
import { useLayoutMode } from '@/shared/composables/useLayoutMode';
import AuthenticatedLayout from '@/layouts/AuthenticatedLayout.vue';
import AppCookieList from '@/shared/ui/AppCookieList.vue';
import { APP_VERSION } from '@/shared/appVersion';
import HelpContent from '@/features/help/components/HelpContent.vue';
import type { HelpVideoKey } from '@/features/help/topics';
import { useContactIms } from '@/features/support/useContactIms';
import { useSupportOptions } from '@/features/support/useSupportOptions';
import WhatsNewDialog from '@/features/whats-new/components/WhatsNewDialog.vue';
import { allSlidesFor } from '@/features/whats-new/releases';

const route = useRoute();
const router = useRouter();
const session = useSessionStore();
const { compact } = useLayoutMode();

const topicId = computed(() => (typeof route.query.topic === 'string' ? route.query.topic : null));

// Each role video shows only to that role; they hold nothing secret, this only keeps Help relevant.
const isSignatory = computed(() => session.hasRole('SignatoryLevel1') || session.hasRole('SignatoryLevel2'));
const videos = computed<HelpVideoKey[]>(() => [
  'intro',
  'filing',
  ...(isSignatory.value ? (['approving'] as const) : []),
  ...(session.hasRole('Finance') ? (['finance'] as const) : []),
  ...(session.hasRole('ExpenseVerifier') ? (['verifier'] as const) : []),
  ...(session.hasRole('SystemAdministrator') ? (['admin'] as const) : []),
]);

function setTopic(id: string | null) {
  void router.replace({ query: { ...route.query, topic: id ?? undefined } });
}

const { options: support } = useSupportOptions();
const contact = useContactIms();

const whatsNewOpen = ref(false);
const whatsNewSlides = computed(() => allSlidesFor(APP_VERSION, session.user?.roles ?? []));
</script>

<template>
  <AuthenticatedLayout :crumbs="[{ title: 'Help' }]">
    <div v-if="!compact" class="d-flex align-baseline ga-3 flex-wrap mb-5">
      <h1 class="page-title">Help</h1>
      <span class="text-body-2 text-medium-emphasis">
        {{ videos.length > 2 ? 'How ERFWeb works, how to file an expense report, and how to do your other work in ERFWeb.' : 'How ERFWeb works, how to file an expense report, and what each expense category needs.' }}
      </span>
    </div>
    <div v-if="support?.enabled" class="contact mb-4">
      <v-icon icon="mdi-message-alert-outline" class="text-medium-emphasis" />
      <span class="text-body-2">
        Still stuck? Send IMS a concern; they answer by SMS and email. To include a picture of the problem, open that
        page and use Report a problem (<v-icon icon="mdi-message-alert-outline" size="16" />) at the top.
        <template v-if="support.officePhone">
          Urgent: call <a :href="`tel:${support.officePhone.replace(/[^\d+]/g, '')}`">{{ support.officePhone }}</a>
          <span v-if="support.officeHours" class="text-medium-emphasis"> ({{ support.officeHours }})</span>.
        </template>
      </span>
      <v-spacer />
      <v-btn class="press" variant="tonal" color="primary" @click="contact.openContact({ page: route.path })">Contact IMS</v-btn>
    </div>
    <div v-if="whatsNewSlides.length" class="contact mb-4">
      <v-icon icon="mdi-bullhorn-outline" class="text-medium-emphasis" />
      <span class="text-body-2">What's new in ERS v{{ APP_VERSION }}: go through the latest updates again.</span>
      <v-spacer />
      <v-btn class="press" variant="tonal" color="primary" @click="whatsNewOpen = true">See what's new</v-btn>
    </div>
    <WhatsNewDialog :open="whatsNewOpen" :slides="whatsNewSlides" closable @done="whatsNewOpen = false" />
    <HelpContent :videos="videos" :topic-id="topicId" @update:topic-id="setTopic" />
    <section id="cookies" class="cookies mt-6" aria-labelledby="cookies-title">
      <h2 id="cookies-title" class="text-subtitle-1 font-weight-medium mb-3">Cookies and privacy</h2>
      <AppCookieList />
    </section>
  </AuthenticatedLayout>
</template>

<style scoped>
.cookies {
  padding: 16px;
  border: 1px solid var(--line);
  border-radius: 8px;
  background: var(--paper);
}
.contact {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 8px 12px;
  padding: 12px 16px;
  border: 1px solid var(--line);
  border-radius: 8px;
  background: var(--paper);
}
</style>

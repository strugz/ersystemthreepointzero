<script setup lang="ts">
import { SITE_ADDRESS, isOldSiteAddress, newSiteUrl } from '@/shared/siteAddress';
</script>

<template>
  <v-alert v-if="isOldSiteAddress" type="info" variant="tonal" density="compact" icon="mdi-bullhorn-outline" class="moved-notice">
    <strong>ERS has a new address: {{ SITE_ADDRESS }}</strong>
    <div>This address will stop working soon. Please use the new one and update your bookmark or home-screen icon.</div>
    <v-btn :href="newSiteUrl()" color="primary" variant="flat" size="small" class="mt-2" append-icon="mdi-arrow-right">
      Go to {{ SITE_ADDRESS }}
    </v-btn>
  </v-alert>
</template>

<style scoped>
.moved-notice {
  margin-bottom: 16px;
}
</style>

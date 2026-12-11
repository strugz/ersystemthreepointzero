<script setup lang="ts">
const model = defineModel<string | null>()

function openPicker(event: MouseEvent) {
  const input = (event.target as Element | null)?.closest('.v-field')?.querySelector('input')
  if (!input) return
  try {
    input.showPicker()
  } catch {
    // Older browsers, or no user gesture: the field still works by typing.
    input.focus()
  }
}
</script>

<template>
  <v-text-field
    v-model="model"
    type="date"
    class="app-date"
    append-inner-icon="mdi-calendar-blank-outline"
    @click:append-inner="openPicker"
  />
</template>

<style scoped>
/* Chrome's own calendar icon sits right after the date text and needs ~170px with it.
   Stretch it, invisible, over the whole input so a tap anywhere opens the picker, and
   show the Vuetify icon at the field's edge instead. */
.app-date :deep(.v-field) {
  padding-inline-end: 8px;
}
.app-date :deep(input) {
  position: relative;
  padding-inline-end: 0;
}
.app-date :deep(input::-webkit-calendar-picker-indicator) {
  position: absolute;
  inset: 0;
  width: auto;
  height: auto;
  margin: 0;
  padding: 0;
  opacity: 0;
  cursor: pointer;
}
</style>

<script setup lang="ts">
// What ERS keeps in the browser, for the sign-in page's notice and the Help page. Keep it in step with the API's
// cookies (Program.cs) and every localStorage key the SPA uses.
const items = [
  {
    icon: 'mdi-account-key-outline',
    title: 'Sign-in cookie',
    text: 'Keeps you signed in. It ends when you sign out or your session expires.',
  },
  {
    icon: 'mdi-shield-check-outline',
    title: 'Security cookie',
    text: 'Proves that a change was made from ERS itself. It holds no personal data.',
  },
  {
    icon: 'mdi-tune-variant',
    title: 'Preferences in this browser',
    text: 'Light or dark mode, whether the menu is open, whether you saw today\'s quote, which version\'s updates you saw, and vehicle plates you chose not to save. They stay in this browser and are never sent to the server.',
  },
  {
    icon: 'mdi-eye-off-outline',
    title: 'No tracking',
    text: 'ERS has no analytics, advertising or third-party cookies.',
  },
];
</script>

<template>
  <div>
    <ul class="cookie-list">
      <li v-for="item in items" :key="item.title" class="cookie-list__item">
        <v-icon :icon="item.icon" size="20" class="cookie-list__icon" />
        <div>
          <div class="text-body-2 font-weight-medium">{{ item.title }}</div>
          <div class="text-body-2 text-medium-emphasis">{{ item.text }}</div>
        </div>
      </li>
    </ul>
    <p class="text-body-2 text-medium-emphasis mt-3 mb-0">
      The two cookies are needed for ERS to work, so there is nothing to accept. If your browser blocks them, you
      cannot sign in.
    </p>
  </div>
</template>

<style scoped>
.cookie-list {
  list-style: none;
  margin: 0;
  padding: 0;
  display: flex;
  flex-direction: column;
  gap: 12px;
}
.cookie-list__item {
  display: flex;
  align-items: flex-start;
  gap: 12px;
}
.cookie-list__icon {
  margin-top: 1px;
  color: var(--ink-2);
}
</style>

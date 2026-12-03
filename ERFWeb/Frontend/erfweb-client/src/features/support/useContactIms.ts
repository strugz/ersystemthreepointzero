import { computed, readonly, ref } from 'vue';

// The one Contact IMS form of the app (hosted by the layout), opened from the header's Report a problem button,
// the Help page or the Concerns page. `submitted` counts sent concerns so the Concerns page can reload.
const open = ref(false);
const page = ref<string | null>(null);
const screenshots = ref<Blob[]>([]);
const submitted = ref(0);

export function useContactIms() {
  function openContact(options: { page: string; screenshots?: Blob[] }) {
    page.value = options.page.slice(0, 200);
    screenshots.value = options.screenshots ?? [];
    open.value = true;
  }

  function setOpen(value: boolean) {
    open.value = value;
    if (!value) screenshots.value = [];
  }

  function markSubmitted() {
    submitted.value++;
  }

  return {
    open: readonly(open),
    page: readonly(page),
    screenshots: computed(() => screenshots.value),
    submitted: readonly(submitted),
    openContact,
    setOpen,
    markSubmitted,
  };
}

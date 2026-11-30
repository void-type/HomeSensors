import type { MaybeRefOrGetter } from 'vue';
import type { NavigationGuardNext, RouteLocationNormalized } from 'vue-router';
import type { ModalParameters } from '@/models/ModalParameters';
import { onBeforeUnmount, onMounted, toValue } from 'vue';
import { onBeforeRouteLeave, onBeforeRouteUpdate, useRouter } from 'vue-router';
import useAppStore from '@/stores/appStore';

// Prompts before leaving a page (route change or browser unload) when it has unsaved changes.
export default function useUnsavedChangesGuard(isDirty: MaybeRefOrGetter<boolean>) {
  const appStore = useAppStore();
  const router = useRouter();

  let skipPrompt = false;

  function leaveTo(to: RouteLocationNormalized) {
    skipPrompt = true;
    router.push(to).finally(() => {
      skipPrompt = false;
    });
  }

  function beforeRouteChange(
    to: RouteLocationNormalized,
    from: RouteLocationNormalized,
    next: NavigationGuardNext,
  ) {
    if (skipPrompt || !toValue(isDirty)) {
      next();
      return;
    }

    const parameters: ModalParameters = {
      title: 'Unsaved changes',
      description: 'You have unsaved changes. Do you really want to leave?',
      okAction: () => leaveTo(to),
    };

    next(false);
    appStore.showModal(parameters);
  }

  onBeforeRouteUpdate(beforeRouteChange);
  onBeforeRouteLeave(beforeRouteChange);

  function handleBeforeUnload(event: BeforeUnloadEvent) {
    if (toValue(isDirty)) {
      event.preventDefault();
      // Required for Chrome to show the confirmation dialog
      event.returnValue = '';
    }
  }

  onMounted(() => {
    window.addEventListener('beforeunload', handleBeforeUnload);
  });

  onBeforeUnmount(() => {
    window.removeEventListener('beforeunload', handleBeforeUnload);
  });
}

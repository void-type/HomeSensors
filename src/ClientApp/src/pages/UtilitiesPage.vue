<script lang="ts" setup>
import type { NavigationGuardNext, RouteLocationNormalized } from 'vue-router';
import type { IItemSetOfIFailure, UtilityResponse } from '@/api/data-contracts';
import type { HttpResponse } from '@/api/http-client';
import type { ModalParameters } from '@/models/ModalParameters';
import { FontAwesomeIcon } from '@fortawesome/vue-fontawesome';
import { Collapse } from 'bootstrap';
import { computed, nextTick, onBeforeUnmount, onMounted, reactive, ref } from 'vue';
import { ChromePicker, tinycolor } from 'vue-color';
import { onBeforeRouteLeave, onBeforeRouteUpdate } from 'vue-router';
import AppPageHeading from '@/components/AppPageHeading.vue';
import ApiHelper from '@/models/ApiHelper';
import useAppStore from '@/stores/appStore';
import useMessageStore from '@/stores/messageStore';

const appStore = useAppStore();
const messageStore = useMessageStore();
const api = ApiHelper.client;

const defaultColors = [
  '#0d6efd',
  '#dc3545',
  '#198754',
  '#fd7e14',
  '#6f42c1',
  '#20c997',
  '#d63384',
  '#6c757d',
];

const data = reactive({
  utilities: [] as Array<UtilityResponse>,
  errors: [] as Array<string>,
  originalUtilities: new Map<number, string>(),
  hasDirtyUtilities: false,
});

const searchText = ref('');

const filteredUtilities = computed(() => {
  const search = searchText.value.trim().toLowerCase();

  if (!search) {
    return data.utilities;
  }

  return data.utilities.filter(u => (u.name || '').toLowerCase().includes(search));
});

function sortUtilities() {
  data.utilities.sort((a, b) =>
    Number(a.isHidden) - Number(b.isHidden)
    || (a.order || 0) - (b.order || 0)
    || (a.name || '').localeCompare(b.name || ''),
  );
}

function serialize(utility: UtilityResponse) {
  return JSON.stringify({
    name: utility.name,
    usageUnit: utility.usageUnit,
    color: utility.color,
    order: utility.order,
    isHidden: utility.isHidden,
  });
}

function trackOriginalState(utility: UtilityResponse) {
  if (utility.id !== undefined) {
    data.originalUtilities.set(utility.id, serialize(utility));
  }
}

function isUtilityDirty(utility: UtilityResponse): boolean {
  if (utility.id === 0) {
    return true;
  }
  if (utility.id === undefined) {
    return false;
  }

  const original = data.originalUtilities.get(utility.id);
  return !!original && original !== serialize(utility);
}

function updateDirtyState() {
  data.hasDirtyUtilities = data.utilities.some(utility => isUtilityDirty(utility));
}

function handleBeforeUnload(event: BeforeUnloadEvent) {
  if (data.hasDirtyUtilities) {
    event.preventDefault();

    event.returnValue = '';
    return '';
  }
  return null;
}

function onUtilityInput() {
  updateDirtyState();
}

function onColorPickerChange(utility: UtilityResponse, colorValue: unknown) {
  const color = tinycolor(colorValue as string);
  utility.color = color.isValid()
    ? color.toHexString()
    : '';
  updateDirtyState();
}

async function getUtilities() {
  try {
    const response = await api().utilitiesGetAll();
    data.utilities = response.data;
    sortUtilities();
    data.utilities.forEach(utility => trackOriginalState(utility));
    updateDirtyState();
  } catch (error) {
    messageStore.setApiFailureMessages(error as HttpResponse<unknown, unknown>);
  }
}

async function newUtility() {
  if (data.utilities.findIndex(x => (x.id || 0) < 1) > -1) {
    return;
  }

  const currentMaxOrder = Math.max(0, ...data.utilities.map(x => x.order ?? 0));

  data.utilities.unshift({
    id: 0,
    name: '',
    usageUnit: '',
    color: defaultColors[data.utilities.length % defaultColors.length]!,
    order: Math.floor((currentMaxOrder + 10) / 10) * 10,
    isHidden: false,
  });
  updateDirtyState();

  await nextTick();
  const collapseEl = document.getElementById('collapse-0');
  if (collapseEl) {
    new Collapse(collapseEl, { toggle: false }).show();
  }
}

async function reallyDeleteUtility(utility: UtilityResponse) {
  if (utility.id === null || typeof utility.id === 'undefined') {
    return;
  }

  try {
    const response = await api().utilitiesDelete({ id: utility.id });
    if (response.data.message) {
      messageStore.setSuccessMessage(response.data.message);
    }

    await getUtilities();
  } catch (error) {
    messageStore.setApiFailureMessages(error as HttpResponse<unknown, unknown>);
  }
}

function deleteUtility(utility: UtilityResponse) {
  const parameters: ModalParameters = {
    title: 'Delete utility',
    description: 'Do you really want to delete this utility? Utilities that have bills cannot be deleted; mark them hidden instead.',
    okAction: () => reallyDeleteUtility(utility),
  };

  appStore.showModal(parameters);
}

async function saveUtility(utility: UtilityResponse): Promise<boolean> {
  data.errors = [];

  const request = {
    id: utility.id ?? 0,
    name: utility.name ?? '',
    usageUnit: utility.usageUnit ?? '',
    color: utility.color ?? '',
    order: utility.order ?? 0,
    isHidden: utility.isHidden ?? false,
  };

  try {
    const response = await api().utilitiesSave(request);
    if (response.data.message) {
      messageStore.setSuccessMessage(response.data.message);
    }

    // Update in place so dirty edits on other items are preserved.
    const item = data.utilities.find(u => u.id === utility.id);
    if (item) {
      if (utility.id === 0) {
        item.id = response.data.id;
      }
      trackOriginalState(item);
      sortUtilities();
    }

    updateDirtyState();
    return true;
  } catch (error) {
    const response = error as HttpResponse<unknown, unknown>;
    messageStore.setApiFailureMessages(response);

    const failures = (response.error as IItemSetOfIFailure).items || [];
    failures.forEach(x => data.errors.push(`${x.uiHandle}-${utility.id}`));
    return false;
  }
}

async function saveAllDirty() {
  const dirtyItems = data.utilities.filter(item => isUtilityDirty(item));
  for (const item of dirtyItems) {
    if (!await saveUtility(item)) {
      break;
    }
  }
}

function beforeRouteChange(
  to: RouteLocationNormalized,
  from: RouteLocationNormalized,
  next: NavigationGuardNext,
) {
  if (data.hasDirtyUtilities) {
    const parameters: ModalParameters = {
      title: 'Unsaved changes',
      description: 'You have unsaved changes. Do you really want to leave?',
      okAction: () => next(),
      cancelAction: () => next(false),
    };
    appStore.showModal(parameters);
  } else {
    next();
  }
}

onBeforeRouteUpdate(beforeRouteChange);
onBeforeRouteLeave(beforeRouteChange);

onMounted(async () => {
  await getUtilities();
  window.addEventListener('beforeunload', handleBeforeUnload);
});

onBeforeUnmount(() => {
  window.removeEventListener('beforeunload', handleBeforeUnload);
});
</script>

<template>
  <div class="container-xxl">
    <AppPageHeading />
    <div class="mt-4">
      <button
        class="btn btn-primary"
        :disabled="!data.hasDirtyUtilities"
        @click="saveAllDirty()"
      >
        Save All
      </button>
      <button class="btn btn-secondary ms-2" @click="newUtility()">
        New
      </button>
      <div class="mt-3">
        <label for="utilitySearch" class="form-label visually-hidden">Search</label>
        <input
          id="utilitySearch"
          v-model="searchText"
          type="search"
          inputmode="search"
          class="form-control"
          placeholder="Search utilities..."
        >
      </div>
      <div id="utilitiesAccordion" class="accordion mt-3">
        <div v-for="utility in filteredUtilities" :key="utility.id" class="accordion-item">
          <h2 :id="`heading-${utility.id}`" class="accordion-header">
            <button
              class="accordion-button collapsed"
              type="button"
              data-bs-toggle="collapse"
              :data-bs-target="`#collapse-${utility.id}`"
              :aria-expanded="false"
              :aria-controls="`collapse-${utility.id}`"
            >
              <div class="d-flex align-items-center w-100">
                <span
                  class="color-dot me-2"
                  :style="{ backgroundColor: utility.color || 'transparent' }"
                />
                <span class="me-auto">
                  {{ utility.name || "New utility" }}<span
                    v-if="isUtilityDirty(utility)"
                    class="badge bg-warning text-dark ms-2"
                    role="button"
                    @click.stop="saveUtility(utility)"
                  >Unsaved</span>
                  <span v-if="utility.isHidden" class="badge bg-secondary ms-2">Hidden</span>
                </span>
              </div>
            </button>
          </h2>
          <div
            :id="`collapse-${utility.id}`"
            class="accordion-collapse collapse"
            :aria-labelledby="`heading-${utility.id}`"
            data-bs-parent="#utilitiesAccordion"
          >
            <div class="accordion-body">
              <div class="grid gap-sm">
                <div class="g-col-12 g-col-md-6 g-col-lg-4">
                  <label :for="`name-${utility.id}`" class="form-label">Name</label>
                  <input
                    :id="`name-${utility.id}`"
                    v-model="utility.name"
                    required
                    type="text"
                    maxlength="100"
                    class="form-control form-control-sm"
                    :class="{ 'is-invalid': data.errors.includes(`name-${utility.id}`) }"
                    @input="onUtilityInput"
                  >
                </div>
                <div class="g-col-12 g-col-md-6 g-col-lg-4">
                  <label :for="`usageUnit-${utility.id}`" class="form-label">Usage unit</label>
                  <input
                    :id="`usageUnit-${utility.id}`"
                    v-model="utility.usageUnit"
                    required
                    type="text"
                    maxlength="30"
                    placeholder="kWh, CCF, thousand gallons..."
                    class="form-control form-control-sm"
                    :class="{ 'is-invalid': data.errors.includes(`usageUnit-${utility.id}`) }"
                    @input="onUtilityInput"
                  >
                </div>
                <div class="g-col-12 g-col-md-6 g-col-lg-4">
                  <label :for="`color-${utility.id}`" class="form-label">Color</label>
                  <div class="input-group input-group-sm">
                    <input
                      :id="`color-${utility.id}`"
                      v-model="utility.color"
                      type="text"
                      class="form-control"
                      :class="{ 'is-invalid': data.errors.includes(`color-${utility.id}`) }"
                      title="Enter color hex code"
                      @input="onUtilityInput"
                    >
                    <button
                      class="btn btn-outline-primary dropdown-toggle"
                      type="button"
                      data-bs-toggle="dropdown"
                      data-bs-auto-close="outside"
                      aria-expanded="false"
                      aria-label="Open color picker"
                    >
                      <FontAwesomeIcon icon="fa-palette" />
                      <span
                        class="color-dot ms-1"
                        :class="{ 'color-dot-empty': !utility.color }"
                        :style="utility.color ? { backgroundColor: utility.color } : {}"
                      />
                    </button>
                    <div class="dropdown-menu dropdown-menu-end p-3">
                      <ChromePicker
                        :model-value="utility.color"
                        :disable-alpha="true"
                        :disable-fields="true"
                        @update:model-value="(color: unknown) => onColorPickerChange(utility, color)"
                      />
                    </div>
                  </div>
                </div>
                <div class="g-col-12 g-col-md-6 g-col-lg-2">
                  <label :for="`order-${utility.id}`" class="form-label">Order</label>
                  <input
                    :id="`order-${utility.id}`"
                    v-model.number="utility.order"
                    required
                    type="number"
                    class="form-control form-control-sm"
                    :class="{ 'is-invalid': data.errors.includes(`order-${utility.id}`) }"
                    @input="onUtilityInput"
                  >
                </div>
                <div class="g-col-12">
                  <div class="form-check">
                    <input
                      :id="`hidden-${utility.id}`"
                      v-model="utility.isHidden"
                      class="form-check-input"
                      type="checkbox"
                      @change="onUtilityInput"
                    >
                    <label :for="`hidden-${utility.id}`" class="form-check-label">Hidden</label>
                  </div>
                </div>
                <div class="g-col-12">
                  <div class="btn-toolbar">
                    <button class="btn btn-sm btn-primary me-2" @click="saveUtility(utility)">
                      Save
                    </button>
                    <button
                      v-if="utility.id"
                      class="btn btn-sm btn-danger ms-auto"
                      @click="deleteUtility(utility)"
                    >
                      Delete
                    </button>
                  </div>
                </div>
              </div>
            </div>
          </div>
        </div>
        <div v-if="data.utilities.length < 1" class="text-center mt-4">
          No utilities.
        </div>
        <div v-else-if="filteredUtilities.length < 1" class="text-center mt-4">
          No utilities match your search.
        </div>
      </div>
    </div>
  </div>
</template>

<style lang="scss" scoped>
.color-dot {
  display: inline-block;
  width: 14px;
  height: 14px;
  border-radius: 50%;
}

.color-dot-empty {
  border: 2px solid var(--bs-border-color);
}
</style>

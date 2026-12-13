<script lang="ts" setup>
import type {
  UtilityBillSaveItem,
  UtilityResponse,
} from '@/api/data-contracts';
import type { HttpResponse } from '@/api/http-client';
import { FontAwesomeIcon } from '@fortawesome/vue-fontawesome';
import { computed, onMounted, reactive, ref, watch } from 'vue';
import { useRoute, useRouter } from 'vue-router';
import AppPageHeading from '@/components/AppPageHeading.vue';
import useLatestRequest from '@/composables/useLatestRequest';
import useSaveShortcut from '@/composables/useSaveShortcut';
import useUnsavedChangesGuard from '@/composables/useUnsavedChangesGuard';
import ApiHelper from '@/models/ApiHelper';
import { toNumberOrNull } from '@/models/FormatHelper';
import ProblemDetailsHelper from '@/models/ProblemDetailsHelper';
import { formatCurrency, formatNumber, monthNames } from '@/models/UtilityFormatHelper';
import useMessageStore from '@/stores/messageStore';

interface BillCell {
  cost: number | string | null;
  usage: number | string | null;
  notes: string | null;
}

const messageStore = useMessageStore();
const route = useRoute();
const router = useRouter();
const api = ApiHelper.client;

const today = new Date();
const currentYear = today.getFullYear();
const currentMonth = today.getMonth() + 1;
const firstYear = currentYear - 15;
const yearChoices = Array.from({ length: currentYear - firstYear + 1 }, (_, i) => currentYear - i);

// The year lives in the URL only. Everything else (selector, grid, back button) follows it.
const year = computed(() => {
  const queryYear = Number(route.query.year);

  return Number.isInteger(queryYear) && queryYear >= firstYear && queryYear <= currentYear
    ? queryYear
    : currentYear;
});
const showNotes = ref(false);
const errors = ref<Array<string>>([]);

const data = reactive({
  utilities: [] as Array<UtilityResponse>,
  cells: {} as Record<string, BillCell>,
  originals: {} as Record<string, string>,
});

const months = monthNames.map((name, index) => ({ name, number: index + 1 }));

function cellKey(utilityId: number, month: number) {
  return `${utilityId}-${month}`;
}

function serializeCell(cell: BillCell) {
  return JSON.stringify({
    cost: toNumberOrNull(cell.cost),
    usage: toNumberOrNull(cell.usage),
    notes: (cell.notes || '').trim(),
  });
}

function isCellDirty(utilityId: number, month: number) {
  const key = cellKey(utilityId, month);
  const cell = data.cells[key];
  return !!cell && serializeCell(cell) !== data.originals[key];
}

const dirtyKeys = computed(() => Object.keys(data.cells).filter(key => serializeCell(data.cells[key]!) !== data.originals[key]));

const hasDirty = computed(() => dirtyKeys.value.length > 0);

useUnsavedChangesGuard(hasDirty);
useSaveShortcut(() => hasDirty.value
  ? saveAll()
  : undefined);

function isMonthDisabled(month: number) {
  // Allow entering up to one month ahead of the current month.
  return year.value === currentYear && month > currentMonth + 1;
}

function total(utilityId: number, field: 'cost' | 'usage') {
  const values = months
    .map(m => toNumberOrNull(data.cells[cellKey(utilityId, m.number)]?.[field]))
    .filter((v): v is number => v !== null);

  return values.length > 0
    ? values.reduce((sum, v) => sum + v, 0)
    : null;
}

function hasError(field: string, utilityId: number, month: number) {
  return errors.value.includes(`${field}-${cellKey(utilityId, month)}`);
}

// Lets notes be discovered without scrolling to their column.
function monthNotes(month: number) {
  return data.utilities
    .map(utility => ({
      name: utility.name,
      notes: (data.cells[cellKey(utility.id!, month)]?.notes || '').trim(),
    }))
    .filter(x => x.notes)
    .map(x => `${x.name}: ${x.notes}`)
    .join('\n');
}

const beginYearRequest = useLatestRequest();

async function loadYear() {
  const isLatest = beginYearRequest();

  try {
    const [utilitiesResponse, billsResponse] = await Promise.all([
      api().utilitiesGetActive(),
      api().utilityBillsGetYear({ year: year.value }),
    ]);

    if (!isLatest()) {
      return;
    }

    data.utilities = utilitiesResponse.data;

    const cells: Record<string, BillCell> = {};
    const originals: Record<string, string> = {};

    for (const utility of data.utilities) {
      for (const month of months) {
        const cell: BillCell = { cost: null, usage: null, notes: null };
        cells[cellKey(utility.id!, month.number)] = cell;
      }
    }

    for (const bill of billsResponse.data) {
      const cell = cells[cellKey(bill.utilityId!, bill.month!)];
      if (cell) {
        cell.cost = bill.cost ?? null;
        cell.usage = bill.usage ?? null;
        cell.notes = bill.notes ?? null;
      }
    }

    Object.entries(cells).forEach(([key, cell]) => {
      originals[key] = serializeCell(cell);
    });

    data.cells = cells;
    data.originals = originals;
    errors.value = [];
    // showNotes.value = Object.values(cells).some(cell => !!cell.notes);
  } catch (error) {
    messageStore.setApiFailureMessages(error as HttpResponse<unknown, unknown>);
  }
}

async function saveAll() {
  errors.value = [];

  const bills: Array<UtilityBillSaveItem> = dirtyKeys.value.map((key) => {
    const [utilityId, month] = key.split('-').map(Number);
    const cell = data.cells[key]!;
    const notes = (cell.notes || '').trim();

    return {
      utilityId: utilityId!,
      month: month!,
      cost: toNumberOrNull(cell.cost),
      usage: toNumberOrNull(cell.usage),
      notes: notes || null,
    };
  });

  try {
    const response = await api().utilityBillsSaveYear({ year: year.value, bills });
    await loadYear();

    if (response.data.message) {
      messageStore.setSuccessMessage(response.data.message);
    }
  } catch (error) {
    const response = error as HttpResponse<unknown, unknown>;
    messageStore.setApiFailureMessages(response);

    const failures = ProblemDetailsHelper.fieldFailuresFrom(response.error);
    errors.value = failures.map(x => x.uiHandle);
  }
}

function changeYear(newYear: number) {
  if (newYear === year.value || newYear > currentYear || newYear < firstYear) {
    return;
  }

  // The unsaved changes guard confirms before the route changes.
  router.push({
    query: newYear === currentYear
      ? {}
      : { year: newYear },
  });
}

function onYearSelect(event: Event) {
  const select = event.target as HTMLSelectElement;
  const selected = Number(select.value);
  // Snap back so the select still matches the year if the change is cancelled.
  select.value = String(year.value);
  changeYear(selected);
}

function focusNextRow(event: KeyboardEvent, utilityId: number, month: number, field: string) {
  event.preventDefault();

  for (let next = month + 1; next <= 12; next++) {
    const input = document.querySelector<HTMLInputElement>(`[data-cell="${field}-${cellKey(utilityId, next)}"]`);
    if (input && !input.disabled) {
      input.focus();
      input.select();
      return;
    }
  }
}

// The route also changes when leaving the page, so only reload while this page is still the route.
watch(year, () => {
  if (route.name === 'utilityBills') {
    loadYear();
  }
});

onMounted(loadYear);
</script>

<template>
  <div class="container-xxl">
    <AppPageHeading />
    <div class="mt-4">
      <div class="mt-2 d-flex flex-wrap align-items-center gap-2 mb-3">
        <button class="btn btn-primary" :disabled="!hasDirty" @click="saveAll()">
          Save All
        </button>
      </div>
      <div class="d-flex flex-wrap gap-2 align-items-center mb-3">
        <button
          class="btn btn-sm btn-outline-primary"
          aria-label="Previous year"
          :disabled="year <= firstYear"
          @click="changeYear(year - 1)"
        >
          &laquo;
        </button>
        <select
          class="form-select form-select-sm w-auto"
          aria-label="Year"
          :value="year"
          @change="onYearSelect"
        >
          <option v-for="y in yearChoices" :key="y" :value="y">
            {{ y }}
          </option>
        </select>
        <button
          class="btn btn-sm btn-outline-primary"
          aria-label="Next year"
          :disabled="year >= currentYear"
          @click="changeYear(year + 1)"
        >
          &raquo;
        </button>
        <button
          v-if="year !== currentYear"
          class="btn btn-outline-primary"
          @click="changeYear(currentYear)"
        >
          This year
        </button>
        <div class="form-check form-switch ms-2">
          <input
            id="showNotes"
            v-model="showNotes"
            class="form-check-input"
            type="checkbox"
            role="switch"
          >
          <label class="form-check-label" for="showNotes">Notes</label>
        </div>
      </div>
    </div>

    <div v-if="data.utilities.length < 1" class="text-center mt-4">
      No utilities yet.
      <router-link :to="{ name: 'utilitiesMain' }">
        Add a utility
      </router-link>
      to start entering bills.
    </div>

    <div v-else class="table-responsive mt-3">
      <table class="table table-sm table-bordered align-middle utility-grid">
        <thead>
          <tr>
            <th rowspan="2" class="month-col">
              Month
            </th>
            <th
              v-for="utility in data.utilities"
              :key="utility.id"
              :colspan="showNotes ? 3 : 2"
              class="text-center"
            >
              <span class="color-dot me-1" :style="{ backgroundColor: utility.color || 'transparent' }" />
              {{ utility.name }}
            </th>
          </tr>
          <tr>
            <template v-for="utility in data.utilities" :key="utility.id">
              <th class="text-center">
                Cost ($)
              </th>
              <th class="text-center">
                Usage ({{ utility.usageUnit }})
              </th>
              <th v-if="showNotes" class="text-center">
                Notes
              </th>
            </template>
          </tr>
        </thead>
        <tbody>
          <tr
            v-for="month in months"
            :key="month.number"
            :class="{ 'current-month': year === currentYear && month.number === currentMonth }"
          >
            <th class="month-col">
              {{ month.name }}
              <span v-if="monthNotes(month.number)" class="ms-1" :title="monthNotes(month.number)">
                <FontAwesomeIcon icon="fa-circle-info" class="text-primary" />
              </span>
            </th>
            <template v-for="utility in data.utilities" :key="utility.id">
              <td>
                <input
                  v-if="data.cells[cellKey(utility.id!, month.number)]"
                  v-model="data.cells[cellKey(utility.id!, month.number)]!.cost"
                  :data-cell="`cost-${cellKey(utility.id!, month.number)}`"
                  type="number"
                  step="0.01"
                  min="0"
                  inputmode="decimal"
                  class="form-control form-control-sm text-end"
                  :class="{
                    'is-invalid': hasError('cost', utility.id!, month.number),
                    'dirty': isCellDirty(utility.id!, month.number),
                  }"
                  :disabled="isMonthDisabled(month.number)"
                  :aria-label="`${utility.name} ${month.name} cost`"
                  @keydown.enter="focusNextRow($event, utility.id!, month.number, 'cost')"
                >
              </td>
              <td>
                <input
                  v-if="data.cells[cellKey(utility.id!, month.number)]"
                  v-model="data.cells[cellKey(utility.id!, month.number)]!.usage"
                  :data-cell="`usage-${cellKey(utility.id!, month.number)}`"
                  type="number"
                  step="0.01"
                  min="0"
                  inputmode="decimal"
                  class="form-control form-control-sm text-end"
                  :class="{
                    'is-invalid': hasError('usage', utility.id!, month.number),
                    'dirty': isCellDirty(utility.id!, month.number),
                  }"
                  :disabled="isMonthDisabled(month.number)"
                  :aria-label="`${utility.name} ${month.name} usage`"
                  @keydown.enter="focusNextRow($event, utility.id!, month.number, 'usage')"
                >
              </td>
              <td v-if="showNotes">
                <input
                  v-if="data.cells[cellKey(utility.id!, month.number)]"
                  v-model="data.cells[cellKey(utility.id!, month.number)]!.notes"
                  :data-cell="`notes-${cellKey(utility.id!, month.number)}`"
                  type="text"
                  maxlength="500"
                  class="form-control form-control-sm notes-input"
                  :class="{
                    'is-invalid': hasError('notes', utility.id!, month.number),
                    'dirty': isCellDirty(utility.id!, month.number),
                  }"
                  :disabled="isMonthDisabled(month.number)"
                  :aria-label="`${utility.name} ${month.name} notes`"
                  @keydown.enter="focusNextRow($event, utility.id!, month.number, 'notes')"
                >
              </td>
            </template>
          </tr>
        </tbody>
        <tfoot>
          <tr class="fw-bold">
            <th class="month-col">
              Total
            </th>
            <template v-for="utility in data.utilities" :key="utility.id">
              <td class="text-end">
                {{ formatCurrency(total(utility.id!, 'cost')) }}
              </td>
              <td class="text-end">
                {{ formatNumber(total(utility.id!, 'usage')) }}
              </td>
              <td v-if="showNotes" />
            </template>
          </tr>
        </tfoot>
      </table>
    </div>
  </div>
</template>

<style lang="scss" scoped>
.utility-grid {
  min-width: max-content;

  input {
    min-width: 6rem;
  }

  .notes-input {
    min-width: 12rem;
  }

  input.dirty {
    background-color: var(--bs-warning-bg-subtle);
  }

  .month-col {
    position: sticky;
    left: 0;
    z-index: 1;
    background-color: var(--bs-body-bg);
  }

  tr.current-month > * {
    --bs-table-bg-state: var(--bs-primary-bg-subtle);
  }
}

.color-dot {
  display: inline-block;
  width: 0.8rem;
  height: 0.8rem;
  border-radius: 50%;
  border: 1px solid var(--bs-border-color);
}
</style>

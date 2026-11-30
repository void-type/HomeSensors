<script lang="ts" setup>
import type { ChartData } from 'chart.js';
import type {
  UtilityMonthlyYearSeries,
  UtilityResponse,
  UtilityYearlyReportResponse,
  UtilityYearlyTotals,
} from '@/api/data-contracts';
import type { HttpResponse } from '@/api/http-client';
import { computed, onMounted, ref, shallowReactive, watch } from 'vue';
import AppPageHeading from '@/components/AppPageHeading.vue';
import UtilityChart from '@/components/UtilityChart.vue';
import useLatestRequest from '@/composables/useLatestRequest';
import ApiHelper from '@/models/ApiHelper';
import { formatCurrency, formatNumber, monthNames } from '@/models/UtilityFormatHelper';
import useMessageStore from '@/stores/messageStore';

const ALL_UTILITIES = 0;
const DEFAULT_YEAR_COUNT = 5;
const FALLBACK_UTILITY_COLOR = '#6c757d';
const yearPalette = [
  '#4e79a7',
  '#f28e2b',
  '#e15759',
  '#76b7b2',
  '#59a14f',
  '#edc948',
  '#b07aa1',
  '#ff9da7',
  '#9c755f',
  '#bab0ac',
  '#1f77b4',
  '#d62728',
];

const messageStore = useMessageStore();
const api = ApiHelper.client;

// Shallow so Chart.js receives plain API data. Reports are only ever replaced, never edited in place.
const data = shallowReactive({
  utilities: [] as Array<UtilityResponse>,
  monthly: [] as Array<UtilityMonthlyYearSeries>,
  yearly: null as UtilityYearlyReportResponse | null,
});

const selectedUtilityId = ref(ALL_UTILITIES);
const metric = ref<'cost' | 'usage'>('cost');
const selectedYears = ref<Array<number>>([]);
const sameMonthsOnly = ref(false);
const isMonthlyInitialized = ref(false);

const selectedUtility = computed(() => data.utilities.find(x => x.id === selectedUtilityId.value));
const isUsageAvailable = computed(() => selectedUtilityId.value !== ALL_UTILITIES);
const effectiveMetric = computed(() => (isUsageAvailable.value ? metric.value : 'cost'));

const monthlyYears = computed(() => data.monthly.map(x => x.year!));

function yearColor(year: number) {
  const index = monthlyYears.value.indexOf(year);
  return yearPalette[Math.max(index, 0) % yearPalette.length]!;
}

function utilityColor(utility: UtilityResponse | undefined) {
  return utility?.color || FALLBACK_UTILITY_COLOR;
}

const monthlyChartData = computed<ChartData<'line' | 'bar'>>(() => {
  const latestYear = Math.max(0, ...selectedYears.value);

  return {
    labels: monthNames,
    datasets: data.monthly
      .filter(series => selectedYears.value.includes(series.year!))
      .map((series) => {
        const color = yearColor(series.year!);

        return {
          label: String(series.year),
          data: (effectiveMetric.value === 'cost'
            ? series.cost
            : series.usage) ?? [],
          borderColor: color,
          backgroundColor: color,
          borderWidth: series.year === latestYear
            ? 4
            : 2,
          pointRadius: series.year === latestYear
            ? 4
            : 2,
          spanGaps: false,
          tension: 0.2,
        };
      }),
  };
});

const monthlyYAxisTitle = computed(() => effectiveMetric.value === 'cost'
  ? 'Cost ($)'
  : (selectedUtility.value?.usageUnit || 'Usage'));

const yearlyYears = computed<Array<UtilityYearlyTotals>>(() => data.yearly?.years || []);

const yearlyUtilities = computed(() => {
  const ids = new Set(yearlyYears.value.flatMap(y => (y.utilities || []).map(u => u.utilityId)));

  return data.utilities
    .filter(x => ids.has(x.id))
    .sort((a, b) => (a.order || 0) - (b.order || 0) || (a.name || '').localeCompare(b.name || ''));
});

const latestMonthName = computed(() => monthNames[(data.yearly?.latestMonth || 1) - 1]);

function yearLabel(year: UtilityYearlyTotals) {
  const expectedMonths = sameMonthsOnly.value
    ? data.yearly?.latestMonth || 12
    : 12;
  return (year.monthsWithData || 0) < expectedMonths
    ? `${year.year} (${year.monthsWithData} mo)`
    : String(year.year);
}

function utilityTotals(year: UtilityYearlyTotals, utilityId: number | undefined) {
  return year.utilities?.find(x => x.utilityId === utilityId);
}

const yearlyCostChartData = computed<ChartData<'line' | 'bar'>>(() => ({
  labels: yearlyYears.value.map(yearLabel),
  datasets: yearlyUtilities.value.map(utility => ({
    label: utility.name,
    data: yearlyYears.value.map(y => utilityTotals(y, utility.id)?.cost ?? null),
    backgroundColor: utilityColor(utility),
    borderColor: utilityColor(utility),
  })),
}));

const usageCharts = computed(() => yearlyUtilities.value
  .filter(utility => yearlyYears.value.some(y => utilityTotals(y, utility.id)?.usage != null))
  .map(utility => ({
    utility,
    chartData: {
      labels: yearlyYears.value.map(yearLabel),
      datasets: [
        {
          label: utility.name,
          data: yearlyYears.value.map(y => utilityTotals(y, utility.id)?.usage ?? null),
          backgroundColor: utilityColor(utility),
          borderColor: utilityColor(utility),
        },
      ],
    } as ChartData<'line' | 'bar'>,
  })));

async function loadUtilities() {
  const response = await api().utilitiesGetActive();
  data.utilities = response.data;
}

const beginMonthlyRequest = useLatestRequest();
const beginYearlyRequest = useLatestRequest();

async function loadMonthly() {
  const isLatest = beginMonthlyRequest();

  const response = await api().utilityBillsGetMonthlyReport({
    utilityId: selectedUtilityId.value === ALL_UTILITIES
      ? undefined
      : selectedUtilityId.value,
  });

  if (!isLatest()) {
    return;
  }

  data.monthly = response.data.years || [];

  if (!isMonthlyInitialized.value) {
    selectedYears.value = monthlyYears.value.slice(-DEFAULT_YEAR_COUNT);
    isMonthlyInitialized.value = true;
  }
}

async function loadYearly() {
  const isLatest = beginYearlyRequest();

  // The server reports the latest month with data regardless of the filter, so the first (unfiltered) load provides it.
  const throughMonth = sameMonthsOnly.value
    ? data.yearly?.latestMonth ?? undefined
    : undefined;

  const response = await api().utilityBillsGetYearlyReport({ throughMonth });

  if (isLatest()) {
    data.yearly = response.data;
  }
}

async function run(action: () => Promise<void>) {
  try {
    await action();
  } catch (error) {
    messageStore.setApiFailureMessages(error as HttpResponse<unknown, unknown>);
  }
}

function toggleYear(year: number) {
  selectedYears.value = selectedYears.value.includes(year)
    ? selectedYears.value.filter(y => y !== year)
    : [...selectedYears.value, year];
}

watch(selectedUtilityId, () => {
  if (!isUsageAvailable.value) {
    metric.value = 'cost';
  }

  return run(loadMonthly);
});
watch(sameMonthsOnly, () => run(loadYearly));

onMounted(() => run(async () => {
  await Promise.all([
    loadUtilities(),
    loadMonthly(),
    loadYearly(),
  ]);
}));
</script>

<template>
  <div class="container-xxl">
    <AppPageHeading />

    <section class="mt-4">
      <h2 class="h4">
        Month by month
      </h2>
      <div class="d-flex flex-wrap align-items-center gap-3 mb-3">
        <div>
          <label for="utilitySelect" class="form-label visually-hidden">Utility</label>
          <select id="utilitySelect" v-model.number="selectedUtilityId" class="form-select w-auto">
            <option :value="ALL_UTILITIES">
              All utilities (cost only)
            </option>
            <option v-for="utility in data.utilities" :key="utility.id" :value="utility.id">
              {{ utility.name }}
            </option>
          </select>
        </div>
        <div class="btn-group" role="group" aria-label="Metric">
          <input
            id="metricCost"
            v-model="metric"
            type="radio"
            class="btn-check"
            value="cost"
          >
          <label class="btn btn-outline-primary" for="metricCost">Cost</label>
          <input
            id="metricUsage"
            v-model="metric"
            type="radio"
            class="btn-check"
            value="usage"
            :disabled="!isUsageAvailable"
          >
          <label class="btn btn-outline-primary" for="metricUsage">Usage</label>
        </div>
      </div>
      <div class="d-flex flex-wrap gap-2 mb-3" role="group" aria-label="Years">
        <button
          v-for="year in monthlyYears"
          :key="year"
          type="button"
          class="btn btn-sm"
          :class="selectedYears.includes(year) ? 'btn-secondary' : 'btn-outline-secondary'"
          :aria-pressed="selectedYears.includes(year)"
          @click="toggleYear(year)"
        >
          <span class="year-dot me-1" :style="{ backgroundColor: yearColor(year) }" />
          {{ year }}
        </button>
      </div>
      <UtilityChart
        type="line"
        :chart-data="monthlyChartData"
        :value-format="effectiveMetric === 'cost' ? 'currency' : 'number'"
        :y-title="monthlyYAxisTitle"
      />
      <p v-if="monthlyYears.length < 1" class="text-center mt-3">
        No bills have been entered yet.
      </p>
    </section>

    <section class="mt-5">
      <h2 class="h4">
        Year over year
      </h2>
      <div class="form-check form-switch mb-3">
        <input
          id="sameMonthsOnly"
          v-model="sameMonthsOnly"
          class="form-check-input"
          type="checkbox"
          role="switch"
        >
        <label class="form-check-label" for="sameMonthsOnly">
          Compare the same months only (Jan&ndash;{{ latestMonthName }}) so partial years are comparable
        </label>
      </div>

      <h3 class="h5">
        Cost
      </h3>
      <UtilityChart
        type="bar"
        :chart-data="yearlyCostChartData"
        value-format="currency"
        y-title="Cost ($)"
        stacked
      />

      <div v-if="usageCharts.length > 0" class="mt-4">
        <h3 class="h5">
          Usage
        </h3>
        <div class="row g-3">
          <div v-for="chart in usageCharts" :key="chart.utility.id" class="col-12 col-lg-6">
            <h4 class="h6">
              {{ chart.utility.name }}
            </h4>
            <UtilityChart
              type="bar"
              :chart-data="chart.chartData"
              :y-title="chart.utility.usageUnit"
              :show-legend="false"
              :height="240"
            />
          </div>
        </div>
      </div>

      <div class="table-responsive mt-4">
        <table class="table table-sm table-striped align-middle">
          <thead>
            <tr>
              <th rowspan="2">
                Year
              </th>
              <th rowspan="2" class="text-end">
                Months
              </th>
              <th v-for="utility in yearlyUtilities" :key="utility.id" colspan="2" class="text-center">
                {{ utility.name }}
              </th>
              <th rowspan="2" class="text-end">
                Total cost
              </th>
            </tr>
            <tr>
              <template v-for="utility in yearlyUtilities" :key="utility.id">
                <th class="text-end">
                  Cost
                </th>
                <th class="text-end">
                  {{ utility.usageUnit }}
                </th>
              </template>
            </tr>
          </thead>
          <tbody>
            <tr v-for="year in yearlyYears" :key="year.year">
              <th>{{ year.year }}</th>
              <td class="text-end">
                {{ year.monthsWithData }}
              </td>
              <template v-for="utility in yearlyUtilities" :key="utility.id">
                <td class="text-end">
                  {{ formatCurrency(utilityTotals(year, utility.id)?.cost) }}
                </td>
                <td class="text-end">
                  {{ formatNumber(utilityTotals(year, utility.id)?.usage) }}
                </td>
              </template>
              <td class="text-end fw-bold">
                {{ formatCurrency(year.totalCost) }}
              </td>
            </tr>
          </tbody>
        </table>
      </div>
    </section>
  </div>
</template>

<style lang="scss" scoped>
.year-dot {
  display: inline-block;
  width: 0.7rem;
  height: 0.7rem;
  border-radius: 50%;
}
</style>

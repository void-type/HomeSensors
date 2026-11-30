<script lang="ts" setup>
import type { ChartData, ChartOptions, TooltipItem } from 'chart.js';
import { Chart, registerables } from 'chart.js';
import { storeToRefs } from 'pinia';
import { onBeforeUnmount, onMounted, ref, watch } from 'vue';
import { formatCurrency, formatNumber } from '@/models/UtilityFormatHelper';
import useAppStore from '@/stores/appStore';

const props = withDefaults(defineProps<{
  type: 'line' | 'bar';
  chartData: ChartData<'line' | 'bar'>;
  valueFormat?: 'currency' | 'number';
  yTitle?: string;
  stacked?: boolean;
  showLegend?: boolean;
  height?: number;
}>(), {
  valueFormat: 'number',
  yTitle: '',
  stacked: false,
  showLegend: true,
  height: 320,
});

Chart.register(...registerables);

const { useDarkMode } = storeToRefs(useAppStore());

const canvas = ref<HTMLCanvasElement | null>(null);
let chart: Chart | null = null;

function formatValue(value: number | null | undefined) {
  return props.valueFormat === 'currency'
    ? formatCurrency(value)
    : formatNumber(value);
}

function buildOptions(textColor: string, gridColor: string): ChartOptions {
  return {
    responsive: true,
    maintainAspectRatio: false,
    animation: false,
    color: textColor,
    interaction: { mode: 'index', intersect: false },
    plugins: {
      legend: {
        display: props.showLegend,
        labels: { color: textColor },
      },
      tooltip: {
        callbacks: {
          label: (item: TooltipItem<'line' | 'bar'>) => {
            const value = item.parsed.y;
            return `${item.dataset.label}: ${value === null
              ? 'No data'
              : formatValue(value)}`;
          },
          footer: (items: Array<TooltipItem<'line' | 'bar'>>) => {
            if (!props.stacked || items.length < 2) {
              return '';
            }

            const sum = items.reduce((acc, item) => acc + (item.parsed.y ?? 0), 0);
            return `Total: ${formatValue(sum)}`;
          },
        },
      },
    },
    scales: {
      x: {
        stacked: props.stacked,
        ticks: { color: textColor },
        grid: { color: gridColor },
      },
      y: {
        stacked: props.stacked,
        beginAtZero: true,
        ticks: {
          color: textColor,
          callback: value => formatValue(Number(value)),
        },
        grid: { color: gridColor },
        title: {
          display: !!props.yTitle,
          text: props.yTitle,
          color: textColor,
        },
      },
    },
  };
}

function render() {
  chart?.destroy();
  chart = null;

  if (!canvas.value) {
    return;
  }

  const style = getComputedStyle(document.documentElement);
  const textColor = style.getPropertyValue('--bs-body-color').trim() || '#212529';
  const gridColor = style.getPropertyValue('--bs-border-color').trim() || '#dee2e6';

  chart = new Chart(canvas.value, {
    type: props.type,
    data: props.chartData,
    options: buildOptions(textColor, gridColor),
  });
}

onMounted(render);

onBeforeUnmount(() => {
  chart?.destroy();
  chart = null;
});

watch(
  () => [
    props.chartData,
    props.type,
    props.valueFormat,
    props.yTitle,
    props.stacked,
    props.showLegend,
  ],
  render,
);

// Post flush so the theme attribute has been applied before reading colors.
watch(useDarkMode, render, { flush: 'post' });
</script>

<template>
  <div class="utility-chart" :style="{ height: `${height}px` }">
    <canvas ref="canvas" />
  </div>
</template>

<style lang="scss" scoped>
.utility-chart {
  position: relative;
  width: 100%;
}
</style>

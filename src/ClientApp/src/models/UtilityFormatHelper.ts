export const monthNames = [
  'Jan',
  'Feb',
  'Mar',
  'Apr',
  'May',
  'Jun',
  'Jul',
  'Aug',
  'Sep',
  'Oct',
  'Nov',
  'Dec',
];

const currencyFormat = new Intl.NumberFormat(undefined, { style: 'currency', currency: 'USD' });
const numberFormat = new Intl.NumberFormat(undefined, { maximumFractionDigits: 2 });

export function formatCurrency(value: number | null | undefined) {
  return value === null || typeof value === 'undefined'
    ? ''
    : currencyFormat.format(value);
}

export function formatNumber(value: number | null | undefined) {
  return value === null || typeof value === 'undefined'
    ? ''
    : numberFormat.format(value);
}

import { config as fontAwesomeConfig, library } from '@fortawesome/fontawesome-svg-core';
import {
  faAngleLeft,
  faAngleRight,
  faAnglesLeft,
  faAnglesRight,
  faArrowUp,
  faArrowUpRightFromSquare,
  faBatteryQuarter,
  faBellSlash,
  faCircleInfo,
  faClock,
  faFilter,
  faFire,
  faMoon,
  faPalette,
  faRightFromBracket,
  faSearch,
  faSnowflake,
  faTemperatureFull,
  faUser,
} from '@fortawesome/free-solid-svg-icons';
import { createPinia } from 'pinia';
import { DatePicker, setupCalendar } from 'v-calendar';
import { createApp } from 'vue';
import router from '@/router';
import App from './App.vue';
import 'bootstrap';
import 'vue-color/style.css';

// Prevents inline styling to appease CSP.
fontAwesomeConfig.autoAddCss = false;

library.add(
  faAngleLeft,
  faAngleRight,
  faAnglesLeft,
  faAnglesRight,
  faArrowUp,
  faArrowUpRightFromSquare,
  faBatteryQuarter,
  faBellSlash,
  faCircleInfo,
  faClock,
  faFilter,
  faFire,
  faMoon,
  faPalette,
  faRightFromBracket,
  faSearch,
  faSnowflake,
  faTemperatureFull,
  faUser,
);

const app = createApp(App);

app
  .use(setupCalendar, {})
  .component('VDatePicker', DatePicker)
  .use(createPinia())
  .use(router)
  .mount('#app');

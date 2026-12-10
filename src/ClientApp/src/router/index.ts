import { Collapse } from 'bootstrap';
import { createRouter, createWebHistory } from 'vue-router';
import OffcanvasHelper from '@/models/OffcanvasHelper';
import RouterHelper from '@/models/RouterHelper';
import useMessageStore from '@/stores/messageStore';

const router = createRouter({
  scrollBehavior(to, from, savedPosition) {
    if (to.name && to.name === from.name
      && to.query.page === from.query.page) {
      return false;
    }

    if (to.hash) {
      document.getElementById(to.hash.slice(1))?.focus();
      return {
        el: to.hash,
        behavior: 'instant',
      };
    }

    if (savedPosition) {
      savedPosition.behavior = 'instant';
      return savedPosition;
    }

    document.getElementById('app')?.focus();

    return {
      el: '#app',
      behavior: 'instant',
    };
  },
  history: createWebHistory(import.meta.env.BASE_URL),
  linkActiveClass: 'active',
  linkExactActiveClass: 'active',
  routes: [
    {
      path: '/',
      name: 'home',
      component: () => import('@/pages/CurrentTemperaturesPage.vue'),
      meta: { title: 'Current Temperatures' },
    },
    {
      path: '/time-series',
      name: 'timeSeries',
      component: () => import('@/pages/TimeSeriesPage.vue'),
      props: (route) => {
        return {
          startDate: route.query.start
            ? new Date(route.query.start as string)
            : undefined,
          endDate: route.query.end
            ? new Date(route.query.end as string)
            : undefined,
          showHumidity: route.query.humidity === 'true',
          locationIds: route.query.locationIds,
          hideHvacActions: route.query.hideHvacActions === 'true',
        };
      },
      meta: { title: 'Time Series' },
    },
    {
      path: '/temperature-devices',
      name: 'temperatureDevicesMain',
      component: () => import('@/pages/TemperatureDevicesPage.vue'),
      meta: { title: 'Temperature Devices' },
    },
    {
      path: '/temperature-locations',
      name: 'temperatureLocationsMain',
      component: () => import('@/pages/TemperatureLocationsPage.vue'),
      meta: { title: 'Temperature Locations' },
    },
    {
      path: '/categories',
      name: 'categoriesMain',
      component: () => import('@/pages/CategoriesPage.vue'),
      meta: { title: 'Categories' },
    },
    {
      path: '/mqtt-discovery',
      name: 'mqttDiscovery',
      component: () => import('@/pages/MqttDiscoveryPage.vue'),
      props: (route) => {
        const topics = route.query.topic;

        if (!topics) {
          return {};
        }

        return {
          topics: Array.isArray(topics)
            ? topics
            : [topics],
        };
      },
      meta: { title: 'MQTT Discovery' },
    },
    {
      path: '/water-leak-devices',
      name: 'waterLeakDevicesMain',
      component: () => import('@/pages/WaterLeakDevicesPage.vue'),
      meta: { title: 'Water Leak Devices' },
    },
    {
      path: '/email-recipients',
      name: 'emailRecipientsMain',
      component: () => import('@/pages/EmailRecipientsPage.vue'),
      meta: { title: 'Email Recipients' },
    },
    {
      path: '/users',
      name: 'usersMain',
      component: () => import('@/pages/UsersPage.vue'),
      meta: { title: 'Users' },
    },
    {
      path: '/api-keys',
      name: 'apiKeysMain',
      component: () => import('@/pages/ApiKeysPage.vue'),
      meta: { title: 'API Keys' },
    },
    {
      path: '/camera-snapshots',
      name: 'cameraSnapshots',
      component: () => import('@/pages/CameraSnapshotsPage.vue'),
      meta: { title: 'Camera Snapshots' },
    },
    {
      path: '/cameras',
      name: 'camerasMain',
      component: () => import('@/pages/CamerasPage.vue'),
      meta: { title: 'Cameras' },
    },
    {
      path: '/utilities',
      name: 'utilities',
      component: () => import('@/pages/UtilityGraphsPage.vue'),
      meta: { title: 'Utilities' },
    },
    {
      path: '/utility-bills',
      name: 'utilityBills',
      component: () => import('@/pages/UtilityBillsPage.vue'),
      meta: { title: 'Utility Bills' },
    },
    {
      path: '/utility-admin',
      name: 'utilitiesMain',
      component: () => import('@/pages/UtilitiesPage.vue'),
      meta: { title: 'Utility Setup' },
    },
    {
      path: '/:pathMatch(.*)*',
      redirect: { name: 'home' },
      meta: { title: 'Current Temperatures' },
    },
  ],
});

router.beforeEach((to, from, next) => {
  const messageStore = useMessageStore();
  messageStore.clearMessages();

  // Close any open offcanvas (e.g. mobile filter flyouts) when actually leaving a page.
  // This must happen before the page unmounts so Bootstrap can properly remove its backdrop.
  if (to.name !== from.name) {
    OffcanvasHelper.closeAllOpen();
  }

  next();
});

router.afterEach((to) => {
  Collapse.getOrCreateInstance('#navbar-menu', { toggle: false }).hide();

  RouterHelper.setTitle(to);
});

export default router;

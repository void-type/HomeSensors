<script lang="ts" setup></script>

<template>
  <ul class="navbar-nav">
    <li class="nav-item">
      <router-link :to="{ name: 'home' }" class="nav-link">
        Current
      </router-link>
    </li>
    <li class="nav-item">
      <router-link :to="{ name: 'timeSeries' }" class="nav-link">
        Time Series
      </router-link>
    </li>
    <li class="nav-item">
      <router-link :to="{ name: 'cameraSnapshots' }" class="nav-link">
        Snapshots
      </router-link>
    </li>
    <li class="nav-item">
      <router-link :to="{ name: 'utilities' }" class="nav-link">
        Utilities
      </router-link>
    </li>
    <li class="nav-item dropdown">
      <a
        id="administrationDropdown"
        class="nav-link dropdown-toggle"
        href="#"
        role="button"
        data-bs-toggle="dropdown"
        aria-expanded="false"
      >
        Admin
      </a>
      <ul class="dropdown-menu" aria-labelledby="administrationDropdown">
        <li>
          <router-link :to="{ name: 'categoriesMain' }" class="dropdown-item">
            Categories
          </router-link>
        </li>
        <li><hr class="dropdown-divider"></li>
        <li>
          <router-link :to="{ name: 'temperatureLocationsMain' }" class="dropdown-item">
            Temperature Locations
          </router-link>
        </li>
        <li><hr class="dropdown-divider"></li>
        <li>
          <router-link :to="{ name: 'temperatureDevicesMain' }" class="dropdown-item">
            Temperature Devices
          </router-link>
        </li>
        <li><hr class="dropdown-divider"></li>
        <li>
          <router-link :to="{ name: 'waterLeakDevicesMain' }" class="dropdown-item">
            Water Leak Devices
          </router-link>
        </li>
        <li><hr class="dropdown-divider"></li>
        <li>
          <router-link :to="{ name: 'emailRecipientsMain' }" class="dropdown-item">
            Email Recipients
          </router-link>
        </li>
        <li><hr class="dropdown-divider"></li>
        <li class="nav-item">
          <router-link :to="{ name: 'mqttDiscovery' }" class="dropdown-item">
            MQTT
          </router-link>
        </li>
        <li><hr class="dropdown-divider"></li>
        <li>
          <router-link :to="{ name: 'utilitiesMain' }" class="dropdown-item">
            Utility Setup
          </router-link>
        </li>
        <li><hr class="dropdown-divider"></li>
        <li>
          <router-link :to="{ name: 'utilityBills' }" class="dropdown-item">
            Utility Bills
          </router-link>
        </li>
        <li><hr class="dropdown-divider"></li>
        <li>
          <router-link :to="{ name: 'camerasMain' }" class="dropdown-item">
            Cameras
          </router-link>
        </li>
      </ul>
    </li>
  </ul>
</template>

<style lang="scss" scoped></style>

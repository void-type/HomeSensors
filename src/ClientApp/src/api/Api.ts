/*
 * ---------------------------------------------------------------
 * ## THIS FILE WAS GENERATED VIA SWAGGER-TYPESCRIPT-API        ##
 * ##                                                           ##
 * ## AUTHOR: acacode                                           ##
 * ## SOURCE: https://github.com/acacode/swagger-typescript-api ##
 * ---------------------------------------------------------------
 */

import type {ApiKeyCreateRequest,
  ApiKeyCreateResponse,
  ApiKeyResponse,
  ApiKeysDeleteParams,
  AppVersion,
  CameraResponse,
  CameraSaveRequest,
  CamerasDeleteParams,
  CameraSnapshot,
  CameraSnapshotsGetOriginalParams,
  CameraSnapshotsGetThumbnailParams,
  CameraSnapshotsGetTimelineParams,
  CameraSnapshotsUploadOriginalParams,
  CategoriesDeleteParams,
  CategoryResponse,
  CategorySaveRequest,
  EmailRecipientResponse,
  EmailRecipientSaveRequest,
  EmailRecipientsDeleteParams,
  EntityMessageOfInteger,
  EntityMessageOfLong,
  EntityMessageOfString,
  ProblemDetails,
  TemperatureCheckLimitResponse,
  TemperatureDeviceResponse,
  TemperatureDeviceSaveRequest,
  TemperatureDevicesDeleteParams,
  TemperatureLocationResponse,
  TemperatureLocationSaveRequest,
  TemperatureLocationsCheckLimitsParams,
  TemperatureLocationsDeleteParams,
  TemperatureReadingResponse,
  TemperatureReadingsGetCurrentReadingForLocationParams,
  TemperatureTimeSeriesRequest,
  TemperatureTimeSeriesResponse,
  UserResponse,
  UserSaveRequest,
  UsersDeleteParams,
  UtilitiesDeleteParams,
  UtilityBillResponse,
  UtilityBillsGetMonthlyReportParams,
  UtilityBillsGetYearlyReportParams,
  UtilityBillsGetYearParams,
  UtilityBillYearSaveRequest,
  UtilityMonthlyReportResponse,
  UtilityResponse,
  UtilitySaveRequest,
  UtilityYearlyReportResponse,
  ValidationProblemDetails,
  WaterLeakDeviceResponse,
  WaterLeakDeviceSaveRequest,
  WaterLeakDevicesDeleteParams,
  WebClientInfo,} from "./data-contracts";
import { ContentType, HttpClient } from "./http-client";
import type { RequestParams } from "./http-client";

export class Api<
  SecurityDataType = unknown,
> extends HttpClient<SecurityDataType> {
  /**
   * No description
   *
   * @tags ApiKeys
   * @name ApiKeysGetAll
   * @request GET:/api/api-keys
   * @response `200` `(ApiKeyResponse)[]`
   * @response `400` `ValidationProblemDetails`
   * @response `500` `ProblemDetails`
   */
  apiKeysGetAll = (params: RequestParams = {}) =>
    this.request<ApiKeyResponse[], ValidationProblemDetails | ProblemDetails>({
      path: `/api/api-keys`,
      method: "GET",
      format: "json",
      ...params,
    });
  /**
   * No description
   *
   * @tags ApiKeys
   * @name ApiKeysCreate
   * @summary Create an API key. The response has the only copy of the key.
   * @request POST:/api/api-keys
   * @response `200` `ApiKeyCreateResponse`
   * @response `400` `ValidationProblemDetails`
   * @response `500` `ProblemDetails`
   */
  apiKeysCreate = (data: ApiKeyCreateRequest, params: RequestParams = {}) =>
    this.request<
      ApiKeyCreateResponse,
      ValidationProblemDetails | ProblemDetails
    >({
      path: `/api/api-keys`,
      method: "POST",
      body: data,
      type: ContentType.Json,
      format: "json",
      ...params,
    });
  /**
   * No description
   *
   * @tags ApiKeys
   * @name ApiKeysDelete
   * @summary Delete an API key. Callers using it stop working immediately.
   * @request DELETE:/api/api-keys/{id}
   * @response `200` `EntityMessageOfLong`
   * @response `400` `ValidationProblemDetails`
   * @response `500` `ProblemDetails`
   */
  apiKeysDelete = ({ id }: ApiKeysDeleteParams, params: RequestParams = {}) =>
    this.request<
      EntityMessageOfLong,
      ValidationProblemDetails | ProblemDetails
    >({
      path: `/api/api-keys/${id}`,
      method: "DELETE",
      format: "json",
      ...params,
    });
  /**
   * No description
   *
   * @tags App
   * @name AppGetInfo
   * @summary Get information to bootstrap the SPA client like application name and user data.
   * @request GET:/api/app/info
   * @response `200` `WebClientInfo`
   * @response `400` `ValidationProblemDetails`
   * @response `500` `ProblemDetails`
   */
  appGetInfo = (params: RequestParams = {}) =>
    this.request<WebClientInfo, ValidationProblemDetails | ProblemDetails>({
      path: `/api/app/info`,
      method: "GET",
      format: "json",
      ...params,
    });
  /**
   * No description
   *
   * @tags App
   * @name AppGetVersion
   * @summary Get the version of the application.
   * @request GET:/api/app/version
   * @response `200` `AppVersion`
   * @response `400` `ValidationProblemDetails`
   * @response `500` `ProblemDetails`
   */
  appGetVersion = (params: RequestParams = {}) =>
    this.request<AppVersion, ValidationProblemDetails | ProblemDetails>({
      path: `/api/app/version`,
      method: "GET",
      format: "json",
      ...params,
    });
  /**
   * No description
   *
   * @tags Cameras
   * @name CamerasGetAll
   * @request GET:/api/cameras/all
   * @response `200` `(CameraResponse)[]`
   * @response `400` `ValidationProblemDetails`
   * @response `500` `ProblemDetails`
   */
  camerasGetAll = (params: RequestParams = {}) =>
    this.request<CameraResponse[], ValidationProblemDetails | ProblemDetails>({
      path: `/api/cameras/all`,
      method: "GET",
      format: "json",
      ...params,
    });
  /**
   * No description
   *
   * @tags Cameras
   * @name CamerasSave
   * @request POST:/api/cameras
   * @response `200` `EntityMessageOfLong`
   * @response `400` `ValidationProblemDetails`
   * @response `500` `ProblemDetails`
   */
  camerasSave = (data: CameraSaveRequest, params: RequestParams = {}) =>
    this.request<
      EntityMessageOfLong,
      ValidationProblemDetails | ProblemDetails
    >({
      path: `/api/cameras`,
      method: "POST",
      body: data,
      type: ContentType.Json,
      format: "json",
      ...params,
    });
  /**
   * No description
   *
   * @tags Cameras
   * @name CamerasDelete
   * @request DELETE:/api/cameras/{id}
   * @response `200` `EntityMessageOfLong`
   * @response `400` `ValidationProblemDetails`
   * @response `500` `ProblemDetails`
   */
  camerasDelete = ({ id }: CamerasDeleteParams, params: RequestParams = {}) =>
    this.request<
      EntityMessageOfLong,
      ValidationProblemDetails | ProblemDetails
    >({
      path: `/api/cameras/${id}`,
      method: "DELETE",
      format: "json",
      ...params,
    });
  /**
   * No description
   *
   * @tags CameraSnapshots
   * @name CameraSnapshotsGetTimeline
   * @request GET:/api/camera-snapshots/{cameraId}/timeline
   * @response `200` `(CameraSnapshot)[]`
   * @response `400` `ValidationProblemDetails`
   * @response `500` `ProblemDetails`
   */
  cameraSnapshotsGetTimeline = (
    { cameraId, ...query }: CameraSnapshotsGetTimelineParams,
    params: RequestParams = {},
  ) =>
    this.request<CameraSnapshot[], ValidationProblemDetails | ProblemDetails>({
      path: `/api/camera-snapshots/${cameraId}/timeline`,
      method: "GET",
      query: query,
      format: "json",
      ...params,
    });
  /**
   * No description
   *
   * @tags CameraSnapshots
   * @name CameraSnapshotsGetThumbnail
   * @request GET:/api/camera-snapshots/{cameraId}/thumbnail/{fileName}
   * @response `200` `File`
   * @response `400` `ValidationProblemDetails`
   * @response `404` `ProblemDetails`
   * @response `500` `ProblemDetails`
   */
  cameraSnapshotsGetThumbnail = (
    { cameraId, fileName, ...query }: CameraSnapshotsGetThumbnailParams,
    params: RequestParams = {},
  ) =>
    this.request<Blob, ValidationProblemDetails | ProblemDetails>({
      path: `/api/camera-snapshots/${cameraId}/thumbnail/${fileName}`,
      method: "GET",
      query: query,
      ...params,
    });
  /**
   * No description
   *
   * @tags CameraSnapshots
   * @name CameraSnapshotsGetOriginal
   * @request GET:/api/camera-snapshots/{cameraId}/original/{fileName}
   * @response `200` `File`
   * @response `400` `ValidationProblemDetails`
   * @response `404` `ProblemDetails`
   * @response `500` `ProblemDetails`
   */
  cameraSnapshotsGetOriginal = (
    { cameraId, fileName }: CameraSnapshotsGetOriginalParams,
    params: RequestParams = {},
  ) =>
    this.request<Blob, ValidationProblemDetails | ProblemDetails>({
      path: `/api/camera-snapshots/${cameraId}/original/${fileName}`,
      method: "GET",
      ...params,
    });
  /**
   * No description
   *
   * @tags CameraSnapshots
   * @name CameraSnapshotsUploadOriginal
   * @request POST:/api/camera-snapshots/{cameraId}/upload
   * @response `200` `EntityMessageOfString`
   * @response `400` `ValidationProblemDetails`
   * @response `500` `ProblemDetails`
   */
  cameraSnapshotsUploadOriginal = (
    { cameraId }: CameraSnapshotsUploadOriginalParams,
    data: {
      /** @format binary */
      file?: File | null;
      timestamp?: string | null;
    },
    params: RequestParams = {},
  ) =>
    this.request<
      EntityMessageOfString,
      ValidationProblemDetails | ProblemDetails
    >({
      path: `/api/camera-snapshots/${cameraId}/upload`,
      method: "POST",
      body: data,
      type: ContentType.FormData,
      format: "json",
      ...params,
    });
  /**
   * No description
   *
   * @tags Categories
   * @name CategoriesGetAll
   * @request GET:/api/categories/all
   * @response `200` `(CategoryResponse)[]`
   * @response `400` `ValidationProblemDetails`
   * @response `500` `ProblemDetails`
   */
  categoriesGetAll = (params: RequestParams = {}) =>
    this.request<CategoryResponse[], ValidationProblemDetails | ProblemDetails>(
      {
        path: `/api/categories/all`,
        method: "GET",
        format: "json",
        ...params,
      },
    );
  /**
   * No description
   *
   * @tags Categories
   * @name CategoriesSave
   * @request POST:/api/categories
   * @response `200` `EntityMessageOfLong`
   * @response `400` `ValidationProblemDetails`
   * @response `500` `ProblemDetails`
   */
  categoriesSave = (data: CategorySaveRequest, params: RequestParams = {}) =>
    this.request<
      EntityMessageOfLong,
      ValidationProblemDetails | ProblemDetails
    >({
      path: `/api/categories`,
      method: "POST",
      body: data,
      type: ContentType.Json,
      format: "json",
      ...params,
    });
  /**
   * No description
   *
   * @tags Categories
   * @name CategoriesDelete
   * @request DELETE:/api/categories/{id}
   * @response `200` `EntityMessageOfLong`
   * @response `400` `ValidationProblemDetails`
   * @response `500` `ProblemDetails`
   */
  categoriesDelete = (
    { id }: CategoriesDeleteParams,
    params: RequestParams = {},
  ) =>
    this.request<
      EntityMessageOfLong,
      ValidationProblemDetails | ProblemDetails
    >({
      path: `/api/categories/${id}`,
      method: "DELETE",
      format: "json",
      ...params,
    });
  /**
   * No description
   *
   * @tags EmailRecipients
   * @name EmailRecipientsGetAll
   * @request GET:/api/email-recipients/all
   * @response `200` `(EmailRecipientResponse)[]`
   * @response `400` `ValidationProblemDetails`
   * @response `500` `ProblemDetails`
   */
  emailRecipientsGetAll = (params: RequestParams = {}) =>
    this.request<
      EmailRecipientResponse[],
      ValidationProblemDetails | ProblemDetails
    >({
      path: `/api/email-recipients/all`,
      method: "GET",
      format: "json",
      ...params,
    });
  /**
   * No description
   *
   * @tags EmailRecipients
   * @name EmailRecipientsSave
   * @request POST:/api/email-recipients
   * @response `200` `EntityMessageOfLong`
   * @response `400` `ValidationProblemDetails`
   * @response `500` `ProblemDetails`
   */
  emailRecipientsSave = (
    data: EmailRecipientSaveRequest,
    params: RequestParams = {},
  ) =>
    this.request<
      EntityMessageOfLong,
      ValidationProblemDetails | ProblemDetails
    >({
      path: `/api/email-recipients`,
      method: "POST",
      body: data,
      type: ContentType.Json,
      format: "json",
      ...params,
    });
  /**
   * No description
   *
   * @tags EmailRecipients
   * @name EmailRecipientsDelete
   * @request DELETE:/api/email-recipients/{id}
   * @response `200` `EntityMessageOfLong`
   * @response `400` `ValidationProblemDetails`
   * @response `500` `ProblemDetails`
   */
  emailRecipientsDelete = (
    { id }: EmailRecipientsDeleteParams,
    params: RequestParams = {},
  ) =>
    this.request<
      EntityMessageOfLong,
      ValidationProblemDetails | ProblemDetails
    >({
      path: `/api/email-recipients/${id}`,
      method: "DELETE",
      format: "json",
      ...params,
    });
  /**
   * No description
   *
   * @tags TemperatureDevices
   * @name TemperatureDevicesGetAll
   * @request GET:/api/temperature-devices/all
   * @response `200` `(TemperatureDeviceResponse)[]`
   * @response `400` `ValidationProblemDetails`
   * @response `500` `ProblemDetails`
   */
  temperatureDevicesGetAll = (params: RequestParams = {}) =>
    this.request<
      TemperatureDeviceResponse[],
      ValidationProblemDetails | ProblemDetails
    >({
      path: `/api/temperature-devices/all`,
      method: "GET",
      format: "json",
      ...params,
    });
  /**
   * No description
   *
   * @tags TemperatureDevices
   * @name TemperatureDevicesSave
   * @request POST:/api/temperature-devices
   * @response `200` `EntityMessageOfLong`
   * @response `400` `ValidationProblemDetails`
   * @response `500` `ProblemDetails`
   */
  temperatureDevicesSave = (
    data: TemperatureDeviceSaveRequest,
    params: RequestParams = {},
  ) =>
    this.request<
      EntityMessageOfLong,
      ValidationProblemDetails | ProblemDetails
    >({
      path: `/api/temperature-devices`,
      method: "POST",
      body: data,
      type: ContentType.Json,
      format: "json",
      ...params,
    });
  /**
   * No description
   *
   * @tags TemperatureDevices
   * @name TemperatureDevicesDelete
   * @request DELETE:/api/temperature-devices/{id}
   * @response `200` `EntityMessageOfLong`
   * @response `400` `ValidationProblemDetails`
   * @response `500` `ProblemDetails`
   */
  temperatureDevicesDelete = (
    { id }: TemperatureDevicesDeleteParams,
    params: RequestParams = {},
  ) =>
    this.request<
      EntityMessageOfLong,
      ValidationProblemDetails | ProblemDetails
    >({
      path: `/api/temperature-devices/${id}`,
      method: "DELETE",
      format: "json",
      ...params,
    });
  /**
   * No description
   *
   * @tags TemperatureLocations
   * @name TemperatureLocationsGetAll
   * @request GET:/api/temperature-locations/all
   * @response `200` `(TemperatureLocationResponse)[]`
   * @response `400` `ValidationProblemDetails`
   * @response `500` `ProblemDetails`
   */
  temperatureLocationsGetAll = (params: RequestParams = {}) =>
    this.request<
      TemperatureLocationResponse[],
      ValidationProblemDetails | ProblemDetails
    >({
      path: `/api/temperature-locations/all`,
      method: "GET",
      format: "json",
      ...params,
    });
  /**
   * No description
   *
   * @tags TemperatureLocations
   * @name TemperatureLocationsCheckLimits
   * @request GET:/api/temperature-locations/check-limits
   * @response `200` `(TemperatureCheckLimitResponse)[]`
   * @response `400` `ValidationProblemDetails`
   * @response `500` `ProblemDetails`
   */
  temperatureLocationsCheckLimits = (
    query: TemperatureLocationsCheckLimitsParams = {},
    params: RequestParams = {},
  ) =>
    this.request<
      TemperatureCheckLimitResponse[],
      ValidationProblemDetails | ProblemDetails
    >({
      path: `/api/temperature-locations/check-limits`,
      method: "GET",
      query: query,
      format: "json",
      ...params,
    });
  /**
   * No description
   *
   * @tags TemperatureLocations
   * @name TemperatureLocationsSave
   * @request POST:/api/temperature-locations
   * @response `200` `EntityMessageOfLong`
   * @response `400` `ValidationProblemDetails`
   * @response `500` `ProblemDetails`
   */
  temperatureLocationsSave = (
    data: TemperatureLocationSaveRequest,
    params: RequestParams = {},
  ) =>
    this.request<
      EntityMessageOfLong,
      ValidationProblemDetails | ProblemDetails
    >({
      path: `/api/temperature-locations`,
      method: "POST",
      body: data,
      type: ContentType.Json,
      format: "json",
      ...params,
    });
  /**
   * No description
   *
   * @tags TemperatureLocations
   * @name TemperatureLocationsDelete
   * @request DELETE:/api/temperature-locations/{id}
   * @response `200` `EntityMessageOfLong`
   * @response `400` `ValidationProblemDetails`
   * @response `500` `ProblemDetails`
   */
  temperatureLocationsDelete = (
    { id }: TemperatureLocationsDeleteParams,
    params: RequestParams = {},
  ) =>
    this.request<
      EntityMessageOfLong,
      ValidationProblemDetails | ProblemDetails
    >({
      path: `/api/temperature-locations/${id}`,
      method: "DELETE",
      format: "json",
      ...params,
    });
  /**
   * No description
   *
   * @tags TemperatureReadings
   * @name TemperatureReadingsGetCurrentReadings
   * @request GET:/api/temperature-readings/current
   * @response `200` `(TemperatureReadingResponse)[]`
   * @response `400` `ValidationProblemDetails`
   * @response `500` `ProblemDetails`
   */
  temperatureReadingsGetCurrentReadings = (params: RequestParams = {}) =>
    this.request<
      TemperatureReadingResponse[],
      ValidationProblemDetails | ProblemDetails
    >({
      path: `/api/temperature-readings/current`,
      method: "GET",
      format: "json",
      ...params,
    });
  /**
   * No description
   *
   * @tags TemperatureReadings
   * @name TemperatureReadingsGetCurrentReadingForLocation
   * @request GET:/api/temperature-readings/location/{locationId}
   * @response `200` `(TemperatureReadingResponse)[]`
   * @response `400` `ValidationProblemDetails`
   * @response `500` `ProblemDetails`
   */
  temperatureReadingsGetCurrentReadingForLocation = (
    { locationId }: TemperatureReadingsGetCurrentReadingForLocationParams,
    params: RequestParams = {},
  ) =>
    this.request<
      TemperatureReadingResponse[],
      ValidationProblemDetails | ProblemDetails
    >({
      path: `/api/temperature-readings/location/${locationId}`,
      method: "GET",
      format: "json",
      ...params,
    });
  /**
   * No description
   *
   * @tags TemperatureReadings
   * @name TemperatureReadingsGetTimeSeries
   * @request POST:/api/temperature-readings/time-series
   * @response `200` `TemperatureTimeSeriesResponse`
   * @response `400` `ValidationProblemDetails`
   * @response `500` `ProblemDetails`
   */
  temperatureReadingsGetTimeSeries = (
    data: TemperatureTimeSeriesRequest,
    params: RequestParams = {},
  ) =>
    this.request<
      TemperatureTimeSeriesResponse,
      ValidationProblemDetails | ProblemDetails
    >({
      path: `/api/temperature-readings/time-series`,
      method: "POST",
      body: data,
      type: ContentType.Json,
      format: "json",
      ...params,
    });
  /**
   * No description
   *
   * @tags Users
   * @name UsersGetAll
   * @request GET:/api/users
   * @response `200` `(UserResponse)[]`
   * @response `400` `ValidationProblemDetails`
   * @response `500` `ProblemDetails`
   */
  usersGetAll = (params: RequestParams = {}) =>
    this.request<UserResponse[], ValidationProblemDetails | ProblemDetails>({
      path: `/api/users`,
      method: "GET",
      format: "json",
      ...params,
    });
  /**
   * No description
   *
   * @tags Users
   * @name UsersSave
   * @request POST:/api/users
   * @response `200` `EntityMessageOfLong`
   * @response `400` `ValidationProblemDetails`
   * @response `500` `ProblemDetails`
   */
  usersSave = (data: UserSaveRequest, params: RequestParams = {}) =>
    this.request<
      EntityMessageOfLong,
      ValidationProblemDetails | ProblemDetails
    >({
      path: `/api/users`,
      method: "POST",
      body: data,
      type: ContentType.Json,
      format: "json",
      ...params,
    });
  /**
   * No description
   *
   * @tags Users
   * @name UsersDelete
   * @request DELETE:/api/users/{id}
   * @response `200` `EntityMessageOfLong`
   * @response `400` `ValidationProblemDetails`
   * @response `500` `ProblemDetails`
   */
  usersDelete = ({ id }: UsersDeleteParams, params: RequestParams = {}) =>
    this.request<
      EntityMessageOfLong,
      ValidationProblemDetails | ProblemDetails
    >({
      path: `/api/users/${id}`,
      method: "DELETE",
      format: "json",
      ...params,
    });
  /**
   * No description
   *
   * @tags Utilities
   * @name UtilitiesGetAll
   * @request GET:/api/utilities/all
   * @response `200` `(UtilityResponse)[]`
   * @response `400` `ValidationProblemDetails`
   * @response `500` `ProblemDetails`
   */
  utilitiesGetAll = (params: RequestParams = {}) =>
    this.request<UtilityResponse[], ValidationProblemDetails | ProblemDetails>({
      path: `/api/utilities/all`,
      method: "GET",
      format: "json",
      ...params,
    });
  /**
   * No description
   *
   * @tags Utilities
   * @name UtilitiesGetActive
   * @request GET:/api/utilities/active
   * @response `200` `(UtilityResponse)[]`
   * @response `400` `ValidationProblemDetails`
   * @response `500` `ProblemDetails`
   */
  utilitiesGetActive = (params: RequestParams = {}) =>
    this.request<UtilityResponse[], ValidationProblemDetails | ProblemDetails>({
      path: `/api/utilities/active`,
      method: "GET",
      format: "json",
      ...params,
    });
  /**
   * No description
   *
   * @tags Utilities
   * @name UtilitiesSave
   * @request POST:/api/utilities
   * @response `200` `EntityMessageOfLong`
   * @response `400` `ValidationProblemDetails`
   * @response `500` `ProblemDetails`
   */
  utilitiesSave = (data: UtilitySaveRequest, params: RequestParams = {}) =>
    this.request<
      EntityMessageOfLong,
      ValidationProblemDetails | ProblemDetails
    >({
      path: `/api/utilities`,
      method: "POST",
      body: data,
      type: ContentType.Json,
      format: "json",
      ...params,
    });
  /**
   * No description
   *
   * @tags Utilities
   * @name UtilitiesDelete
   * @request DELETE:/api/utilities/{id}
   * @response `200` `EntityMessageOfLong`
   * @response `400` `ValidationProblemDetails`
   * @response `500` `ProblemDetails`
   */
  utilitiesDelete = (
    { id }: UtilitiesDeleteParams,
    params: RequestParams = {},
  ) =>
    this.request<
      EntityMessageOfLong,
      ValidationProblemDetails | ProblemDetails
    >({
      path: `/api/utilities/${id}`,
      method: "DELETE",
      format: "json",
      ...params,
    });
  /**
   * No description
   *
   * @tags UtilityBills
   * @name UtilityBillsGetYear
   * @request GET:/api/utility-bills/year/{year}
   * @response `200` `(UtilityBillResponse)[]`
   * @response `400` `ValidationProblemDetails`
   * @response `500` `ProblemDetails`
   */
  utilityBillsGetYear = (
    { year }: UtilityBillsGetYearParams,
    params: RequestParams = {},
  ) =>
    this.request<
      UtilityBillResponse[],
      ValidationProblemDetails | ProblemDetails
    >({
      path: `/api/utility-bills/year/${year}`,
      method: "GET",
      format: "json",
      ...params,
    });
  /**
   * No description
   *
   * @tags UtilityBills
   * @name UtilityBillsSaveYear
   * @request POST:/api/utility-bills/year
   * @response `200` `EntityMessageOfInteger`
   * @response `400` `ValidationProblemDetails`
   * @response `500` `ProblemDetails`
   */
  utilityBillsSaveYear = (
    data: UtilityBillYearSaveRequest,
    params: RequestParams = {},
  ) =>
    this.request<
      EntityMessageOfInteger,
      ValidationProblemDetails | ProblemDetails
    >({
      path: `/api/utility-bills/year`,
      method: "POST",
      body: data,
      type: ContentType.Json,
      format: "json",
      ...params,
    });
  /**
   * No description
   *
   * @tags UtilityBills
   * @name UtilityBillsGetMonthlyReport
   * @request GET:/api/utility-bills/report/monthly
   * @response `200` `UtilityMonthlyReportResponse`
   * @response `400` `ValidationProblemDetails`
   * @response `500` `ProblemDetails`
   */
  utilityBillsGetMonthlyReport = (
    query: UtilityBillsGetMonthlyReportParams = {},
    params: RequestParams = {},
  ) =>
    this.request<
      UtilityMonthlyReportResponse,
      ValidationProblemDetails | ProblemDetails
    >({
      path: `/api/utility-bills/report/monthly`,
      method: "GET",
      query: query,
      format: "json",
      ...params,
    });
  /**
   * No description
   *
   * @tags UtilityBills
   * @name UtilityBillsGetYearlyReport
   * @request GET:/api/utility-bills/report/yearly
   * @response `200` `UtilityYearlyReportResponse`
   * @response `400` `ValidationProblemDetails`
   * @response `500` `ProblemDetails`
   */
  utilityBillsGetYearlyReport = (
    query: UtilityBillsGetYearlyReportParams = {},
    params: RequestParams = {},
  ) =>
    this.request<
      UtilityYearlyReportResponse,
      ValidationProblemDetails | ProblemDetails
    >({
      path: `/api/utility-bills/report/yearly`,
      method: "GET",
      query: query,
      format: "json",
      ...params,
    });
  /**
   * No description
   *
   * @tags WaterLeakDevices
   * @name WaterLeakDevicesGetAll
   * @request GET:/api/water-leak-devices/all
   * @response `200` `(WaterLeakDeviceResponse)[]`
   * @response `400` `ValidationProblemDetails`
   * @response `500` `ProblemDetails`
   */
  waterLeakDevicesGetAll = (params: RequestParams = {}) =>
    this.request<
      WaterLeakDeviceResponse[],
      ValidationProblemDetails | ProblemDetails
    >({
      path: `/api/water-leak-devices/all`,
      method: "GET",
      format: "json",
      ...params,
    });
  /**
   * No description
   *
   * @tags WaterLeakDevices
   * @name WaterLeakDevicesSave
   * @request POST:/api/water-leak-devices
   * @response `200` `EntityMessageOfLong`
   * @response `400` `ValidationProblemDetails`
   * @response `500` `ProblemDetails`
   */
  waterLeakDevicesSave = (
    data: WaterLeakDeviceSaveRequest,
    params: RequestParams = {},
  ) =>
    this.request<
      EntityMessageOfLong,
      ValidationProblemDetails | ProblemDetails
    >({
      path: `/api/water-leak-devices`,
      method: "POST",
      body: data,
      type: ContentType.Json,
      format: "json",
      ...params,
    });
  /**
   * No description
   *
   * @tags WaterLeakDevices
   * @name WaterLeakDevicesDelete
   * @request DELETE:/api/water-leak-devices/{id}
   * @response `200` `EntityMessageOfLong`
   * @response `400` `ValidationProblemDetails`
   * @response `500` `ProblemDetails`
   */
  waterLeakDevicesDelete = (
    { id }: WaterLeakDevicesDeleteParams,
    params: RequestParams = {},
  ) =>
    this.request<
      EntityMessageOfLong,
      ValidationProblemDetails | ProblemDetails
    >({
      path: `/api/water-leak-devices/${id}`,
      method: "DELETE",
      format: "json",
      ...params,
    });
}

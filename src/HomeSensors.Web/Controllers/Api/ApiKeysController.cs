using HomeSensors.Model.ApiKeys.Models;
using HomeSensors.Model.ApiKeys.Repositories;
using HomeSensors.Web.Auth;
using Microsoft.AspNetCore.Mvc;
using VoidCore.AspNet.ClientApp;
using VoidCore.AspNet.Routing;
using VoidCore.Model.Functional;
using VoidCore.Model.Responses.Messages;

namespace HomeSensors.Web.Controllers.Api;

/// <summary>
/// Manage the API keys that let scripts and integrations call the API. Send a key in the X-Api-Key header.
/// </summary>
[InteractiveOnly]
[Route(ApiRoutes.BasePath + "/api-keys")]
public class ApiKeysController(ApiKeyRepository apiKeyRepository) : ApiControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(List<ApiKeyResponse>), 200)]
    public async Task<IActionResult> GetAllAsync(CancellationToken cancellationToken)
    {
        return await apiKeyRepository.GetAllAsync(cancellationToken)
            .MapAsync(HttpResponder.Respond);
    }

    /// <summary>
    /// Create an API key. The response has the only copy of the key.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(ApiKeyCreateResponse), 200)]
    public async Task<IActionResult> CreateAsync(ApiKeyCreateRequest request, CancellationToken cancellationToken)
    {
        return await apiKeyRepository.CreateAsync(request, cancellationToken)
            .MapAsync(HttpResponder.Respond);
    }

    /// <summary>
    /// Delete an API key. Callers using it stop working immediately.
    /// </summary>
    [HttpDelete]
    [Route("{id}")]
    [ProducesResponseType(typeof(EntityMessage<long>), 200)]
    public async Task<IActionResult> DeleteAsync(long id, CancellationToken cancellationToken)
    {
        return await apiKeyRepository.DeleteAsync(id, cancellationToken)
            .MapAsync(HttpResponder.Respond);
    }
}

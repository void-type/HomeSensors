using HomeSensors.Model.Users.Models;
using HomeSensors.Model.Users.Repositories;
using HomeSensors.Web.Auth;
using Microsoft.AspNetCore.Mvc;
using VoidCore.AspNet.ClientApp;
using VoidCore.AspNet.Routing;
using VoidCore.Model.Functional;
using VoidCore.Model.Responses.Messages;

namespace HomeSensors.Web.Controllers.Api;

[InteractiveOnly]
[Route(ApiRoutes.BasePath + "/users")]
public class UsersController(UserRepository userRepository) : ApiControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(List<UserResponse>), 200)]
    public async Task<IActionResult> GetAllAsync(CancellationToken cancellationToken)
    {
        return await userRepository.GetAllAsync(cancellationToken)
            .MapAsync(HttpResponder.Respond);
    }

    [HttpPost]
    [ProducesResponseType(typeof(EntityMessage<long>), 200)]
    public async Task<IActionResult> SaveAsync(UserSaveRequest request, CancellationToken cancellationToken)
    {
        return await userRepository.SaveAsync(request, cancellationToken)
            .MapAsync(HttpResponder.Respond);
    }

    [HttpDelete]
    [Route("{id}")]
    [ProducesResponseType(typeof(EntityMessage<long>), 200)]
    public async Task<IActionResult> DeleteAsync(long id, CancellationToken cancellationToken)
    {
        return await userRepository.DeleteAsync(id, cancellationToken)
            .MapAsync(HttpResponder.Respond);
    }
}

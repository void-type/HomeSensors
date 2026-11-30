using HomeSensors.Model.Utilities.Models;
using HomeSensors.Model.Utilities.Repositories;
using Microsoft.AspNetCore.Mvc;
using VoidCore.AspNet.ClientApp;
using VoidCore.AspNet.Routing;
using VoidCore.Model.Functional;
using VoidCore.Model.Responses.Collections;
using VoidCore.Model.Responses.Messages;

namespace HomeSensors.Web.Controllers.Api;

[Route(ApiRouteAttribute.BasePath + "/utility-bills")]
public class UtilityBillsController(UtilityBillRepository utilityBillRepository) : ControllerBase
{
    [HttpGet]
    [Route("year/{year}")]
    [ProducesResponseType(typeof(List<UtilityBillResponse>), 200)]
    [ProducesResponseType(typeof(IItemSet<IFailure>), 400)]
    public async Task<IActionResult> GetYearAsync(int year, CancellationToken cancellationToken)
    {
        return await utilityBillRepository.GetYearAsync(year, cancellationToken)
            .MapAsync(HttpResponder.Respond);
    }

    [HttpPost]
    [Route("year")]
    [ProducesResponseType(typeof(EntityMessage<int>), 200)]
    [ProducesResponseType(typeof(IItemSet<IFailure>), 400)]
    public async Task<IActionResult> SaveYearAsync([FromBody] UtilityBillYearSaveRequest request, CancellationToken cancellationToken)
    {
        return await utilityBillRepository.SaveYearAsync(request, cancellationToken)
            .MapAsync(HttpResponder.Respond);
    }

    [HttpGet]
    [Route("report/monthly")]
    [ProducesResponseType(typeof(UtilityMonthlyReportResponse), 200)]
    [ProducesResponseType(typeof(IItemSet<IFailure>), 400)]
    public async Task<IActionResult> GetMonthlyReportAsync(long? utilityId, [FromQuery] int[]? years, CancellationToken cancellationToken)
    {
        return await utilityBillRepository.GetMonthlyReportAsync(utilityId, years ?? [], cancellationToken)
            .MapAsync(HttpResponder.Respond);
    }

    [HttpGet]
    [Route("report/yearly")]
    [ProducesResponseType(typeof(UtilityYearlyReportResponse), 200)]
    [ProducesResponseType(typeof(IItemSet<IFailure>), 400)]
    public async Task<IActionResult> GetYearlyReportAsync(int? throughMonth, CancellationToken cancellationToken)
    {
        return await utilityBillRepository.GetYearlyReportAsync(throughMonth, cancellationToken)
            .MapAsync(HttpResponder.Respond);
    }
}

using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrderFlow.Api.Security;
using OrderFlow.Application.Features.Couriers.AcceptDelivery;
using OrderFlow.Application.Features.Couriers.CompleteDelivery;
using OrderFlow.Application.Features.Couriers.GetAvailableJobs;
using OrderFlow.Application.Features.Couriers.GetMyCourierProfile;
using OrderFlow.Application.Features.Couriers.GetMyDeliveries;
using OrderFlow.Application.Features.Couriers.PickupOrder;
using OrderFlow.Application.Features.Couriers.ToggleAvailability;
using OrderFlow.Application.Features.Couriers.UpdateLocation;
using OrderFlow.Application.Features.Couriers.UpdateProfile;

namespace OrderFlow.Api.Controllers;

[Route("api/v1/[controller]")]
[ApiController]
[Authorize(Roles = "Courier,Admin")]
public class CouriersController : ControllerBase
{
    private readonly ISender _sender;

    public CouriersController(ISender sender)
    {
        _sender = sender;
    }

    [HttpPost("update-location")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> UpdateLocation([FromBody] UpdateLocationCommand command, CancellationToken cancellationToken)
    {
        await _sender.Send(command, cancellationToken);
        return NoContent();
    }

    [HttpGet("available-jobs")]
    [ProducesResponseType(typeof(IEnumerable<AvailableJobDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAvailableJobs(CancellationToken cancellationToken)
    {
        var response = await _sender.Send(new GetAvailableJobsQuery(), cancellationToken);
        return Ok(response);
    }

    [HttpGet("me")]
    [ProducesResponseType(typeof(CourierProfileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CourierProfileDto>> GetMe(CancellationToken cancellationToken)
    {
        return Ok(await _sender.Send(new GetMyCourierProfileQuery(), cancellationToken));
    }

    [HttpGet("me/deliveries")]
    [ProducesResponseType(typeof(IEnumerable<DeliveryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<DeliveryDto>>> GetMyDeliveries(CancellationToken cancellationToken)
    {
        return Ok(await _sender.Send(new GetMyDeliveriesQuery(), cancellationToken));
    }

    [HttpPost("orders/{orderId:guid}/accept")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AcceptJob([FromRoute] Guid orderId, CancellationToken cancellationToken)
    {
        await _sender.Send(new AcceptDeliveryJobCommand(orderId), cancellationToken);
        return NoContent();
    }

    [HttpPost("orders/{orderId:guid}/pickup")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> PickupOrder([FromRoute] Guid orderId, CancellationToken cancellationToken)
    {
        await _sender.Send(new PickupOrderCommand(orderId), cancellationToken);
        return NoContent();
    }

    [HttpPost("orders/{orderId:guid}/complete")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CompleteDelivery([FromRoute] Guid orderId, CancellationToken cancellationToken)
    {
        await _sender.Send(new CompleteDeliveryCommand(orderId), cancellationToken);
        return NoContent();
    }
    [HttpPut("profile")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [BlockedInDemo]
    public async Task<IActionResult> UpdateProfile([FromBody] UpdateCourierProfileCommand command, CancellationToken cancellationToken)
    {
        await _sender.Send(command, cancellationToken);
        return NoContent();
    }
    [HttpPost("toggle-availability")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ToggleAvailability(CancellationToken cancellationToken)
    {
        await _sender.Send(new ToggleCourierAvailabilityCommand(), cancellationToken);
        return NoContent();
    }
}
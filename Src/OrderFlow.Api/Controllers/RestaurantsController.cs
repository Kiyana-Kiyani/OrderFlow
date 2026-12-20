using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrderFlow.Application.Common.Demo;
using System.Security.Claims;
using OrderFlow.Api.Security;
using OrderFlow.Api.Contracts.Restaurants;
using OrderFlow.Application.Common.Models;
using OrderFlow.Application.Features.Restaurant.ActivateRestaurant;
using OrderFlow.Application.Features.Restaurant.ChangeRestaurantAddress;
using OrderFlow.Application.Features.Restaurant.ChangeRestaurantDescription;
using OrderFlow.Application.Features.Restaurant.ChangeRestaurantName;
using OrderFlow.Application.Features.Restaurant.CreateRestaurant;
using OrderFlow.Application.Features.Restaurant.DeactivateRestaurant;
using OrderFlow.Application.Features.Restaurant.GetMyRestaurants;
using OrderFlow.Application.Features.Restaurant.GetRestaurantById;
using OrderFlow.Application.Features.Restaurant.GetRestaurantOrders;
using OrderFlow.Application.Features.Restaurant.GetRestaurants;
using OrderFlow.Application.Features.Restaurant.MarkOrderReadyForPickup;
using OrderFlow.Application.Features.Restaurant.RejectOrder;
using OrderFlow.Application.Features.Restaurant.RemoveRestaurant;
using OrderFlow.Application.Features.Restaurant.StartPreparingOrder;
using OrderFlow.Domain.Enums;


namespace OrderFlow.Api.Controllers
{
    [Route("api/v1/[controller]")]
    [ApiController]
    public class RestaurantsController : ControllerBase
    {
        private readonly ISender _sender;
        public RestaurantsController(ISender sender)
        {
            _sender = sender;
        }

        [HttpGet]
        [ProducesResponseType(typeof(IEnumerable<GetRestaurantsResponse>), StatusCodes.Status200OK)]
        public async Task<ActionResult<IEnumerable<GetRestaurantsResponse>>> GetAll(CancellationToken cancellationToken)
        {
            var response = await _sender.Send(new GetRestaurantsQuery(), cancellationToken);
            return Ok(response);
        }

        [HttpGet("{id:guid}")]
        [ProducesResponseType(typeof(GetRestaurantByIdResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<GetRestaurantByIdResponse>> GetById(Guid id, CancellationToken cancellationToken)
        {
            var response = await _sender.Send(new GetRestaurantByIdQuery(id), cancellationToken);
            return Ok(response);
        }

        [HttpGet("mine")]
        [Authorize(Roles = "Owner")]
        [ProducesResponseType(typeof(IEnumerable<GetRestaurantsResponse>), StatusCodes.Status200OK)]
        public async Task<ActionResult<IEnumerable<GetRestaurantsResponse>>> GetMine(CancellationToken cancellationToken)
        {
            return Ok(await _sender.Send(new GetMyRestaurantsQuery(), cancellationToken));
        }

        [HttpGet("{restaurantId:guid}/orders")]
        [Authorize(Roles = "Admin,Owner")]
        [ProducesResponseType(typeof(PagedResult<RestaurantOrderDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<PagedResult<RestaurantOrderDto>>> GetOrders(
            Guid restaurantId,
            [FromQuery] OrderStatus? status = null,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = PagingExtensions.DefaultPageSize,
            CancellationToken cancellationToken = default)
        {
            var query = new GetRestaurantOrdersQuery(restaurantId, status, page, pageSize);
            return Ok(await _sender.Send(query, cancellationToken));
        }

        [HttpDelete("{id:guid}")]
        [Authorize(Roles = "Admin,Owner")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [BlockedInDemo]
        public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
        {
            await _sender.Send(new RemoveRestaurantByIdCommand(id), cancellationToken);
            return NoContent();
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ProducesResponseType(typeof(CreateRestaurantResponse), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<CreateRestaurantResponse>> Create([FromBody] CreateRestaurantCommand createRestaurantCommand, CancellationToken cancellationToken)
        {
            var response = await _sender.Send(createRestaurantCommand, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = response.RestaurantId }, response);
        }

        [HttpPatch("{restaurantId:guid}/address")]
        [Authorize(Roles = "Admin,Owner")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [BlockedInDemo]
        public async Task<IActionResult> ChangeAddress(Guid restaurantId, [FromBody] ChangeRestaurantAddressRequest request, CancellationToken cancellationToken)
        {
            var command = new ChangeRestaurantAddressCommand(restaurantId, request.NewAddress, request.NewLatitude, request.NewLongitude);
            await _sender.Send(command, cancellationToken);
            return NoContent();
        }

        [HttpPatch("{restaurantId:guid}/activate")]
        [Authorize(Roles = "Admin,Owner")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Activate(Guid restaurantId, CancellationToken cancellationToken)
        {
            await _sender.Send(new ActivateRestaurantCommand(restaurantId), cancellationToken);
            return NoContent();
        }

        [HttpPatch("{restaurantId:guid}/deactivate")]
        [Authorize(Roles = "Admin,Owner")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [BlockedInDemo]
        public async Task<IActionResult> Deactivate(Guid restaurantId, CancellationToken cancellationToken)
        {
            await _sender.Send(new DeactivateRestaurantCommand(restaurantId), cancellationToken);
            return NoContent();
        }

        [HttpPatch("{restaurantId:guid}/description")]
        [Authorize(Roles = "Admin,Owner")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [BlockedInDemo]
        public async Task<IActionResult> ChangeDescription(Guid restaurantId, [FromBody] string newDescription, CancellationToken cancellationToken)
        {
            await _sender.Send(new ChangeRestaurantDescriptionCommand(restaurantId, newDescription), cancellationToken);
            return NoContent();
        }

        [HttpPatch("{restaurantId:guid}/name")]
        [Authorize(Roles = "Admin,Owner")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [BlockedInDemo]
        public async Task<IActionResult> ChangeName(Guid restaurantId, [FromBody] string newName, CancellationToken cancellationToken)
        {
            await _sender.Send(new ChangeRestaurantNameCommand(restaurantId, newName), cancellationToken);
            return NoContent();
        }

        [HttpPost("orders/{orderId:guid}/preparing")]
        [Authorize(Roles = "Admin,Owner")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> MoveToPreparing([FromRoute] Guid orderId, CancellationToken cancellationToken)
        {
            await _sender.Send(new StartPreparingOrderCommand(orderId), cancellationToken);
            return NoContent();
        }

        [HttpPost("orders/{orderId:guid}/reject")]
        [Authorize(Roles = "Admin,Owner")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Reject([FromRoute] Guid orderId, [FromBody] RejectOrderRequest? request, CancellationToken cancellationToken)
        {
            var reason = DemoAccounts.IsDemo(User.FindFirstValue(ClaimTypes.Email)) ? null : request?.Reason;
            await _sender.Send(new RejectOrderCommand(orderId, reason), cancellationToken);
            return NoContent();
        }

        [HttpPost("orders/{orderId:guid}/ready-for-pickup")]
        [Authorize(Roles = "Admin,Owner")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> MarkReadyForPickup([FromRoute] Guid orderId, CancellationToken cancellationToken)
        {
            await _sender.Send(new MarkOrderReadyForPickupCommand(orderId), cancellationToken);
            return NoContent();
        }
    }
}

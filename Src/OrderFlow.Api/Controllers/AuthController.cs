using MediatR;
using Microsoft.Extensions.Options;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using OrderFlow.Api.Contracts.Auth;
using OrderFlow.Api.Security;
using OrderFlow.Application.Common.Demo;
using OrderFlow.Application.Features.Auth.DemoLogin;
using OrderFlow.Application.Features.Auth.GetCurrentUser;
using OrderFlow.Application.Features.Auth.Login;
using OrderFlow.Application.Features.Auth.Logout;
using OrderFlow.Application.Features.Auth.RefreshToken;
using OrderFlow.Application.Features.Auth.Register;
using OrderFlow.Infrastructure.Persistence.Seed;
using System.Net;
namespace OrderFlow.Api.Controllers
{
    [ApiController]
    [Route("api/v1/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly ISender _sender;
        private readonly AuthFeatureOptions _features;
        private readonly bool _demoEnabled;

        public AuthController(ISender sender, IOptions<AuthFeatureOptions> features, IOptions<SeedOptions> seed)
        {
            _sender = sender;
            _features = features.Value;
            _demoEnabled = seed.Value.DemoData.Enabled;
        }

        [HttpGet("options")]
        [ProducesResponseType(typeof(AuthOptionsResponse), StatusCodes.Status200OK)]
        public ActionResult<AuthOptionsResponse> GetOptions() =>
            Ok(new AuthOptionsResponse(_features.RegistrationEnabled, _demoEnabled,
                DemoAccounts.SampleAddresses, DemoAccounts.CourierLocation));

        [HttpPost("demo")]
        [EnableRateLimiting(RateLimitingSetup.AuthPolicy)]
        [ProducesResponseType(typeof(LoginUserResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> DemoLogin([FromBody] DemoLoginRequest request, CancellationToken cancellationToken)
        {
            if (!_demoEnabled)
                return Problem(
                    statusCode: StatusCodes.Status404NotFound,
                    title: "Demo not available",
                    detail: "The demo accounts are turned off on this server.",
                    instance: HttpContext.Request.Path);

            var result = await _sender.Send(new DemoLoginCommand(request.Role), cancellationToken);
            if (!result.Succeeded)
                return Problem(
                    statusCode: StatusCodes.Status404NotFound,
                    title: "Demo not available",
                    detail: result.Error,
                    instance: HttpContext.Request.Path);

            return Ok(new LoginUserResponse(result.UserId!.Value, result.Token!, result.RefreshToken!));
        }

        [HttpPost("register")]
        [EnableRateLimiting(RateLimitingSetup.AuthPolicy)]
        [ProducesResponseType(typeof(RegisterUserResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        public async Task<IActionResult> Register([FromBody] RegisterUserCommand command, CancellationToken cancellationToken)
        {
            if (!_features.RegistrationEnabled)
                return Problem(
                    statusCode: StatusCodes.Status403Forbidden,
                    title: "Sign-up closed",
                    detail: "Sign-up is closed on the public demo. Try it with a demo account instead.",
                    instance: HttpContext.Request.Path);

            var result = await _sender.Send(command, cancellationToken);
            if (!result.Succeeded)
                return Problem(
                    statusCode: (int)HttpStatusCode.BadRequest,
                    title: "Registration Failed",
                    detail: result.Error,
                    instance: HttpContext.Request.Path
                    );
            return Ok(new RegisterUserResponse(result.UserId!.Value, result.Token!, result.RefreshToken!));
        }

        [HttpPost("login")]
        [EnableRateLimiting(RateLimitingSetup.AuthPolicy)]
        [ProducesResponseType(typeof(LoginUserResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Login([FromBody] LoginUserCommand command, CancellationToken cancellationToken)
        {
            var result = await _sender.Send(command, cancellationToken);
            if (!result.Succeeded)
                return Problem(
                    statusCode: (int)HttpStatusCode.Unauthorized,
                    title: "Login Failed",
                    detail: result.Error,
                    instance: HttpContext.Request.Path
                    );


            return Ok(new LoginUserResponse(result.UserId!.Value, result.Token!, result.RefreshToken!));
        }

        [HttpGet("me")]
        [Authorize]
        [ProducesResponseType(typeof(CurrentUserResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<CurrentUserResponse>> Me(CancellationToken cancellationToken)
        {
            return Ok(await _sender.Send(new GetCurrentUserQuery(), cancellationToken));
        }

        [HttpPost("logout")]
        [Authorize]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> Logout(CancellationToken cancellationToken)
        {
            var result = await _sender.Send(new LogoutUserCommand(), cancellationToken);

            if (!result.Succeeded)
                return Problem(
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Logout Failed",
                    detail: result.Error,
                    instance: HttpContext.Request.Path);
            return NoContent();
        }

        [HttpPost("refresh")]
        [EnableRateLimiting(RateLimitingSetup.AuthPolicy)]
        [ProducesResponseType(typeof(LoginUserResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> Refresh([FromBody] RefreshTokenRequest request, CancellationToken cancellationToken)
        {
            var result = await _sender.Send(new RefreshTokenCommand(request.ExpiredToken, request.RefreshToken), cancellationToken);

            if (!result.Succeeded)
                return Problem(
                    statusCode: StatusCodes.Status401Unauthorized,
                    title: "Refresh Failed",
                    detail: result.Error,
                    instance: HttpContext.Request.Path);

            return Ok(new LoginUserResponse(result.UserId!.Value, result.Token!, result.RefreshToken!));
        }
    }
}

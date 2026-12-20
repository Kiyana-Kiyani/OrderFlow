using OrderFlow.Application.Common.Demo;

namespace OrderFlow.Api.Contracts.Auth;

public record AuthOptionsResponse(
    bool RegistrationEnabled,
    bool DemoEnabled,
    IReadOnlyList<DemoAddress> DemoAddresses,
    DemoLocation DemoCourierLocation);

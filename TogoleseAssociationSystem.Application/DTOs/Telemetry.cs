using System.Diagnostics;

namespace TogoleseSolidarity.Application.DTOs;

public static class Telemetry
{
    public static readonly ActivitySource ActivitySource =
    new("TogoSolidarity.API");
}

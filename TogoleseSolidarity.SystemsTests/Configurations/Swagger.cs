using Xunit.Abstractions;

namespace TogoleseSolidarity.SystemsTests.Configurations;

public class Swagger
{
    private readonly ITestOutputHelper _testOutputHelper;

    public Swagger(ITestOutputHelper testOutputHelper)
    {
        _testOutputHelper = testOutputHelper;
    }
}
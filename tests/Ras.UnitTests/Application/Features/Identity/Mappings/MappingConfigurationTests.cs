using AutoMapper;
using Microsoft.Extensions.Logging.Abstractions;
using Ras.Application;
using Xunit;

namespace Ras.UnitTests.Application.Features.Identity.Mappings;

public class MappingConfigurationTests
{
    [Fact]
    public void ApplicationProfiles_AreValid() =>
        new MapperConfiguration(configuration => configuration.AddMaps(typeof(ApplicationServiceExtensions).Assembly), NullLoggerFactory.Instance)
            .AssertConfigurationIsValid();
}

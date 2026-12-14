using Dreamflykit.Application.Media.Interfaces;
using Dreamflykit.Infrastructure.Media;
using Dreamflykit.Web.Controllers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Dreamflykit.Web.Tests;

public sealed class MediaDeliverySecurityTests
{
    [Theory]
    [InlineData("../appsettings.json")]
    [InlineData("../../etc/passwd")]
    [InlineData("..\\..\\Windows\\System32\\cmd.exe")]
    [InlineData("C:/secret/passwords.txt")]
    [InlineData("media/../../../Program.cs")]
    public async Task MediaDeliveryController_PathTraversalAttempt_ReturnsBadRequest(string maliciousPath)
    {
        var storageMock = new Mock<IMediaStorageService>();
        var envMock = new Mock<IWebHostEnvironment>();
        envMock.Setup(e => e.ContentRootPath).Returns(AppContext.BaseDirectory);
        var deliveryService = new MediaDeliveryService(
            storageMock.Object,
            envMock.Object,
            NullLogger<MediaDeliveryService>.Instance);

        var controller = new MediaDeliveryController(deliveryService);

        var result = await controller.GetMedia(maliciousPath, CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(result);
    }
}

using Dreamflykit.Application.Shipping.Models;
using Dreamflykit.Infrastructure.Email;
using Dreamflykit.Infrastructure.Shipping;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Dreamflykit.Infrastructure.Tests;

public sealed class EmailAndShippingInfrastructureTests
{
    [Fact]
    public async Task EmailService_WhenSmtpHostEmpty_LogsGracefullyWithoutThrowing()
    {
        var options = Options.Create(new EmailSettings
        {
            SmtpHost = ""
        });

        var emailSender = new SmtpEmailSender(options, NullLogger<SmtpEmailSender>.Instance);

        await emailSender.SendPasswordResetEmailAsync("test@example.com", "https://dreamflykit.com/reset?token=xyz");
        await emailSender.SendOrderConfirmationEmailAsync("test@example.com", "DFK-10023", 1499m);
    }

    [Fact]
    public async Task ShippingService_OrderUnder999_ChargesStandardFee()
    {
        var shippingService = new DefaultShippingService(NullLogger<DefaultShippingService>.Instance);
        var request = new ShippingRateRequest
        {
            OrderSubtotal = 499m,
            DestinationPostalCode = "560001",
            IsExpress = false
        };

        var quote = await shippingService.CalculateShippingRateAsync(request);

        Assert.Equal(99m, quote.ShippingFee);
        Assert.False(quote.IsFreeShipping);
        Assert.Equal(3, quote.EstimatedDeliveryDaysMin);
    }

    [Fact]
    public async Task ShippingService_OrderAbove999_QualifiesForFreeShipping()
    {
        var shippingService = new DefaultShippingService(NullLogger<DefaultShippingService>.Instance);
        var request = new ShippingRateRequest
        {
            OrderSubtotal = 1299m,
            DestinationPostalCode = "560001",
            IsExpress = false
        };

        var quote = await shippingService.CalculateShippingRateAsync(request);

        Assert.Equal(0m, quote.ShippingFee);
        Assert.True(quote.IsFreeShipping);
    }

    [Fact]
    public async Task ShippingService_ExpressShipping_AppliesExpressFeeAndShorterWindow()
    {
        var shippingService = new DefaultShippingService(NullLogger<DefaultShippingService>.Instance);
        var request = new ShippingRateRequest
        {
            OrderSubtotal = 1500m,
            DestinationPostalCode = "560001",
            IsExpress = true
        };

        var quote = await shippingService.CalculateShippingRateAsync(request);

        Assert.Equal(100m, quote.ShippingFee);
        Assert.Equal(1, quote.EstimatedDeliveryDaysMin);
        Assert.Equal(2, quote.EstimatedDeliveryDaysMax);
    }

    [Fact]
    public async Task ShippingService_GenerateWaybill_ReturnsFormattedNumber()
    {
        var shippingService = new DefaultShippingService(NullLogger<DefaultShippingService>.Instance);
        var waybill = await shippingService.GenerateWaybillNumberAsync("100234");

        Assert.StartsWith("DFK-100234-", waybill);
    }
}

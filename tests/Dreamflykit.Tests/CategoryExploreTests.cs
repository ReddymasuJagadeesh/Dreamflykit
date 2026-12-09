using System.Security.Claims;
using Dreamflykit.Application.Catalog.Interfaces;
using Dreamflykit.Application.Catalog.Models;
using Dreamflykit.Application.Categories.Interfaces;
using Dreamflykit.Application.Categories.Models;
using Dreamflykit.Application.CategoryExplore.Interfaces;
using Dreamflykit.Application.CategoryExplore.Models;
using Dreamflykit.Application.Media.Interfaces;
using Dreamflykit.Application.StudyHub.Interfaces;
using Dreamflykit.Application.FashionHub.Interfaces;
using Dreamflykit.Application.HealthHub.Interfaces;
using Dreamflykit.Application.MobilesHub.Interfaces;
using Dreamflykit.Application.AppliancesHub.Interfaces;
using Dreamflykit.Application.BeautyHub.Interfaces;
using Dreamflykit.Application.FoodHub.Interfaces;
using Dreamflykit.Application.TravelHub.Interfaces;
using Dreamflykit.Application.LuggageHub.Interfaces;
using Dreamflykit.Application.ElectronicsHub.Interfaces;
using Dreamflykit.Application.StoryBooksHub.Interfaces;
using Dreamflykit.Application.GamingHub.Interfaces;
using Dreamflykit.Application.SportsHub.Interfaces;
using Dreamflykit.Infrastructure.CategoryExplore;
using Dreamflykit.Web.Areas.Admin.Controllers;
using Dreamflykit.Web.Controllers;
using Dreamflykit.Web.Models.Products;
using Dreamflykit.Web.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace Dreamflykit.Tests;

public class CategoryExploreTests : IDisposable
{
    private readonly Mock<IWebHostEnvironment> _envMock;
    private readonly IMemoryCache _cache;
    private readonly Mock<ILogger<CategoryExploreService>> _loggerMock;
    private readonly string _testTempDir;

    public CategoryExploreTests()
    {
        _testTempDir = Path.Combine(Path.GetTempPath(), "DreamflykitExploreTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_testTempDir);

        _envMock = new Mock<IWebHostEnvironment>();
        _envMock.Setup(e => e.WebRootPath).Returns(_testTempDir);
        _envMock.Setup(e => e.ContentRootPath).Returns(_testTempDir);

        _cache = new MemoryCache(new MemoryCacheOptions());
        _loggerMock = new Mock<ILogger<CategoryExploreService>>();
    }

    public void Dispose()
    {
        _cache.Dispose();
        try
        {
            if (Directory.Exists(_testTempDir))
            {
                Directory.Delete(_testTempDir, true);
            }
        }
        catch
        {
            // Ignore cleanup errors
        }
    }

    [Fact]
    public void Registry_CreateDefaultRegistry_ContainsAll15Hubs()
    {
        // Act
        var registry = CategoryExploreRegistryDto.CreateDefaultRegistry();

        // Assert
        var expectedHubSlugs = new[]
        {
            "study-essentials",
            "fashion",
            "travel-gear",
            "luggage-bags",
            "mobiles",
            "electronics",
            "appliances",
            "kitchen-appliances",
            "beauty",
            "health-care",
            "food",
            "room-living",
            "story-books",
            "premium-hub",
            "gaming-hub",
            "sports-hub"
        };

        foreach (var slug in expectedHubSlugs)
        {
            var hub = registry.GetHub(slug);
            Assert.NotNull(hub);
            Assert.False(string.IsNullOrWhiteSpace(hub.HubName));
            Assert.NotEmpty(hub.Categories);

            foreach (var cat in hub.Categories)
            {
                Assert.False(string.IsNullOrWhiteSpace(cat.Name));
                Assert.False(string.IsNullOrWhiteSpace(cat.Slug));
                Assert.NotEmpty(cat.Subcategories);
            }
        }
    }

    [Theory]
    [InlineData("luggage", "travel-gear")]
    [InlineData("sports", "sports-hub")]
    [InlineData("gaming", "gaming-hub")]
    [InlineData("premium", "premium-hub")]
    [InlineData("books", "story-books")]
    [InlineData("healthcare", "health-care")]
    [InlineData("grocery", "food")]
    [InlineData("mobile", "mobiles")]
    [InlineData("electronic", "electronics")]
    [InlineData("appliance", "appliances")]
    [InlineData("room", "room-living")]
    public void Registry_GetHub_NormalizesAlternateSlugs(string inputSlug, string expectedCanonicalSlug)
    {
        var registry = CategoryExploreRegistryDto.CreateDefaultRegistry();
        var hub = registry.GetHub(inputSlug);

        Assert.NotNull(hub);
        Assert.Equal(expectedCanonicalSlug, hub.HubSlug);
    }

    [Fact]
    public async Task Service_GetHubAsync_LoadsAndCachesDefaultHub()
    {
        var service = new CategoryExploreService(_cache, _envMock.Object, _loggerMock.Object);

        var fashionHub = await service.GetHubAsync("fashion");

        Assert.NotNull(fashionHub);
        Assert.Equal("fashion", fashionHub.HubSlug);
        Assert.Equal("Fashion", fashionHub.HubName);
        Assert.True(fashionHub.Categories.Count >= 10);

        var cached = await service.GetHubAsync("fashion");
        Assert.Same(fashionHub, cached);
    }

    [Fact]
    public async Task Service_SaveHubAsync_PersistsAndLoadsUpdatedValues()
    {
        var service = new CategoryExploreService(_cache, _envMock.Object, _loggerMock.Object);

        var hub = await service.GetHubAsync("beauty");
        Assert.NotNull(hub);

        hub.Hero.HeroTitle = "Exclusive Global Beauty Bar";
        hub.Categories.Add(new CategoryExploreItemDto
        {
            Id = "beauty_custom_1",
            Name = "Ayurvedic Elixirs",
            Slug = "ayurvedic-elixirs",
            IconEmoji = "🌿",
            Subcategories = new List<string> { "Kumkumadi Tailam", "Herbal Tonics" }
        });

        var saveSuccess = await service.SaveHubAsync(hub);
        Assert.True(saveSuccess);

        // Verify retrieval from a new service instance reading from disk
        var service2 = new CategoryExploreService(new MemoryCache(new MemoryCacheOptions()), _envMock.Object, _loggerMock.Object);
        var loadedHub = await service2.GetHubAsync("beauty");

        Assert.NotNull(loadedHub);
        Assert.Equal("Exclusive Global Beauty Bar", loadedHub.Hero.HeroTitle);
        Assert.Contains(loadedHub.Categories, c => c.Slug == "ayurvedic-elixirs");
    }

    [Fact]
    public async Task Service_ResetHubDefaultsAsync_RestoresOriginalDefaults()
    {
        var service = new CategoryExploreService(_cache, _envMock.Object, _loggerMock.Object);

        var hub = await service.GetHubAsync("mobiles");
        Assert.NotNull(hub);
        hub.Hero.HeroTitle = "MODIFIED HERO TITLE";
        await service.SaveHubAsync(hub);

        var resetSuccess = await service.ResetHubDefaultsAsync("mobiles");
        Assert.True(resetSuccess);

        var resetHub = await service.GetHubAsync("mobiles");
        Assert.NotNull(resetHub);
        Assert.NotEqual("MODIFIED HERO TITLE", resetHub.Hero.HeroTitle);
    }

    [Fact]
    public async Task CategoryHubCoordinator_ResolvesExploreMode_ForExploreCategory()
    {
        var productSvcMock = new Mock<IProductService>();
        productSvcMock.Setup(p => p.SearchProductsAsync(It.IsAny<ProductListQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ProductSearchResult
            {
                Items = new List<ProductListItem>(),
                TotalCount = 0,
                Page = 1,
                PageSize = 24
            });

        var catSvcMock = new Mock<ICategoryService>();
        var studyHubMock = new Mock<IStudyHubService>();
        var fashionHubMock = new Mock<IFashionHubService>();
        var healthHubMock = new Mock<IHealthHubService>();
        var mobilesHubMock = new Mock<IMobilesHubService>();
        var appliancesHubMock = new Mock<IAppliancesHubService>();
        var beautyHubMock = new Mock<IBeautyHubService>();
        var foodHubMock = new Mock<IFoodHubService>();
        var travelHubMock = new Mock<ITravelHubService>();
        var luggageHubMock = new Mock<ILuggageHubService>();
        var electronicsHubMock = new Mock<IElectronicsHubService>();

        var exploreService = new CategoryExploreService(_cache, _envMock.Object, _loggerMock.Object);

        var coordinator = new CategoryHubCoordinator(
            productSvcMock.Object,
            catSvcMock.Object,
            studyHubMock.Object,
            fashionHubMock.Object,
            healthHubMock.Object,
            mobilesHubMock.Object,
            appliancesHubMock.Object,
            beautyHubMock.Object,
            foodHubMock.Object,
            travelHubMock.Object,
            luggageHubMock.Object,
            electronicsHubMock.Object,
            categoryExploreService: exploreService
        );

        var context = new CategoryLandingContext
        {
            Category = "fashion",
            SubcategorySlug = "men-clothing"
        };

        var model = await coordinator.CoordinateCategoryLandingAsync(context);

        Assert.True(model.IsCategoryExploreMode);
        Assert.NotNull(model.CategoryExploreHub);
        Assert.Equal("fashion", model.CategoryExploreHub.HubSlug);
        Assert.NotNull(model.ActiveExploreCategory);
        Assert.Equal("men-clothing", model.ActiveExploreCategory.Slug);
        Assert.Equal("explore", model.ViewMode);
    }

    [Fact]
    public async Task CategoryExploreController_Index_ReturnsViewWithActiveHubAndAllHubs()
    {
        var exploreService = new CategoryExploreService(_cache, _envMock.Object, _loggerMock.Object);
        var mediaServiceMock = new Mock<IMediaService>();
        var urlServiceMock = new Mock<IMediaUrlService>();
        var loggerMock = new Mock<ILogger<CategoryExploreController>>();

        var controller = new CategoryExploreController(exploreService, mediaServiceMock.Object, urlServiceMock.Object, loggerMock.Object);
        SetupControllerContext(controller);

        var result = await controller.Index("fashion");

        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<CategoryExploreHubDto>(viewResult.Model);
        Assert.Equal("fashion", model.HubSlug);

        var allHubs = Assert.IsAssignableFrom<List<CategoryExploreHubDto>>(controller.ViewBag.AllHubs);
        Assert.True(allHubs.Count >= 15);
    }

    [Fact]
    public async Task CategoryExploreController_Save_ReturnsSuccessJson()
    {
        var exploreService = new CategoryExploreService(_cache, _envMock.Object, _loggerMock.Object);
        var mediaServiceMock = new Mock<IMediaService>();
        var urlServiceMock = new Mock<IMediaUrlService>();
        var loggerMock = new Mock<ILogger<CategoryExploreController>>();

        var controller = new CategoryExploreController(exploreService, mediaServiceMock.Object, urlServiceMock.Object, loggerMock.Object);
        SetupControllerContext(controller, isAjax: true);

        var hub = await exploreService.GetHubAsync("study-essentials");
        Assert.NotNull(hub);
        hub.Hero.HeroTitle = "Updated Study Essentials Title";

        var result = await controller.Save(hub, null);

        var jsonResult = Assert.IsType<JsonResult>(result);
        var json = System.Text.Json.JsonSerializer.Serialize(jsonResult.Value);
        using var doc = System.Text.Json.JsonDocument.Parse(json);
        Assert.True(doc.RootElement.GetProperty("success").GetBoolean());
    }

    [Fact]
    public async Task CategoryExploreController_ResetDefaults_ReturnsSuccessJson()
    {
        var exploreService = new CategoryExploreService(_cache, _envMock.Object, _loggerMock.Object);
        var mediaServiceMock = new Mock<IMediaService>();
        var urlServiceMock = new Mock<IMediaUrlService>();
        var loggerMock = new Mock<ILogger<CategoryExploreController>>();

        var controller = new CategoryExploreController(exploreService, mediaServiceMock.Object, urlServiceMock.Object, loggerMock.Object);
        SetupControllerContext(controller, isAjax: true);

        var result = await controller.ResetDefaults("fashion");

        var jsonResult = Assert.IsType<JsonResult>(result);
        var json = System.Text.Json.JsonSerializer.Serialize(jsonResult.Value);
        using var doc = System.Text.Json.JsonDocument.Parse(json);
        Assert.True(doc.RootElement.GetProperty("success").GetBoolean());
    }

    private static void SetupControllerContext(ControllerBase controller, bool isAjax = false)
    {
        var httpContext = new DefaultHttpContext();
        if (isAjax)
        {
            httpContext.Request.Headers["X-Requested-With"] = "XMLHttpRequest";
        }
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()),
            new Claim(ClaimTypes.Role, "SuperAdmin")
        };
        httpContext.User = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth"));

        controller.ControllerContext = new ControllerContext
        {
            HttpContext = httpContext
        };

        if (controller is Controller mvcController)
        {
            mvcController.TempData = new TempDataDictionary(httpContext, Mock.Of<ITempDataProvider>());
        }
    }
}

using Dreamflykit.Application.Identity.Interfaces;
using Dreamflykit.Application.Identity.Models;
using Dreamflykit.Domain.Catalog;
using Dreamflykit.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Dreamflykit.Infrastructure.Identity;

public sealed class AdminSellerService : IAdminSellerService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole<Guid>> _roleManager;
    private readonly DreamflykitDbContext _dbContext;

    public AdminSellerService(
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole<Guid>> roleManager,
        DreamflykitDbContext dbContext)
    {
        _userManager = userManager;
        _roleManager = roleManager;
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<AdminSellerSummary>> GetSellersAsync(
        string? search,
        CancellationToken cancellationToken = default)
    {
        var sellerUsers = await _userManager.GetUsersInRoleAsync("Seller");
        var sellerList = sellerUsers.AsEnumerable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            sellerList = sellerList.Where(u =>
                (u.Email != null && u.Email.ToLower().Contains(term)) ||
                u.FirstName.ToLower().Contains(term) ||
                u.LastName.ToLower().Contains(term) ||
                (u.PhoneNumber != null && u.PhoneNumber.Contains(term)));
        }

        var sellers = sellerList.OrderBy(u => u.FirstName).ThenBy(u => u.LastName).ToList();
        var sellerIds = sellers.Select(s => s.Id).ToList();

        var productStats = await _dbContext.Products
            .AsNoTracking()
            .Where(p => p.SellerId.HasValue && sellerIds.Contains(p.SellerId.Value))
            .GroupBy(p => p.SellerId!.Value)
            .Select(g => new
            {
                SellerId = g.Key,
                Total = g.Count(),
                Pending = g.Count(p => p.ApprovalStatus == ProductApprovalStatus.PendingApproval),
                Approved = g.Count(p => p.ApprovalStatus == ProductApprovalStatus.Approved)
            })
            .ToDictionaryAsync(x => x.SellerId, cancellationToken);

        var categoryAssignments = await _dbContext.SellerCategoryAssignments
            .AsNoTracking()
            .Where(a => sellerIds.Contains(a.SellerId))
            .Join(_dbContext.Categories, a => a.CategoryId, c => c.Id, (a, c) => new { a.SellerId, c.Name })
            .ToListAsync(cancellationToken);

        var sellerCategoryMap = categoryAssignments
            .GroupBy(x => x.SellerId)
            .ToDictionary(g => g.Key, g => g.Select(x => x.Name).ToList());

        var list = new List<AdminSellerSummary>();
        foreach (var s in sellers)
        {
            var isLocked = await _userManager.IsLockedOutAsync(s);
            productStats.TryGetValue(s.Id, out var stats);
            var assignedCats = sellerCategoryMap.GetValueOrDefault(s.Id, new List<string>());

            list.Add(new AdminSellerSummary
            {
                SellerId = s.Id,
                FullName = $"{s.FirstName} {s.LastName}".Trim(),
                Email = s.Email ?? "N/A",
                PhoneNumber = s.PhoneNumber ?? "N/A",
                IsActive = s.IsActive,
                IsLockedOut = isLocked,
                TotalProducts = stats?.Total ?? 0,
                PendingProducts = stats?.Pending ?? 0,
                ApprovedProducts = stats?.Approved ?? 0,
                AssignedCategoryNames = assignedCats
            });
        }

        return list;
    }

    public async Task<IReadOnlyList<Category>> GetActiveCategoriesAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.Categories
            .AsNoTracking()
            .Where(c => c.IsActive)
            .OrderBy(c => c.DisplayOrder)
            .ThenBy(c => c.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<AdminActionResult> CreateSellerAsync(
        CreateSellerCommand command,
        CancellationToken cancellationToken = default)
    {
        var normalizedEmail = command.Email.Trim().ToLowerInvariant();
        var existingUser = await _userManager.FindByEmailAsync(normalizedEmail);
        if (existingUser != null)
        {
            return AdminActionResult.Fail("A user account with this email address already exists.", field: "Email");
        }

        if (!await _roleManager.RoleExistsAsync("Seller"))
        {
            await _roleManager.CreateAsync(new IdentityRole<Guid>("Seller"));
        }

        var seller = new ApplicationUser
        {
            UserName = normalizedEmail,
            Email = normalizedEmail,
            FirstName = command.FirstName.Trim(),
            LastName = command.LastName.Trim(),
            PhoneNumber = command.PhoneNumber.Trim(),
            EmailConfirmed = true,
            PhoneNumberConfirmed = true,
            IsActive = command.IsActive
        };

        var result = await _userManager.CreateAsync(seller, command.Password);
        if (!result.Succeeded)
        {
            return AdminActionResult.Fail(
                "Unable to create seller account.",
                errors: result.Errors.Select(e => e.Description).ToList());
        }

        await _userManager.AddToRoleAsync(seller, "Seller");

        if (command.SelectedCategoryIds.Count > 0)
        {
            foreach (var catId in command.SelectedCategoryIds.Distinct())
            {
                _dbContext.SellerCategoryAssignments.Add(new SellerCategoryAssignment(seller.Id, catId));
            }
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        return AdminActionResult.Ok(
            $"Seller account for '{seller.FirstName} {seller.LastName}' ({seller.Email}) created successfully with {command.SelectedCategoryIds.Count} authorized categories! They can now log in at /Seller/Login.");
    }

    public async Task<AdminSellerDetails?> GetSellerForEditAsync(
        Guid sellerId,
        CancellationToken cancellationToken = default)
    {
        var seller = await _userManager.FindByIdAsync(sellerId.ToString());
        if (seller is null)
        {
            return null;
        }

        var assignedCategoryIds = await _dbContext.SellerCategoryAssignments
            .Where(a => a.SellerId == sellerId)
            .Select(a => a.CategoryId)
            .ToListAsync(cancellationToken);

        return new AdminSellerDetails
        {
            SellerId = seller.Id,
            FirstName = seller.FirstName,
            LastName = seller.LastName,
            Email = seller.Email ?? string.Empty,
            PhoneNumber = seller.PhoneNumber ?? string.Empty,
            IsActive = seller.IsActive,
            SelectedCategoryIds = assignedCategoryIds
        };
    }

    public async Task<AdminActionResult> UpdateSellerAsync(
        UpdateSellerCommand command,
        CancellationToken cancellationToken = default)
    {
        var seller = await _userManager.FindByIdAsync(command.SellerId.ToString());
        if (seller is null)
        {
            return AdminActionResult.NotFound();
        }

        seller.FirstName = command.FirstName.Trim();
        seller.LastName = command.LastName.Trim();
        seller.PhoneNumber = command.PhoneNumber.Trim();
        seller.IsActive = command.IsActive;

        await _userManager.UpdateAsync(seller);

        var currentAssignments = await _dbContext.SellerCategoryAssignments
            .Where(a => a.SellerId == command.SellerId)
            .ToListAsync(cancellationToken);

        _dbContext.SellerCategoryAssignments.RemoveRange(currentAssignments);

        if (command.SelectedCategoryIds.Count > 0)
        {
            foreach (var catId in command.SelectedCategoryIds.Distinct())
            {
                _dbContext.SellerCategoryAssignments.Add(new SellerCategoryAssignment(command.SellerId, catId));
            }
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        return AdminActionResult.Ok(
            $"Seller '{seller.FirstName} {seller.LastName}' profile and category permissions updated successfully.");
    }

    public async Task<AdminActionResult> ToggleSellerLockAsync(
        Guid sellerId,
        CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(sellerId.ToString());
        if (user is null)
        {
            return AdminActionResult.NotFound();
        }

        var isLocked = await _userManager.IsLockedOutAsync(user);
        if (isLocked)
        {
            await _userManager.SetLockoutEndDateAsync(user, null);
            return AdminActionResult.Ok($"Seller account '{user.Email}' has been unlocked.");
        }

        await _userManager.SetLockoutEndDateAsync(user, DateTimeOffset.UtcNow.AddYears(100));
        return AdminActionResult.Ok($"Seller account '{user.Email}' has been locked out.");
    }
}

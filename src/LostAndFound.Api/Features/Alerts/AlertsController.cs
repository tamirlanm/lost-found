
using System.ComponentModel.DataAnnotations;
using LostAndFound.Api.Features.Identity;
using LostAndFound.Api.Features.Items;
using LostAndFound.Api.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Identity.Web.Resource;

namespace LostAndFound.Api.Features.Alerts;

[ApiController]
[Route("api/alerts")]
[Authorize]
[RequiredScope("access_as_user")]
public sealed class AlertsController(AppDbContext db) : ControllerBase
{
    [HttpPut("searches/{id}")]
    public async Task<IActionResult> Save(
        [RegularExpression("^[a-zA-Z0-9_-]{1,64}$")] string id,
        SaveSearchRequest request,
        CancellationToken cancellationToken)
    {
        if (User.GetUserId() is not { } userId)
            return Unauthorized();

        if (request.Places.Any(place => !SavedSearch.CampusPlaces.Contains(place)))
        {
            ModelState.AddModelError(nameof(request.Places), "Select a campus place.");
            return ValidationProblem(ModelState);
        }

        var places = request.Places.Distinct().ToArray();

        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO "SavedSearches"
                ("UserId", "Id", "Name", "Category", "Places", "Query",
                 "BrowserNotifications", "Enabled", "Deleted")
            VALUES
                ({userId}, {id}, {request.Name.Trim()}, {(int?)request.Category},
                 {places}, {request.Query?.Trim()},
                 {request.BrowserNotifications}, {request.Enabled}, FALSE)
            ON CONFLICT ("UserId", "Id") DO NOTHING
            """, cancellationToken);

        return NoContent();
    }

    [HttpGet]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        if (User.GetUserId() is not { } userId)
            return Unauthorized();

        var inbox = db.SavedSearchNotifications.AsNoTracking()
            .Where(n => n.UserId == userId);

        var searches = await db.SavedSearches.AsNoTracking()
            .Where(s => s.UserId == userId && !s.Deleted)
            .OrderBy(s => s.Name)
            .ThenBy(s => s.Id)
            .Select(s => new
            {
                s.Id,
                s.Name,
                s.Category,
                s.Places,
                s.Query,
                s.BrowserNotifications,
                s.Enabled,
                NewMatches = inbox.Count(n => n.SearchId == s.Id && !n.SeenInSearch)
            })
            .ToListAsync(cancellationToken);

        var notifications = await inbox
            .OrderByDescending(n => n.CreatedAt)
            .ThenByDescending(n => n.Id)
            .Take(100)
            .Select(n => new
            {
                n.Id,
                n.SearchName,
                ItemNumber = n.Item.Number,
                ItemName = n.Item.Name,
                n.Item.Cabinet,
                n.CreatedAt,
                n.BrowserNotifications,
                n.Read
            })
            .ToListAsync(cancellationToken);

        var unreadCount = await inbox.CountAsync(n => !n.Read, cancellationToken);

        return Ok(new { searches, notifications, unreadCount });
    }

    [HttpPatch("searches/{id}")]
    public async Task<IActionResult> UpdateSearch(
        string id,
        UpdateSearchRequest request,
        CancellationToken cancellationToken)
    {
        if (User.GetUserId() is not { } userId)
            return Unauthorized();

        var updated = await db.SavedSearches
            .Where(s => s.UserId == userId && s.Id == id && !s.Deleted)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(s => s.Enabled, s => request.Enabled ?? s.Enabled)
                .SetProperty(
                    s => s.BrowserNotifications,
                    s => request.BrowserNotifications ?? s.BrowserNotifications),
                cancellationToken);

        return updated == 0 ? NotFound() : NoContent();
    }

    [HttpDelete("searches/{id}")]
    public async Task<IActionResult> DeleteSearch(
        string id,
        CancellationToken cancellationToken)
    {
        if (User.GetUserId() is not { } userId)
            return Unauthorized();

        await db.SavedSearches
            .Where(s => s.UserId == userId && s.Id == id && !s.Deleted)
            .ExecuteUpdateAsync(setters => setters.SetProperty(s => s.Deleted, true),
                cancellationToken);

        return NoContent();
    }

    [HttpPatch("notifications/{id:guid}/read")]
    public async Task<IActionResult> MarkRead(
        Guid id,
        CancellationToken cancellationToken)
    {
        if (User.GetUserId() is not { } userId)
            return Unauthorized();

        await db.SavedSearchNotifications
            .Where(n => n.UserId == userId && n.Id == id && !n.Read)
            .ExecuteUpdateAsync(setters => setters.SetProperty(n => n.Read, true),
                cancellationToken);

        return NoContent();
    }

    [HttpPatch("notifications/read")]
    public async Task<IActionResult> MarkAllRead(CancellationToken cancellationToken)
    {
        if (User.GetUserId() is not { } userId)
            return Unauthorized();

        await db.SavedSearchNotifications
            .Where(n => n.UserId == userId && !n.Read)
            .ExecuteUpdateAsync(setters => setters.SetProperty(n => n.Read, true),
                cancellationToken);

        return NoContent();
    }

    [HttpPatch("searches/{id}/seen")]
    public async Task<IActionResult> MarkMatchesSeen(
        string id,
        CancellationToken cancellationToken)
    {
        if (User.GetUserId() is not { } userId)
            return Unauthorized();

        await db.SavedSearchNotifications
            .Where(n => n.UserId == userId && n.SearchId == id && !n.SeenInSearch)
            .ExecuteUpdateAsync(setters => setters.SetProperty(n => n.SeenInSearch, true),
                cancellationToken);

        return NoContent();
    }
}

public sealed record SaveSearchRequest(
    [Required, StringLength(250)] string Name,
    [EnumDataType(typeof(ItemCategory))] ItemCategory? Category,
    [Required, MaxLength(6)] string[] Places,
    [StringLength(250)] string? Query,
    bool BrowserNotifications,
    bool Enabled);

public sealed record UpdateSearchRequest(
    bool? Enabled,
    bool? BrowserNotifications);
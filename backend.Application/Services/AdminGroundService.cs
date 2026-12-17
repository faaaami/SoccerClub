using backend.Application.Common.Paging;
using backend.Application.Common.Exceptions;
using backend.Application.Common.Scheduling;
using backend.Application.DTOs.Admin.Grounds;
using backend.Application.Interfaces.Repositories;
using backend.Application.Interfaces.Services;
using backend.Domain.Entities;
using backend.Domain.Enums;

namespace backend.Application.Services;

public class AdminGroundService : IAdminGroundService
{
    private const int NameMaxLength = 150;
    private const int AddressMaxLength = 300;
    private const int DescriptionMaxLength = 2000;
    private const int PhotoUrlMaxLength = 500;

    private readonly IAdminGroundRepository _grounds;

    public AdminGroundService(IAdminGroundRepository grounds)
    {
        _grounds = grounds;
    }

    public async Task<PagedResult<AdminGroundSummary>> SearchAsync(string? search, string? emirate, string? active, PageRequest page, CancellationToken cancellationToken = default)
    {
        var rows = await _grounds.SearchAsync(
            string.IsNullOrWhiteSpace(search) ? null : search.Trim(),
            ParseEmirate(emirate),
            ParseActive(active),
            page,
            cancellationToken);

        return rows.Map(r => new AdminGroundSummary(
            r.Id, r.Name, r.Address, r.Emirate.ToString(), r.HourlyRate, r.IsActive, r.PhotoCount, r.HasBookings));
    }

    public Task<IReadOnlyList<AdminGroundOption>> GetOptionsAsync(CancellationToken cancellationToken = default) =>
        _grounds.GetOptionsAsync(cancellationToken);

    public async Task<AdminGroundDetail> GetAsync(Guid id, CancellationToken cancellationToken = default) =>
        await ToDetailAsync(await RequireGroundAsync(id, cancellationToken), cancellationToken);

    public async Task<AdminGroundDetail> CreateAsync(GroundDetailsRequest request, CancellationToken cancellationToken = default)
    {
        var ground = new Ground { IsActive = true };
        ApplyDetails(ground, request);

        await _grounds.AddAsync(ground, cancellationToken);

        return await ToDetailAsync(ground, cancellationToken);
    }

    public async Task<AdminGroundDetail> UpdateAsync(Guid id, GroundDetailsRequest request, CancellationToken cancellationToken = default)
    {
        var ground = await RequireGroundAsync(id, cancellationToken);
        ApplyDetails(ground, request);
        ground.UpdatedAtUtc = DateTime.UtcNow;

        await _grounds.UpdateAsync(ground, cancellationToken);

        return await ToDetailAsync(ground, cancellationToken);
    }

    public async Task<AdminGroundDetail> SetStatusAsync(Guid id, bool? isActive, CancellationToken cancellationToken = default)
    {
        if (isActive is null)
        {
            throw new ValidationException("IsActive is required.");
        }

        var ground = await RequireGroundAsync(id, cancellationToken);
        ground.IsActive = isActive.Value;
        ground.UpdatedAtUtc = DateTime.UtcNow;

        await _grounds.UpdateAsync(ground, cancellationToken);

        return await ToDetailAsync(ground, cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var ground = await RequireGroundAsync(id, cancellationToken);

        // Bookings are never deleted, so a ground with bookings can't be removed.
        if (await _grounds.HasBookingsAsync(id, cancellationToken))
        {
            throw new ConflictException("This ground has bookings, so it can't be deleted. Deactivate it instead.");
        }

        await _grounds.DeleteAsync(ground, cancellationToken);
    }

    public async Task<IReadOnlyList<AdminGroundPhoto>> ListPhotosAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var ground = await RequireGroundAsync(id, cancellationToken);

        return ground.Photos.OrderBy(p => p.SortOrder).Select(ToPhoto).ToList();
    }

    public async Task<AdminGroundPhoto> AddPhotoAsync(Guid id, GroundPhotoRequest request, CancellationToken cancellationToken = default)
    {
        var ground = await RequireGroundAsync(id, cancellationToken);
        ValidatePhoto(request);

        var photo = new GroundPhoto
        {
            GroundId = ground.Id,
            ImageUrl = request.ImageUrl.Trim(),
            SortOrder = request.SortOrder
        };

        await _grounds.AddPhotoAsync(photo, cancellationToken);

        return ToPhoto(photo);
    }

    public async Task<AdminGroundPhoto> UpdatePhotoAsync(Guid id, Guid photoId, GroundPhotoRequest request, CancellationToken cancellationToken = default)
    {
        ValidatePhoto(request);

        var photo = await _grounds.GetPhotoAsync(id, photoId, cancellationToken)
            ?? throw new NotFoundException("Photo not found.");

        photo.ImageUrl = request.ImageUrl.Trim();
        photo.SortOrder = request.SortOrder;

        await _grounds.UpdatePhotoAsync(photo, cancellationToken);

        return ToPhoto(photo);
    }

    public async Task DeletePhotoAsync(Guid id, Guid photoId, CancellationToken cancellationToken = default)
    {
        var photo = await _grounds.GetPhotoAsync(id, photoId, cancellationToken)
            ?? throw new NotFoundException("Photo not found.");

        await _grounds.DeletePhotoAsync(photo, cancellationToken);
    }

    private async Task<Ground> RequireGroundAsync(Guid id, CancellationToken cancellationToken) =>
        await _grounds.GetByIdAsync(id, cancellationToken) ?? throw new NotFoundException("Ground not found.");

    private static void ApplyDetails(Ground ground, GroundDetailsRequest request)
    {
        var name = request.Name?.Trim() ?? string.Empty;
        if (name.Length == 0 || name.Length > NameMaxLength)
        {
            throw new ValidationException($"Name is required and must be at most {NameMaxLength} characters.");
        }

        var address = request.Address?.Trim() ?? string.Empty;
        if (address.Length == 0 || address.Length > AddressMaxLength)
        {
            throw new ValidationException($"Address is required and must be at most {AddressMaxLength} characters.");
        }

        var description = request.Description?.Trim();
        if (description?.Length > DescriptionMaxLength)
        {
            throw new ValidationException($"Description must be at most {DescriptionMaxLength} characters.");
        }

        var emirate = ParseEmirate(request.Emirate) ?? throw new ValidationException("Emirate is required.");

        if (request.HourlyRate <= 0)
        {
            throw new ValidationException("Hourly rate must be greater than 0.");
        }

        if (!request.AllowsSixtyMinutes && !request.AllowsNinetyMinutes)
        {
            throw new ValidationException("At least one of 60 or 90 minutes must be allowed.");
        }

        if (request.ClosingTime <= request.OpeningTime)
        {
            throw new ValidationException("Closing time must be after opening time.");
        }

        ground.Name = name;
        ground.Description = string.IsNullOrEmpty(description) ? null : description;
        ground.Address = address;
        ground.Emirate = emirate;
        ground.HourlyRate = request.HourlyRate;
        ground.AllowsSixtyMinutes = request.AllowsSixtyMinutes;
        ground.AllowsNinetyMinutes = request.AllowsNinetyMinutes;
        ground.OpeningTime = request.OpeningTime;
        ground.ClosingTime = request.ClosingTime;
    }

    private static void ValidatePhoto(GroundPhotoRequest request)
    {
        var url = request.ImageUrl?.Trim() ?? string.Empty;

        var isWebAddress = Uri.TryCreate(url, UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);

        if (url.Length == 0 || url.Length > PhotoUrlMaxLength || !isWebAddress)
        {
            throw new ValidationException($"Photo URL must be an http or https address of at most {PhotoUrlMaxLength} characters.");
        }

        if (request.SortOrder < 0)
        {
            throw new ValidationException("Sort order can't be negative.");
        }
    }

    private async Task<AdminGroundDetail> ToDetailAsync(Ground ground, CancellationToken cancellationToken)
    {
        var hasBookings = await _grounds.HasBookingsAsync(ground.Id, cancellationToken);
        var blocks = await _grounds.GetBlocksFromAsync(ground.Id, DateTime.UtcNow, cancellationToken);

        return new AdminGroundDetail(
            ground.Id,
            ground.Name,
            ground.Description,
            ground.Address,
            ground.Emirate.ToString(),
            ground.HourlyRate,
            ground.AllowsSixtyMinutes,
            ground.AllowsNinetyMinutes,
            ground.OpeningTime,
            ground.ClosingTime,
            ground.IsActive,
            hasBookings,
            ground.Photos.OrderBy(p => p.SortOrder).Select(ToPhoto).ToList(),
            blocks.Select(b => new AdminGroundBlock(
                b.Id,
                UaeTime.ToDate(b.StartUtc),
                UaeTime.ToTime(b.StartUtc),
                UaeTime.ToTime(b.EndUtc),
                b.Reason)).ToList());
    }

    private static AdminGroundPhoto ToPhoto(GroundPhoto photo) =>
        new(photo.Id, photo.ImageUrl, photo.SortOrder);

    private static UaeEmirate? ParseEmirate(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        if (!Enum.TryParse<UaeEmirate>(value, ignoreCase: true, out var parsed) || !Enum.IsDefined(parsed))
        {
            throw new ValidationException("Unknown emirate.");
        }

        return parsed;
    }

    private static bool? ParseActive(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        if (!bool.TryParse(value, out var active))
        {
            throw new ValidationException("Active must be true or false.");
        }

        return active;
    }
}

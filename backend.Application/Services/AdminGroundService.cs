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
    private readonly IBookingRepository _bookings;   // for LockGroundAsync
    private readonly ITransactionRunner _transactions;

    public AdminGroundService(IAdminGroundRepository grounds, IBookingRepository bookings, ITransactionRunner transactions)
    {
        _grounds = grounds;
        _bookings = bookings;
        _transactions = transactions;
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

    // Changing hours or session lengths must not leave upcoming bookings outside the new rules.
    // The ground is locked first, so a customer can't book a slot while the change is being checked.
    public Task<AdminGroundDetail> UpdateAsync(Guid id, GroundDetailsRequest request, CancellationToken cancellationToken = default) =>
        _transactions.ExecuteAsync(async () =>
        {
            await _bookings.LockGroundAsync(id, cancellationToken);

            var ground = await RequireGroundAsync(id, cancellationToken);
            ApplyDetails(ground, request);

            var upcoming = await _grounds.GetUpcomingConfirmedBookingsAsync(id, DateTime.UtcNow, cancellationToken);
            var misfits = upcoming.Where(b => !FitsSchedule(ground, b)).ToList();

            if (misfits.Count > 0)
            {
                var first = misfits[0];
                throw new ConflictException(
                    $"{Plural(misfits.Count, "upcoming booking")} would fall outside the new opening hours or session lengths. " +
                    $"The first is on {UaeTime.ToDate(first.Start):yyyy-MM-dd} at {UaeTime.ToTime(first.Start):HH:mm}. " +
                    "Move or cancel them first.");
            }

            ground.UpdatedAtUtc = DateTime.UtcNow;
            await _grounds.UpdateAsync(ground, cancellationToken);

            return await ToDetailAsync(ground, cancellationToken);
        }, cancellationToken);

    // A deactivated ground disappears from the site, so it can't still have customers coming to play.
    public async Task<AdminGroundDetail> SetStatusAsync(Guid id, bool? isActive, CancellationToken cancellationToken = default)
    {
        if (isActive is null)
        {
            throw new ValidationException("IsActive is required.");
        }

        return await _transactions.ExecuteAsync(async () =>
        {
            await _bookings.LockGroundAsync(id, cancellationToken);

            var ground = await RequireGroundAsync(id, cancellationToken);

            if (!isActive.Value && ground.IsActive)
            {
                var upcoming = await _grounds.GetUpcomingConfirmedBookingsAsync(id, DateTime.UtcNow, cancellationToken);
                if (upcoming.Count > 0)
                {
                    throw new ConflictException(
                        $"This ground has {Plural(upcoming.Count, "upcoming booking")}. Move or cancel them before deactivating it.");
                }
            }

            ground.IsActive = isActive.Value;
            ground.UpdatedAtUtc = DateTime.UtcNow;
            await _grounds.UpdateAsync(ground, cancellationToken);

            return await ToDetailAsync(ground, cancellationToken);
        }, cancellationToken);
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

    // True if the booking is still a session length the ground allows, inside its opening hours on that day.
    private static bool FitsSchedule(Ground ground, TimeRange booking)
    {
        var minutes = (int)(booking.End - booking.Start).TotalMinutes;
        var lengthAllowed = minutes switch
        {
            60 => ground.AllowsSixtyMinutes,
            90 => ground.AllowsNinetyMinutes,
            _ => true
        };

        var date = UaeTime.ToDate(booking.Start);

        return lengthAllowed
            && booking.Start >= UaeTime.ToUtc(date, ground.OpeningTime)
            && booking.End <= UaeTime.ToUtc(date, ground.ClosingTime);
    }

    private static string Plural(int count, string noun) => count == 1 ? $"1 {noun}" : $"{count} {noun}s";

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

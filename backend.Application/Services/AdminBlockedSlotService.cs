using backend.Application.Common.Exceptions;
using backend.Application.Common.Scheduling;
using backend.Application.DTOs.Admin.BlockedSlots;
using backend.Application.Interfaces.Repositories;
using backend.Application.Interfaces.Services;
using backend.Domain.Entities;

namespace backend.Application.Services;

public class AdminBlockedSlotService : IAdminBlockedSlotService
{
    private const int ReasonMaxLength = 200;

    private readonly IAdminBlockedSlotRepository _blocks;
    private readonly IBookingRepository _bookings;   // for LockGroundAsync
    private readonly ITransactionRunner _transactions;

    public AdminBlockedSlotService(IAdminBlockedSlotRepository blocks, IBookingRepository bookings, ITransactionRunner transactions)
    {
        _blocks = blocks;
        _bookings = bookings;
        _transactions = transactions;
    }

    public async Task<IReadOnlyList<BlockedSlotResponse>> ListAsync(Guid? groundId, DateOnly? date, CancellationToken cancellationToken = default)
    {
        // Without a date, list blocks for today (UAE time).
        var day = date ?? UaeTime.ToDate(DateTime.UtcNow);
        var from = UaeTime.ToUtc(day, TimeOnly.MinValue);
        var to = UaeTime.ToUtc(day.AddDays(1), TimeOnly.MinValue);

        var rows = await _blocks.GetForDayAsync(groundId, from, to, cancellationToken);
        return rows.Select(ToResponse).ToList();
    }

    public async Task<BlockedSlotResponse> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var slot = await _blocks.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Blocked slot not found.");
        return ToResponse(slot);
    }

    public Task<BlockedSlotResponse> CreateAsync(Guid adminUserId, BlockedSlotRequest request, CancellationToken cancellationToken = default) =>
        _transactions.ExecuteAsync(async () =>
        {
            var (startUtc, endUtc, reason) = await ValidateAsync(request, cancellationToken);

            // Lock the ground so a booking can't be saved at the same moment.
            await _bookings.LockGroundAsync(request.GroundId, cancellationToken);
            await EnsureNoConflictsAsync(request.GroundId, startUtc, endUtc, null, cancellationToken);

            var slot = new BlockedSlot
            {
                GroundId = request.GroundId,
                StartUtc = startUtc,
                EndUtc = endUtc,
                Reason = reason,
                CreatedByUserId = adminUserId
            };

            await _blocks.AddAsync(slot, cancellationToken);
            return await Reload(slot.Id, cancellationToken);
        }, cancellationToken);

    public Task<BlockedSlotResponse> UpdateAsync(Guid id, BlockedSlotRequest request, CancellationToken cancellationToken = default) =>
        _transactions.ExecuteAsync(async () =>
        {
            var slot = await _blocks.GetByIdAsync(id, cancellationToken)
                ?? throw new NotFoundException("Blocked slot not found.");

            // Past blocks are read-only, so the history stays accurate.
            if (slot.EndUtc <= DateTime.UtcNow)
            {
                throw new ConflictException("A block that has already ended can't be changed.");
            }

            var (startUtc, endUtc, reason) = await ValidateAsync(request, cancellationToken);

            await _bookings.LockGroundAsync(request.GroundId, cancellationToken);
            await EnsureNoConflictsAsync(request.GroundId, startUtc, endUtc, id, cancellationToken);

            slot.GroundId = request.GroundId;
            slot.StartUtc = startUtc;
            slot.EndUtc = endUtc;
            slot.Reason = reason;

            await _blocks.UpdateAsync(slot, cancellationToken);
            // Reload so the ground name matches the ground the block was moved to.
            return await Reload(id, cancellationToken);
        }, cancellationToken);

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var slot = await _blocks.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Blocked slot not found.");

        if (slot.EndUtc <= DateTime.UtcNow)
        {
            throw new ConflictException("A block that has already ended can't be deleted.");
        }

        await _blocks.DeleteAsync(slot, cancellationToken);
    }

    private async Task<(DateTime StartUtc, DateTime EndUtc, string? Reason)> ValidateAsync(BlockedSlotRequest request, CancellationToken cancellationToken)
    {
        if (!await _blocks.GroundExistsAsync(request.GroundId, cancellationToken))
        {
            throw new NotFoundException("Ground not found.");
        }

        if (request.End <= request.Start)
        {
            throw new ValidationException("End time must be after start time.");
        }

        var startUtc = UaeTime.ToUtc(request.Date, request.Start);
        var endUtc = UaeTime.ToUtc(request.Date, request.End);

        if (endUtc <= DateTime.UtcNow)
        {
            throw new ValidationException("A block must end in the future.");
        }

        var reason = string.IsNullOrWhiteSpace(request.Reason) ? null : request.Reason.Trim();
        if (reason?.Length > ReasonMaxLength)
        {
            throw new ValidationException($"Reason must be at most {ReasonMaxLength} characters.");
        }

        return (startUtc, endUtc, reason);
    }

    private async Task EnsureNoConflictsAsync(Guid groundId, DateTime startUtc, DateTime endUtc, Guid? excludeId, CancellationToken cancellationToken)
    {
        var bookings = await _blocks.GetOverlappingBookingsAsync(groundId, startUtc, endUtc, cancellationToken);
        if (bookings.Count > 0)
        {
            throw new ConflictException("This time overlaps a confirmed booking.");
        }

        var blocks = await _blocks.GetOverlappingBlocksAsync(groundId, startUtc, endUtc, excludeId, cancellationToken);
        if (blocks.Count > 0)
        {
            throw new ConflictException("This time overlaps another block on this ground.");
        }
    }

    private async Task<BlockedSlotResponse> Reload(Guid id, CancellationToken cancellationToken) =>
        ToResponse(await _blocks.GetReadOnlyAsync(id, cancellationToken) ?? throw new NotFoundException("Blocked slot not found."));

    private static BlockedSlotResponse ToResponse(BlockedSlot slot) =>
        new(
            slot.Id,
            slot.GroundId,
            slot.Ground.Name,
            UaeTime.ToDate(slot.StartUtc),
            UaeTime.ToTime(slot.StartUtc),
            UaeTime.ToTime(slot.EndUtc),
            slot.Reason,
            slot.CreatedAtUtc);
}

using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using CourierParcelTrackingSystem.API.Entities;
using CourierParcelTrackingSystem.API.DTOs.Common;
using CourierParcelTrackingSystem.API.Repositories.Interfaces;
using CourierParcelTrackingSystem.API.Data; // Change this if your DbContext has a different namespace.
using CourierParcelTrackingSystem.API.Repositories;

namespace CourierParcelTrackingSystem.API.Repositories.Implementations;

public class ParcelAssignmentRepository : IParcelAssignmentRepository
{
    private readonly ApplicationDbContext _context;

    public ParcelAssignmentRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public Task<IDbContextTransaction> BeginAssignmentTransactionAsync() =>
        _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);

    public async Task AcquireAssignmentLocksAsync(
        IReadOnlyCollection<int> courierIds,
        IReadOnlyCollection<long> parcelIds)
    {
        var resources = parcelIds
            .Select(parcelId => $"ParcelAssignment:Parcel:{parcelId}")
            .Concat(courierIds.Select(courierId =>
                $"ParcelAssignment:Courier:{courierId}"))
            .OrderBy(resource => resource, StringComparer.Ordinal);

        foreach (var resource in resources)
        {
            await using var command = _context.Database
                .GetDbConnection()
                .CreateCommand();
            command.Transaction = _context.Database
                .CurrentTransaction?
                .GetDbTransaction();
            command.CommandText =
                "DECLARE @result int; " +
                "EXEC @result = sys.sp_getapplock " +
                "@Resource = @resource, @LockMode = 'Exclusive', " +
                "@LockOwner = 'Transaction', @LockTimeout = 10000; " +
                "SELECT @result;";

            var parameter = command.CreateParameter();
            parameter.ParameterName = "@resource";
            parameter.DbType = DbType.String;
            parameter.Value = resource;
            command.Parameters.Add(parameter);

            var result = Convert.ToInt32(await command.ExecuteScalarAsync());
            if (result < 0)
            {
                throw new InvalidOperationException(
                    "Could not safely lock the selected Courier and parcels for assignment. Please retry.");
            }
        }
    }

    public async Task<(long ParcelId, int CourierId)?> GetAssignmentLockInfoAsync(
        long assignmentId)
    {
        var assignment = await _context.ParcelAssignments
            .AsNoTracking()
            .Where(item => item.ParcelAssignmentId == assignmentId)
            .Select(item => new { item.ParcelId, item.CourierId })
            .FirstOrDefaultAsync();

        return assignment is null
            ? null
            : (assignment.ParcelId, assignment.CourierId);
    }

    // Get all assignment records with pagination.
    public async Task<PagedResponseDto<ParcelAssignment>> GetPagedAsync(
        PaginationRequestDto request,
        bool? activeOnly)
    {
        IQueryable<ParcelAssignment> query = _context.ParcelAssignments
            .AsNoTracking()
            .Include(a => a.Parcel)
            .Include(a => a.Courier);

        if (activeOnly == true)
            query = query.Where(a =>
                a.UnassignedAt == null &&
                a.Parcel.IsActive &&
                !a.Parcel.IsDeleted);

        query = query.OrderByDescending(a => a.AssignedAt);

        var totalRecords = await query.CountAsync();

        var items = await query
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToListAsync();

        return new PagedResponseDto<ParcelAssignment>
        {
            Items = items,
            Page = request.Page,
            PageSize = request.PageSize,
            TotalRecords = totalRecords,
            TotalPages = (int)Math.Ceiling(
                (double)totalRecords / request.PageSize)
        };
    }

    // Get assignment details by ID.
    public async Task<ParcelAssignment?> GetByIdAsync(long assignmentId)
    {
        return await _context.ParcelAssignments
            .Include(a => a.Parcel)
            .ThenInclude(p => p.CurrentStatus)
            .Include(a => a.Parcel)
            .ThenInclude(p => p.CurrentHub)
            .Include(a => a.Parcel)
            .ThenInclude(p => p.Route)
            .ThenInclude(r => r!.OriginHub)
            .Include(a => a.Parcel)
            .ThenInclude(p => p.Route)
            .ThenInclude(r => r!.DestinationHub)
            .Include(a => a.Courier)
            .ThenInclude(c => c.Hub)
            .Include(a => a.AssignedByNavigation)
            .Include(a => a.UnassignedByNavigation)
            .FirstOrDefaultAsync(a =>
                a.ParcelAssignmentId == assignmentId);
    }

    // Get assignments that are currently active.
    public async Task<List<ParcelAssignment>> GetActiveAssignmentsAsync()
    {
        return await _context.ParcelAssignments
            .AsNoTracking()
            .Include(a => a.Parcel)
            .Include(a => a.Courier)
            .Where(a => a.UnassignedAt == null)
            .OrderByDescending(a => a.AssignedAt)
            .ToListAsync();
    }

    public Task<List<int>> GetActiveCourierIdsAsync() =>
        _context.ParcelAssignments
            .AsNoTracking()
            .Where(assignment => assignment.UnassignedAt == null)
            .Select(assignment => assignment.CourierId)
            .Distinct()
            .ToListAsync();

    public Task<List<Parcel>> GetEligibleParcelsForInitialAssignmentAsync()
    {
        return _context.Parcels
            .AsNoTracking()
            .Where(ParcelAssignmentEligibility.Eligible)
            .Include(p => p.SenderCustomer)
            .Include(p => p.CurrentStatus)
            .Include(p => p.Route)
                .ThenInclude(r => r!.OriginHub)
            .Include(p => p.Route)
                .ThenInclude(r => r!.DestinationHub)
            .Include(p => p.CurrentHub)
            .OrderByDescending(p => p.BookingDate)
            .ThenByDescending(p => p.ParcelId)
            .ToListAsync();
    }

    // Get an active parcel for assignment.
    public async Task<Parcel?> GetParcelForAssignmentAsync(long parcelId)
    {
        return await _context.Parcels
            .Include(p => p.CurrentStatus)
            .Include(p => p.CurrentHub)
            .Include(p => p.Route)
            .ThenInclude(r => r!.OriginHub)
            .Include(p => p.Route)
            .ThenInclude(r => r!.DestinationHub)
            .FirstOrDefaultAsync(p =>
                p.ParcelId == parcelId &&
                p.IsActive &&
                !p.IsDeleted);
    }

    // Get an active courier for assignment.
    public async Task<Courier?> GetCourierForAssignmentAsync(int courierId)
    {
        return await _context.Couriers
            .Include(c => c.Hub)
            .FirstOrDefaultAsync(c =>
                c.CourierId == courierId &&
                c.IsActive &&
                !c.IsDeleted &&
                c.UserId.HasValue &&
                c.User != null &&
                c.User.IsActive &&
                !c.User.IsDeleted &&
                c.User.UserRoleUsers.Any(userRole =>
                    userRole.Role.RoleName == "Courier" &&
                    userRole.Role.IsActive &&
                    !userRole.Role.IsDeleted));
    }

    // Check whether the parcel already has an active assignment.
    public async Task<bool> HasActiveAssignmentAsync(long parcelId)
    {
        return await _context.ParcelAssignments
            .AnyAsync(a =>
                a.ParcelId == parcelId &&
                a.UnassignedAt == null);
    }

    public Task<bool> IsEligibleForInitialAssignmentAsync(long parcelId)
    {
        return _context.Parcels
            .Where(ParcelAssignmentEligibility.Eligible)
            .AnyAsync(p => p.ParcelId == parcelId);
    }

    // Check whether the courier already has an active assignment.
    public async Task<bool> HasActiveAssignmentForCourierAsync(int courierId)
    {
        return await _context.ParcelAssignments
            .AnyAsync(a =>
                a.CourierId == courierId &&
                a.UnassignedAt == null);
    }

    public Task<bool> HasOtherActiveAssignmentForCourierAsync(
        int courierId,
        long excludedAssignmentId) =>
        _context.ParcelAssignments.AnyAsync(assignment =>
            assignment.CourierId == courierId &&
            assignment.ParcelAssignmentId != excludedAssignmentId &&
            assignment.UnassignedAt == null);

    public async Task<DateTime?> GetLatestDeliveryAttemptAtAsync(long parcelId)
    {
        return await _context.StatusEvents
            .Where(e =>
                e.ParcelId == parcelId &&
                e.ParcelStatus.StatusCode == "DELIVERY_ATTEMPTED")
            .OrderByDescending(e => e.EventAt)
            .ThenByDescending(e => e.StatusEventId)
            .Select(e => (DateTime?)e.EventAt)
            .FirstOrDefaultAsync();
    }

    // Add a new assignment record.
    public async Task AddAsync(ParcelAssignment assignment)
    {
        await _context.ParcelAssignments.AddAsync(assignment);
    }

    // Save all pending changes.
    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }
}

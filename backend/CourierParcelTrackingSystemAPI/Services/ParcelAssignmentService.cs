
using CourierParcelTrackingSystem.API.DTOs.Common;
using CourierParcelTrackingSystem.API.DTOs.ParcelDTO;
using CourierParcelTrackingSystem.API.DTOs.ParcelAssignmentDTO;
using CourierParcelTrackingSystem.API.Entities;
using CourierParcelTrackingSystem.API.Repositories.Interfaces;
using CourierParcelTrackingSystem.API.Services.Interfaces;

namespace CourierParcelTrackingSystem.API.Services;

public class ParcelAssignmentService : IParcelAssignmentService
{
    private readonly IParcelAssignmentRepository _repository;

    public ParcelAssignmentService(
        IParcelAssignmentRepository repository)
    {
        _repository = repository;
    }

    // Assign a parcel to an available courier.
    public async Task<ParcelAssignmentResponseDto> AssignParcelAsync(
        AssignParcelRequestDto request,
        int? assignedBy)
    {
        var assignments = await AssignParcelsAsync(
            new AssignParcelsRequestDto
            {
                ParcelIds = new List<long> { request.ParcelId },
                CourierId = request.CourierId,
                AssignmentNotes = request.AssignmentNotes
            },
            assignedBy);

        return assignments[0];
    }

    public async Task<List<ParcelAssignmentResponseDto>> AssignParcelsAsync(
        AssignParcelsRequestDto request,
        int? assignedBy)
    {
        if (request.ParcelIds is null || request.ParcelIds.Count == 0)
        {
            throw new ArgumentException(
                "Select at least one parcel to assign.");
        }

        if (request.ParcelIds.Count > 5)
        {
            throw new ArgumentException(
                "A maximum of 5 parcels can be assigned to one Courier in a single operation.");
        }

        if (request.ParcelIds.Any(parcelId => parcelId <= 0))
        {
            throw new ArgumentException(
                "Every selected parcel must have a valid ID.");
        }

        if (request.ParcelIds.Distinct().Count() != request.ParcelIds.Count)
        {
            throw new ArgumentException(
                "The selected parcel list contains duplicates.");
        }

        await using var transaction =
            await _repository.BeginAssignmentTransactionAsync();
        await _repository.AcquireAssignmentLocksAsync(
            new[] { request.CourierId },
            request.ParcelIds);

        var courier = await _repository.GetCourierForAssignmentAsync(
            request.CourierId);
        if (courier == null)
        {
            throw new KeyNotFoundException(
                "Courier not found or inactive.");
        }

        if (!courier.IsAvailable)
        {
            throw new InvalidOperationException(
                "The selected courier is BUSY and cannot receive another assignment.");
        }

        if (await _repository.HasActiveAssignmentForCourierAsync(
            request.CourierId))
        {
            throw new InvalidOperationException(
                "The selected courier already has active assignments and cannot receive another assignment.");
        }

        var parcels = new List<Parcel>(request.ParcelIds.Count);
        foreach (var parcelId in request.ParcelIds)
        {
            var parcel = await _repository.GetParcelForAssignmentAsync(parcelId);
            if (parcel == null)
            {
                throw new KeyNotFoundException(
                    $"Parcel {parcelId} was not found or is inactive.");
            }

            ParcelAssignmentHubResolver.EnsureParcelEligibleForInitialAssignment(
                parcel);

            if (await _repository.HasActiveAssignmentAsync(parcelId) ||
                !await _repository.IsEligibleForInitialAssignmentAsync(parcelId))
            {
                throw new InvalidOperationException(
                    $"Parcel {parcel.TrackingNumber} is no longer eligible for assignment or is already assigned.");
            }

            parcels.Add(parcel);
        }

        var routeId = parcels[0].RouteId;
        if (!routeId.HasValue ||
            parcels.Any(parcel => parcel.RouteId != routeId))
        {
            throw new InvalidOperationException(
                "All selected parcels must belong to the same route.");
        }

        foreach (var parcel in parcels)
        {
            EnsureCourierMatchesOperationalHub(parcel, courier);
        }

        var assignments = new List<ParcelAssignment>(parcels.Count);
        foreach (var parcel in parcels)
        {
            assignments.Add(new ParcelAssignment
            {
                ParcelId = parcel.ParcelId,
                CourierId = courier.CourierId,
                AssignedAt = await GetAssignmentTimeAsync(
                    parcel.ParcelId,
                    parcel.CurrentStatus.StatusCode),
                AssignedBy = assignedBy,
                AssignmentNotes = request.AssignmentNotes,
                Parcel = parcel,
                Courier = courier
            });
        }

        courier.IsAvailable = false;
        foreach (var assignment in assignments)
        {
            await _repository.AddAsync(assignment);
        }

        await _repository.SaveChangesAsync();
        await transaction.CommitAsync();

        return assignments.Select(MapToResponse).ToList();
    }

    // Get all assignments with pagination.
    public async Task<PagedResponseDto<ParcelAssignmentResponseDto>>
        GetPagedAsync(PaginationRequestDto request, bool? activeOnly)
    {
        var result = await _repository.GetPagedAsync(request, activeOnly);

        return new PagedResponseDto<ParcelAssignmentResponseDto>
        {
            Items = result.Items.Select(MapToResponse).ToList(),
            Page = result.Page,
            PageSize = result.PageSize,
            TotalRecords = result.TotalRecords,
            TotalPages = result.TotalPages
        };
    }

    // Get assignment details by ID.
    public async Task<ParcelAssignmentResponseDto> GetByIdAsync(
        long assignmentId)
    {
        var assignment = await _repository.GetByIdAsync(assignmentId);

        if (assignment == null)
            throw new KeyNotFoundException(
                "Parcel assignment not found.");

        return MapToResponse(assignment);
    }

    // Get all currently active assignments.
    public async Task<List<ParcelAssignmentResponseDto>>
        GetActiveAssignmentsAsync()
    {
        var assignments = await _repository.GetActiveAssignmentsAsync();

        return assignments.Select(MapToResponse).ToList();
    }

    public async Task<List<ParcelResponseDto>>
        GetEligibleParcelsForInitialAssignmentAsync()
    {
        var parcels = await _repository
            .GetEligibleParcelsForInitialAssignmentAsync();

        return parcels.Select(parcel => new ParcelResponseDto
        {
            ParcelId = parcel.ParcelId,
            TrackingNumber = parcel.TrackingNumber,
            SenderCustomerId = parcel.SenderCustomerId,
            SenderName = parcel.SenderCustomer.FullName,
            RouteId = parcel.RouteId,
            RouteName = parcel.Route?.RouteName,
            OriginHubName = parcel.Route?.OriginHub?.HubName,
            DestinationHubName = parcel.Route?.DestinationHub?.HubName,
            CurrentHubName = parcel.CurrentHub?.HubName,
            CurrentStatusId = parcel.CurrentStatusId,
            CurrentStatus = parcel.CurrentStatus.StatusName,
            BookingDate = parcel.BookingDate,
            ExpectedDeliveryDate = parcel.ExpectedDeliveryDate,
            DeliveredAt = parcel.DeliveredAt,
            TotalWeightKg = parcel.TotalWeightKg,
            DeclaredValue = parcel.DeclaredValue,
            SpecialInstructions = parcel.SpecialInstructions
        }).ToList();
    }

    // Reassign a parcel to another courier.
    public async Task<ParcelAssignmentResponseDto> ReassignParcelAsync(
        long assignmentId,
        ReassignParcelRequestDto request,
        int? reassignedBy)
    {
        var lockInfo = await _repository.GetAssignmentLockInfoAsync(assignmentId);
        if (!lockInfo.HasValue)
        {
            throw new KeyNotFoundException(
                "Parcel assignment not found.");
        }

        await using var transaction =
            await _repository.BeginAssignmentTransactionAsync();
        await _repository.AcquireAssignmentLocksAsync(
            new[] { lockInfo.Value.CourierId, request.NewCourierId },
            new[] { lockInfo.Value.ParcelId });

        var currentAssignment = await _repository.GetByIdAsync(
            assignmentId);

        if (currentAssignment == null)
            throw new KeyNotFoundException(
                "Parcel assignment not found.");

        if (currentAssignment.ParcelId != lockInfo.Value.ParcelId ||
            currentAssignment.CourierId != lockInfo.Value.CourierId)
        {
            throw new InvalidOperationException(
                "This assignment changed while the request was being processed. Refresh and try again.");
        }

        if (currentAssignment.UnassignedAt != null)
            throw new InvalidOperationException(
                "This assignment is no longer active.");

        if (currentAssignment.Courier == null)
            throw new InvalidOperationException(
                "The current courier information could not be loaded.");

        if (currentAssignment.Parcel == null)
            throw new InvalidOperationException(
                "The parcel information could not be loaded.");

        ParcelAssignmentHubResolver.EnsureParcelCanBeAssigned(
            currentAssignment.Parcel);

        var newCourier = await _repository.GetCourierForAssignmentAsync(
            request.NewCourierId);

        if (newCourier == null)
            throw new KeyNotFoundException(
                "New courier not found or inactive.");

        EnsureCourierMatchesOperationalHub(
            currentAssignment.Parcel,
            newCourier);

        if (newCourier.CourierId == currentAssignment.CourierId)
            throw new InvalidOperationException(
                "The parcel is already assigned to this courier.");

        if (!newCourier.IsAvailable)
            throw new InvalidOperationException(
                "The selected courier is not available.");

        if (await _repository.HasActiveAssignmentForCourierAsync(
            request.NewCourierId))
        {
            throw new InvalidOperationException(
                "The selected courier already has an active assignment.");
        }

        var previousCourierHasOtherAssignments =
            await _repository.HasOtherActiveAssignmentForCourierAsync(
                currentAssignment.CourierId,
                currentAssignment.ParcelAssignmentId);

        // End the previous assignment and release the old courier.
        currentAssignment.UnassignedAt = DateTime.UtcNow;
        currentAssignment.UnassignedBy = reassignedBy;

        currentAssignment.Courier.IsAvailable =
            !previousCourierHasOtherAssignments;

        // Create a new assignment to preserve assignment history.
        var newAssignment = new ParcelAssignment
        {
            ParcelId = currentAssignment.ParcelId,
            Parcel = currentAssignment.Parcel,
            CourierId = newCourier.CourierId,
            Courier = newCourier,
            AssignedAt = await GetAssignmentTimeAsync(
                currentAssignment.ParcelId,
                currentAssignment.Parcel.CurrentStatus.StatusCode),
            AssignedBy = reassignedBy,
            AssignmentNotes = request.AssignmentNotes
        };

        newCourier.IsAvailable = false;

        await _repository.AddAsync(newAssignment);
        await _repository.SaveChangesAsync();
        await transaction.CommitAsync();

        return MapToResponse(newAssignment);
    }

    // Unassign a courier from a parcel.
    public async Task UnassignParcelAsync(
        long assignmentId,
        int? unassignedBy)
    {
        var lockInfo = await _repository.GetAssignmentLockInfoAsync(assignmentId);
        if (!lockInfo.HasValue)
        {
            throw new KeyNotFoundException(
                "Parcel assignment not found.");
        }

        await using var transaction =
            await _repository.BeginAssignmentTransactionAsync();
        await _repository.AcquireAssignmentLocksAsync(
            new[] { lockInfo.Value.CourierId },
            new[] { lockInfo.Value.ParcelId });

        var assignment = await _repository.GetByIdAsync(assignmentId);

        if (assignment == null)
            throw new KeyNotFoundException(
                "Parcel assignment not found.");

        if (assignment.ParcelId != lockInfo.Value.ParcelId ||
            assignment.CourierId != lockInfo.Value.CourierId)
        {
            throw new InvalidOperationException(
                "This assignment changed while the request was being processed. Refresh and try again.");
        }

        if (assignment.UnassignedAt != null)
            throw new InvalidOperationException(
                "This assignment has already been unassigned.");

        if (assignment.Courier == null)
            throw new InvalidOperationException(
                "Courier information could not be loaded.");

        var courierHasOtherAssignments =
            await _repository.HasOtherActiveAssignmentForCourierAsync(
                assignment.CourierId,
                assignment.ParcelAssignmentId);

        assignment.UnassignedAt = DateTime.UtcNow;
        assignment.UnassignedBy = unassignedBy;

        assignment.Courier.IsAvailable = !courierHasOtherAssignments;

        await _repository.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    // Convert entity into response DTO.
    private static ParcelAssignmentResponseDto MapToResponse(
        ParcelAssignment assignment)
    {
        return new ParcelAssignmentResponseDto
        {
            ParcelAssignmentId = assignment.ParcelAssignmentId,
            ParcelId = assignment.ParcelId,
            TrackingNumber = assignment.Parcel?.TrackingNumber
                             ?? string.Empty,
            CourierId = assignment.CourierId,
            CourierName = assignment.Courier?.FullName
                          ?? string.Empty,
            EmployeeCode = assignment.Courier?.EmployeeCode
                           ?? string.Empty,
            AssignedAt = assignment.AssignedAt,
            AssignedBy = assignment.AssignedBy,
            UnassignedAt = assignment.UnassignedAt,
            UnassignedBy = assignment.UnassignedBy,
            AssignmentNotes = assignment.AssignmentNotes
        };
    }

    private static void EnsureCourierMatchesOperationalHub(
        Parcel parcel,
        Courier courier)
    {
        var operationalHub = ParcelAssignmentHubResolver.ResolveOperationalHub(parcel);
        if (operationalHub is null ||
            !operationalHub.IsActive ||
            operationalHub.IsDeleted)
        {
            throw new InvalidOperationException(
                "The parcel does not have an active operational hub for courier assignment.");
        }

        if (!courier.HubId.HasValue ||
            courier.Hub is null ||
            !courier.Hub.IsActive ||
            courier.Hub.IsDeleted)
        {
            throw new InvalidOperationException(
                "The selected courier must be assigned to an active hub.");
        }

        if (courier.HubId != operationalHub.HubId)
            throw new InvalidOperationException(
                "The selected courier is not assigned to the parcel's operational hub.");
    }

    private async Task<DateTime> GetAssignmentTimeAsync(
        long parcelId,
        string currentStatusCode)
    {
        var now = DateTime.UtcNow;
        if (!currentStatusCode.Equals(
            "DELIVERY_ATTEMPTED",
            StringComparison.OrdinalIgnoreCase))
        {
            return now;
        }

        var latestAttemptAt = await _repository
            .GetLatestDeliveryAttemptAtAsync(parcelId);
        if (!latestAttemptAt.HasValue)
        {
            throw new InvalidOperationException(
                "A delivery attempt event is required before this parcel can be retried.");
        }

        // Assignment timestamps use second precision, so advance beyond the
        // stored event time when a reassignment happens within the same second.
        var afterAttempt = latestAttemptAt.Value.AddSeconds(1);
        return now > afterAttempt ? now : afterAttempt;
    }
}
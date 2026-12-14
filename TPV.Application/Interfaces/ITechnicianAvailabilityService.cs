using TPV.Application.DTOs;

namespace TPV.Application.Interfaces;

public interface ITechnicianAvailabilityService
{
    Task<IReadOnlyList<TechnicianAvailabilityPointDto>> GetPointsAsync(string userId, bool isAdmin);

    /// <summary>Reads an inclusive range of up to 93 Colombian calendar days.</summary>
    Task<TechnicianAvailabilityResponseDto> GetAsync(int branchId, DateOnly from, DateOnly to, string userId, bool isAdmin);

    Task<IReadOnlyList<TechnicianShiftDto>> CreateShiftAsync(TechnicianShiftRequest request, string userId, bool isAdmin);
    Task UpdateShiftAsync(int id, TechnicianShiftRequest request, string userId, bool isAdmin);
    Task DeleteShiftAsync(int id, int branchId, string userId, bool isAdmin);

    Task<TechnicianAbsenceDto> CreateAbsenceAsync(TechnicianAbsenceRequest request, string userId, bool isAdmin);
    Task UpdateAbsenceAsync(int id, TechnicianAbsenceRequest request, string userId, bool isAdmin);
    Task DeleteAbsenceAsync(int id, int branchId, string userId, bool isAdmin);
}

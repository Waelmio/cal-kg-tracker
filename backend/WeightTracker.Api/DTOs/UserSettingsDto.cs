using System.ComponentModel.DataAnnotations;
using WeightTracker.Api.Models;

namespace WeightTracker.Api.DTOs;

public record UserSettingsDto(int? HeightCm, string PreferredUnit, int MinimumKcal = UserSettings.DefaultMinimumKcal);

public record UpdateUserSettingsDto(
    [Range(50, 300)] int? HeightCm,
    [RegularExpression("^(kg|lbs)$")] string PreferredUnit,
    [Range(0, 10000)] int? MinimumKcal = null);

using Nutria.Application.Profiles;

namespace Nutria.Application.Foods;

public record Diet(Profile Profile, IReadOnlyList<Food> AllowedFoods);

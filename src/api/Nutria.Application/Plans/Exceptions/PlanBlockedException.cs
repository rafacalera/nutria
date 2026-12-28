using Nutria.Application.Commons.Exceptions;

namespace Nutria.Application.Plans.Exceptions;

public class PlanBlockedException(PlanBlock block) : HandlerException(Describe(block))
{
    private static string Describe(PlanBlock block) => block switch
    {
        PlanBlock.Underage => "Plans are only for people aged 18 or over.",
        PlanBlock.UnderweightLosingWeight =>
            "Your weight is already low for your height, so we do not create a plan to lose weight. " +
            "Talk to a nutritionist or doctor.",
        PlanBlock.MissingConsent => "Accept the use of health data before generating a plan.",
        _ => throw new ArgumentOutOfRangeException(nameof(block), block, "Unknown block.")
    };
}

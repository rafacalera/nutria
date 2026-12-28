using Marten;
using Marten.Newtonsoft;
using Marten.Schema;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Newtonsoft.Json;
using Nutria.Adapters.Ai;
using Nutria.Adapters.Chats;
using Nutria.Adapters.Commons;
using Nutria.Adapters.DayLogs;
using Nutria.Adapters.Foods;
using Nutria.Adapters.Plans;
using Nutria.Adapters.Profiles;
using Nutria.Adapters.Security;
using Nutria.Adapters.Users;
using Nutria.Application.Chats;
using Nutria.Application.Chats.Outputs;
using Nutria.Application.Chats.Ports;
using Nutria.Application.Chats.Send;
using Nutria.Application.Commons.Handlers;
using Nutria.Application.Commons.Ports;
using Nutria.Application.DayLogs;
using Nutria.Application.DayLogs.AddOffPlanMeal;
using Nutria.Application.DayLogs.AddWater;
using Nutria.Application.DayLogs.ChangeItem;
using Nutria.Application.DayLogs.EditMeal;
using Nutria.Application.DayLogs.Open;
using Nutria.Application.DayLogs.Outputs;
using Nutria.Application.DayLogs.Ports;
using Nutria.Application.DayLogs.RemoveOffPlanMeal;
using Nutria.Application.DayLogs.SetMealStatus;
using Nutria.Application.DayLogs.SuggestSwaps;
using Nutria.Application.DayLogs.SwapItem;
using Nutria.Application.DayLogs.UndoWater;
using Nutria.Application.Foods;
using Nutria.Application.Foods.Ports;
using Nutria.Application.Plans;
using Nutria.Application.Plans.Confirm;
using Nutria.Application.Plans.EditMeal;
using Nutria.Application.Plans.Generate;
using Nutria.Application.Plans.Outputs;
using Nutria.Application.Plans.Ports;
using Nutria.Application.Plans.SuggestSwaps;
using Nutria.Application.Plans.SwapItem;
using Nutria.Application.Plans.Swaps;
using Nutria.Application.Profiles;
using Nutria.Application.Profiles.Create;
using Nutria.Application.Profiles.Outputs;
using Nutria.Application.Profiles.Ports;
using Nutria.Application.Users.AcceptConsent;
using Nutria.Application.Users.DeleteData;
using Nutria.Application.Users.Ports;
using Weasel.Core;

namespace Nutria.Adapters;

public static class IoC
{
    private const string ConnectionStringName = "Nutria";

    public static IServiceCollection AddCommandHandlers(this IServiceCollection services) =>
        services
            .AddScoped<ICommandHandler<AcceptConsentCommand, ConsentOutput>, AcceptConsentCommandHandler>()
            .AddScoped<ICommandHandler<CreateProfileCommand, ProfileOutput>, CreateProfileCommandHandler>()
            .AddScoped<ICommandHandler<DeleteUserDataCommand, UserDataDeleted>, DeleteUserDataCommandHandler>()
            .AddScoped<ICommandHandler<GeneratePlanCommand, PlanOutput>, GeneratePlanCommandHandler>()
            .AddScoped<ICommandHandler<EditPlanMealCommand, PlanOutput>, EditPlanMealCommandHandler>()
            .AddScoped<ICommandHandler<SwapPlanItemCommand, PlanOutput>, SwapPlanItemCommandHandler>()
            .AddScoped<ICommandHandler<ConfirmPlanCommand, PlanOutput>, ConfirmPlanCommandHandler>()
            .AddScoped<
                ICommandHandler<SuggestPlanSwapsCommand, IReadOnlyList<SwapOption>>, SuggestPlanSwapsCommandHandler>()
            .AddScoped<ICommandHandler<OpenDayCommand, DayOutput>, OpenDayCommandHandler>()
            .AddScoped<ICommandHandler<SetMealStatusCommand, DayOutput>, SetMealStatusCommandHandler>()
            .AddScoped<ICommandHandler<ChangeItemCommand, DayOutput>, ChangeItemCommandHandler>()
            .AddScoped<ICommandHandler<SwapDayItemCommand, DayOutput>, SwapDayItemCommandHandler>()
            .AddScoped<ICommandHandler<EditDayMealCommand, DayOutput>, EditDayMealCommandHandler>()
            .AddScoped<ICommandHandler<AddOffPlanMealCommand, DayOutput>, AddOffPlanMealCommandHandler>()
            .AddScoped<ICommandHandler<RemoveOffPlanMealCommand, DayOutput>, RemoveOffPlanMealCommandHandler>()
            .AddScoped<ICommandHandler<AddWaterCommand, DayOutput>, AddWaterCommandHandler>()
            .AddScoped<ICommandHandler<UndoWaterCommand, DayOutput>, UndoWaterCommandHandler>()
            .AddScoped<
                ICommandHandler<SuggestDaySwapsCommand, IReadOnlyList<SwapOption>>, SuggestDaySwapsCommandHandler>()
            .AddScoped<
                ICommandHandler<SendChatMessageCommand, IReadOnlyList<ChatMessageOutput>>,
                SendChatMessageCommandHandler>()
            .AddScoped<DietReader>()
            .AddScoped<SwapFinder>()
            .AddScoped<ActivePlanEditor>();

    public static IServiceCollection AddPorts(this IServiceCollection services, IConfiguration configuration)
    {
        services
            .AddMarten(options =>
            {
                options.Connection(
                    configuration.GetConnectionString(ConnectionStringName) ??
                    throw new InvalidOperationException(
                        $"Connection string '{ConnectionStringName}' is not configured."));
                options.UseNewtonsoftForSerialization(
                    enumStorage: EnumStorage.AsString,
                    nonPublicMembersStorage:
                        NonPublicMembersStorage.NonPublicDefaultConstructor |
                        NonPublicMembersStorage.NonPublicSetters,
                    // Marten writes .NET type names by default, and the compiler-generated type behind [..] cannot be read back.
                    configure: settings => settings.TypeNameHandling = TypeNameHandling.None);
                options.Schema.For<Food>().Identity(food => food.Code);
                options.Schema.For<Profile>().Index(profile => profile.UserId);
                options.Schema.For<Plan>().Index(plan => plan.UserId).UseOptimisticConcurrency(true);
                options.Schema.For<DayLog>()
                    .UniqueIndex(UniqueIndexType.Computed, day => day.UserId, day => day.Date)
                    .UseOptimisticConcurrency(true);
                options.Schema.For<ChatMessage>().Index(message => message.UserId);
            })
            .UseLightweightSessions()
            .InitializeWith<FoodSeeder>();

        services
            .AddDataProtection()
            .SetApplicationName("Nutria")
            .Services
            .AddOptions<KeyManagementOptions>()
            .Configure<IDocumentStore>((options, store) => options.XmlRepository = new DataProtectionKeyStore(store));

        return services
            .AddAi(configuration)
            .AddSingleton<TimeProvider>(
                new LocalTimeProvider(TimeZoneInfo.FindSystemTimeZoneById(configuration.GetValue("TimeZone", "UTC"))))
            .AddSingleton<EventQueue>()
            .AddHostedService<EventDispatcher>()
            .AddScoped<ISender, Sender>()
            .AddScoped<IUserRepository, UserRepository>()
            .AddScoped<IProfileRepository, ProfileRepository>()
            .AddScoped<IFoodRepository, FoodRepository>()
            .AddScoped<IPlanRepository, PlanRepository>()
            .AddScoped<IDayLogRepository, DayLogRepository>()
            .AddScoped<IChatMessageRepository, ChatMessageRepository>()
            .AddScoped<IUserDataEraser, UserDataEraser>();
    }
}

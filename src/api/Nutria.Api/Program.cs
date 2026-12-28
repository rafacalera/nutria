using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authorization;
using Nutria.Adapters;
using Nutria.Api.Apis;
using Nutria.Api.Authentication;
using Nutria.Api.Middlewares;
using Nutria.Api.StaticFiles;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddPorts(builder.Configuration)
    .AddCommandHandlers()
    .AddExceptionHandler<GlobalErrorHandler>()
    .AddProblemDetails()
    .ConfigureHttpJsonOptions(options =>
    {
        options.SerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false));
        options.SerializerOptions.RespectRequiredConstructorParameters = true;
        options.SerializerOptions.RespectNullableAnnotations = true;
    })
    .AddGoogleLogin(builder.Configuration);

builder.Services
    .AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

var app = builder.Build();
var webFiles = new StaticFileOptions { OnPrepareResponse = WebFileCache.Apply };

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseStaticFiles(webFiles);
app.UseAuthentication();
app.UseAuthorization();

app.MapGroup("/api")
    .MapAuthApi()
    .MapUserApi()
    .MapProfileApi()
    .MapFoodApi()
    .MapPlanApi()
    .MapDayApi()
    .MapChatApi();

app.Map("/api/{**path}", () => Results.NotFound());
app.MapFallbackToFile("index.html", webFiles).AllowAnonymous();

app.Run();

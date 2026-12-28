using System.Diagnostics;
using Catalog.Api;
using Catalog.Api.Extensions;
using Catalog.Api.Services.History;
using Catalog.Api.Services.Stroydvor;
using Catalog.Database;
using Catalog.Database.Search;
using Core.AccountAuth;
using Core.Cors;
using Core.Extensions;
using Core.RequestResponseLogger;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;

var builder = WebApplication.CreateBuilder(args);
builder.UseSharedDevelopmentHttpsCertificate("catalog-api.debug.feach.ru");

builder.Services.Configure<AppSettingsConfig>(builder.Configuration.Bind);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<ICatalogHistoryWriter, CatalogHistoryWriter>();
builder.Services.AddHttpClient<StroydvorProductClient>(client => client.Timeout = Timeout.InfiniteTimeSpan)
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
builder.Services.AddOptions<StroydvorPriceSyncOptions>()
    .Bind(builder.Configuration.GetSection(StroydvorPriceSyncOptions.SectionName))
    .Validate(StroydvorPriceSyncOptions.IsValid, "Проверьте cron из пяти полей и часовой пояс в StroydvorPriceSync")
    .ValidateOnStart();
builder.Services.AddHostedService<StroydvorPriceSyncBackgroundService>();
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new StrictStringEnumConverter()));
var appSettingsConfig = builder.Configuration.Get<AppSettingsConfig>()
                        ?? throw new InvalidOperationException($"Missing {nameof(AppSettingsConfig)}");
var apiDocEnabled = builder.Configuration.GetValue<bool>("ApiDoc:Enabled");

builder.Services
    .AddHttpContextAccessor()
    .AddHttpClient()
    .AddFluentValidation<Program>()
    .AddProblemDetails(options =>
    {
        options.CustomizeProblemDetails = context =>
            context.ProblemDetails.Extensions["traceId"] = Activity.Current?.TraceId.ToHexString()
                                                        ?? context.HttpContext.TraceIdentifier;
    })
    .AddFeatures(typeof(Program).Assembly)
    .AddDbContextPool<CatalogDbContext>(opt =>
    {
        opt.UseNpgsql(appSettingsConfig.DbConnString);
        opt.UseSnakeCaseNamingConvention();
    })
    .AddDbContextPool<DataProtectionKeyDbContext>(opt =>
    {
        if (appSettingsConfig.Authentication.Provider == AuthenticationProviderEnum.Vek)
            opt.UseSqlServer(appSettingsConfig.DataProtectionDbConnString);
        else
            opt.UseNpgsql(appSettingsConfig.DataProtectionDbConnString);
        opt.UseSnakeCaseNamingConvention();
    })
    .AddLogging(loggingBuilder =>
    {
        loggingBuilder.AddSeq(builder.Configuration.GetSection("Seq"));
        if (builder.Environment.IsDevelopment())
            loggingBuilder.AddSimpleConsole(options => options.IncludeScopes = true);
    })
    .AddDomainNameCorsPolicy(appSettingsConfig.Cors.DomainName)
    .AddMobileClientCors(appSettingsConfig.Cors.DomainName)
    .AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.WriteIndented = true;
        options.JsonSerializerOptions.Converters.Add(new StrictStringEnumConverter());
    });

builder.Services.AddDataProtection()
    .PersistKeysToDbContext<DataProtectionKeyDbContext>()
    .SetApplicationName($"{appSettingsConfig.Cookie.CookieName}({appSettingsConfig.Cookie.DomainName})");

builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.ExpireTimeSpan = TimeSpan.FromDays(30);
        options.Cookie.Name = appSettingsConfig.Cookie.CookieName;
        options.Cookie.Domain = appSettingsConfig.Cookie.DomainName;
    });

builder.Services.AddMemoryCache();
builder.Services.AddCompactMaterialsResponseCompression();

if (apiDocEnabled)
    builder.Services.AddOpenApiFromConfig<Program>(builder.Configuration).AddExcelExportOpenApi();

var app = builder.Build();
await using (var scope = app.Services.CreateAsyncScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
    var updated = await MaterialSearchTextHelper.BackfillAsync(dbContext, app.Lifetime.ApplicationStopping,
        builder.Configuration.GetValue<bool>("MaterialSearch:Rebuild"));
    if (updated > 0)
        app.Logger.LogInformation("Заполнен поисковый текст материалов: {Count}", updated);
}
await app.DataProtectionInit();
app.Use((context, next) =>
{
    context.Response.OnStarting(() =>
    {
        var request = context.Request;
        var isPublicData = (HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method))
            && context.Response.StatusCode is >= 200 and < 300 or StatusCodes.Status304NotModified
            && context.GetEndpoint()?.Metadata.GetMetadata<IAllowAnonymous>() is not null
            && (request.Path.StartsWithSegments("/api/materials")
                || request.Path.StartsWithSegments("/api/edges"));

        if (!isPublicData)
            context.Response.Headers["X-Robots-Tag"] = "noindex";
        return Task.CompletedTask;
    });
    return next(context);
});
app.UseCompactMaterialsResponseCompression();
app.UseWhen(
    context => !context.Request.Path.StartsWithSegments("/api/materials/images")
               && !context.Request.Path.StartsWithSegments("/api/edges/images"),
    branch => branch.UseMiddleware<RequestResponseLoggerMiddleware>());
if (apiDocEnabled)
{
    app.MapOpenApi(ApiDocExtensions.OpenApiFilePath);
    app.UseDocUi(app.Configuration);
}

if (app.Environment.IsProduction())
    app.UseHttpsRedirection();

app.UseDomainNameCorsPolicy(appSettingsConfig.Cors.DomainName);
app.UseAuthentication();
app.UseAuthorization();
app.UseProblemDetails();
app.MapControllers();

app.Run();

using FluentValidation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using QuestPDF.Infrastructure;
using System.Text;
using System.Text.Json.Serialization;
using TruckTrack.API.Hubs;
using TruckTrack.API.Middleware;
using TruckTrack.Core.DTOs;
using TruckTrack.Core.Repository;
using TruckTrack.Core.Security;
using TruckTrack.Core.Service;
using TruckTrack.Core.Storage;
using TruckTrack.Core.Validators;
using TruckTrack.Infra.Data;
using TruckTrack.Infra.Email;
using TruckTrack.Infra.Reports;
using TruckTrack.Infra.Repository;
using TruckTrack.Infra.Security;
using TruckTrack.Infra.Service;
using TruckTrack.Infra.Storage;
using static TruckTrack.Core.Validators.RegisterRequestValidator;


var builder = WebApplication.CreateBuilder(args);

QuestPDF.Settings.License = LicenseType.Community;
QuestPDF.Settings.UseSystemFonts = true;

// Add services to the container.

builder.Services.AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddSignalR();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
// using swagger
builder.Services.AddEndpointsApiExplorer(); // Important for minimal APIs + Swagger (so the system can find all our endpoints)
// below doing the file that describe the API.
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new()
    {
        Title = "Truck Track API",
        Version = "v1",
        Description = "Truck Tracking System API built with ASP.NET Core 10"
    });
    // adding the authorize button for swagger
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme

    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Paste the token from /api/Auth/login"

    });
    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement

    {

        [new OpenApiSecuritySchemeReference("Bearer", document)] = []

    });
});
// Register the IRepos and Services
builder.Services.AddScoped<IUserRepository, UserRepository>();
// HEAD
builder.Services.AddScoped<ICustomerRepository,CostumerRepository>();
builder.Services.AddScoped<ICustomerService, CustomersService>();
builder.Services.AddScoped<IZonesRepository, ZonesRepository>();
builder.Services.AddScoped<IZonesService, ZonesService>();
builder.Services.AddScoped<ITripRepository, TripRepository>();
builder.Services.AddScoped<ITripService, TripService>();
builder.Services.AddScoped<IAlertRepository, AlertRepository>();
builder.Services.AddScoped<IAlertService, AlertService>();
builder.Services.AddScoped<IDashboardRepository, DashboardRepository>();
builder.Services.AddScoped<IDashboardService, DashboardService>();
builder.Services.AddScoped<ITrackingService, TrackingService>();
builder.Services.AddScoped<IReportRepository, ReportRepository>();
builder.Services.AddScoped<ITripReportService, TripReportService>();
builder.Services.AddScoped<IReportFileGenerator, ExcelReportGenerator>();
builder.Services.AddScoped<IReportFileGenerator, PdfReportGenerator>();

builder.Services.AddScoped<ITruckRepository, TruckRepository>();
// main
builder.Services.AddSingleton<IPasswordHasher, BcryptPasswordHasher>();
builder.Services.AddSingleton<ITokenService, JwtTokenService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IProfileService, ProfileService>();
builder.Services.AddScoped<ITruckService, TruckService>();
builder.Services.AddScoped<INotificationRepository, NotificationRepository>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<IAuditLogRepository, AuditLogRepository>();
builder.Services.AddScoped<IAuditLogService, AuditLogService>();
builder.Services.AddScoped<IProfileImageService, LocalProfileImageService>();
builder.Services.AddSingleton<ITruckImageService, LocalTruckImageService>();
builder.Services.AddSingleton<ITirpImageService1, LoaclTripImageService>();
builder.Services.AddScoped<IEmailService, EmailService>();

builder.Services.AddScoped<IValidator<CreateAccountRequestDto>, CreateAccountRequestDtoValidator>();
builder.Services.AddScoped<IValidator<ChangePasswordRequestDto>, ChangePasswordRequestDtoValidator>();
builder.Services.AddScoped<IValidator<UpdateProfileRequestDto>, UpdateProfileRequestDtoValidator>();
builder.Services.AddValidatorsFromAssemblyContaining<CreateCustomerRequestDtoValidator>();
builder.Services.AddValidatorsFromAssemblyContaining<AssignTripRequestDtoValidator>();
builder.Services.AddValidatorsFromAssemblyContaining<CancelTripRequestDtoValidator>();
builder.Services.AddScoped<IValidator<RegisterRequestDto>, RegisterRequestValidator>();
builder.Services.AddScoped<IValidator<ResetPasswordRequestDto>, ResetPasswordRequestValidator>();
// The TruckDtoValidator..
builder.Services.AddValidatorsFromAssemblyContaining<TruckRequestDtoValidator>();
// registering the db context here..
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));
// register the exception handler..
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();
// Email Configs..
builder.Services.Configure<EmailSettings>(builder.Configuration.GetSection("Email"));
// Jwt Configs..
var jwt = builder.Configuration.GetSection("jwt").Get<JwtSetting>();
builder.Services.Configure<JwtSetting>(builder.Configuration.GetSection("jwt"));
// Activate the authintication // the jwtbearer add the jwt
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
{
    options.Events = new JwtBearerEvents
    {
        OnMessageReceived = context =>
        {
            var accessToken = context.Request.Query["access_token"];
            if (!string.IsNullOrEmpty(accessToken) &&
                context.HttpContext.Request.Path.StartsWithSegments("/hubs/location"))
            {
                context.Token = accessToken;
            }

            return Task.CompletedTask;
        }
    };

    // check the parameters of the token..
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true, // the siginature
        ValidIssuer = jwt.Issuer,
        ValidAudience = jwt.Audience,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)), // convert from string to byte
        ClockSkew = TimeSpan.FromMinutes(1) // to workout the difference in server time from one machine to another (alowing the token to pass)
    };
});
builder.Services.AddAuthorization();
// End of Jwt configs..

// CORS: allow the Angular dev server to call the API..
builder.Services.AddCors(options =>
{
    options.AddPolicy("AngularClient", policy =>
        policy.WithOrigins("http://localhost:4200")
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials());
});

// we register the services before the builder..
var app = builder.Build();


// this code will show us the swagger UI
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "Truck Track API v1");
        options.RoutePrefix = string.Empty; // Swagger at root
    });
}


// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseExceptionHandler(); 
app.UseHttpsRedirection(); // secure requests http to https
app.UseStaticFiles();
app.UseCors("AngularClient");
app.UseAuthentication();
app.UseAuthorization();
app.UseMiddleware<AuditLogMiddleware>();
app.MapControllers();
app.MapHub<LocationHub>("/hubs/location");

app.Run();

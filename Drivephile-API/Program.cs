using System.Text;
using Drivephile_API.Common.Auth;
using Drivephile_API.Common.Data;
using Drivephile_API.Common.Json;
using Drivephile_API.Modules.Files;
using Drivephile_API.Modules.Groups;
using Drivephile_API.Modules.Users;
using FluentValidation;
using FluentValidation.AspNetCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// Load JWT options from configuration
var jwtOptions = builder.Configuration.GetSection("Jwt").Get<JwtOptions>()
    ?? throw new InvalidOperationException("JWT configuration section 'Jwt' is missing or invalid.");
var minioOptions = builder.Configuration.GetSection("Minio").Get<MinioOptions>()
    ?? throw new InvalidOperationException("Minio configuration section 'Minio' is missing or invalid.");

// Register JwtOptions as a singleton for dependency injection
builder.Services.Configure<JwtOptions>(options =>
{
    options.Issuer = jwtOptions.Issuer;
    options.Audience = jwtOptions.Audience;
    options.SecretKey = jwtOptions.SecretKey;
    options.AccessTokenMinutes = jwtOptions.AccessTokenMinutes;
    options.RefreshTokenDays = jwtOptions.RefreshTokenDays;
});

builder.Services.Configure<MinioOptions>(options =>
{
    options.Endpoint = minioOptions.Endpoint;
    options.AccessKey = minioOptions.AccessKey;
    options.SecretKey = minioOptions.SecretKey;
    options.BucketName = minioOptions.BucketName;
    options.PresignedUrlExpiryMinutes = minioOptions.PresignedUrlExpiryMinutes;
});

// Database
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));

Amazon.S3.IAmazonS3 CreateMinioClient(string endpoint) => new Amazon.S3.AmazonS3Client(
    minioOptions.AccessKey,
    minioOptions.SecretKey,
    new Amazon.S3.AmazonS3Config
    {
        ServiceURL = endpoint,
        ForcePathStyle = true
    });

builder.Services.AddSingleton<Amazon.S3.IAmazonS3>(_ => CreateMinioClient(minioOptions.Endpoint));
builder.Services.AddKeyedSingleton<Amazon.S3.IAmazonS3>(MinioFileStorage.PresigningClientKey,
    (_, _) => CreateMinioClient(string.IsNullOrWhiteSpace(minioOptions.PublicEndpoint)
        ? minioOptions.Endpoint
        : minioOptions.PublicEndpoint));
builder.Services.AddScoped<IFileStorageService, MinioFileStorage>();
// Services
builder.Services.AddSingleton<IJwtTokenService, JwtTokenService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IGroupService, GroupService>();

// Validation
builder.Services.AddValidatorsFromAssemblyContaining<RegisterRequestValidator>();
builder.Services.AddFluentValidationAutoValidation();

// Authentication & Authorization
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidAudience = jwtOptions.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.SecretKey))
        };
    });
builder.Services.AddAuthorization();

// CORS
const string AllowedOrigins = "AllowedOrigins";
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() 
    ?? new[] { "http://localhost:3000", "http://localhost:5173" }; // Default to common dev origins
builder.Services.AddCors(options =>
{
    options.AddPolicy(AllowedOrigins, policyBuilder =>
    {
        policyBuilder
            .WithOrigins(allowedOrigins)
            .AllowAnyMethod()
            .AllowAnyHeader()
            .AllowCredentials();
    });
});

// API Documentation
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new Base64ByteArrayJsonConverter());
    });
builder.Services.AddOpenApi();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    context.Database.Migrate();
}

    // Configure the HTTP request pipeline.
    if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.UseHttpsRedirection();

app.UseCors(AllowedOrigins);

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

using System.Globalization;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;
using System.IdentityModel.Tokens.Jwt;

var builder = WebApplication.CreateBuilder(args);

// Add environment variables to configuration
builder.Configuration.AddEnvironmentVariables();

string jwtSecret = builder.Configuration["Jwt:Secret"] 
    ?? builder.Configuration["JWT_SECRET"] 
    ?? throw new ArgumentNullException("Jwt:Secret or JWT_SECRET environment variable is missing");

// Configure EF Core with SQLite
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection") ?? "Data Source=./database/app.db"));

// Configure Identity services
builder.Services.AddIdentity<IdentityUser, IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

// Configure Authentication with Cookies and JWT Bearer.
builder.Services.AddAuthentication(options =>
{
    // Set default schemes.
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddCookie()
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.ASCII.GetBytes(jwtSecret)),
        ValidateIssuer = false,
        ValidateAudience = false
    };

    // Return 401 instead of redirecting on challenge.
    options.Events = new JwtBearerEvents
    {
        OnChallenge = context =>
        {
            context.HandleResponse();
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        }
    };
});

// Register Authorization services.
builder.Services.AddAuthorization();

// Configure CORS.
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowBlazorClient", policy =>
    {
        policy.AllowAnyOrigin() // In production, restrict to your client URL.
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

builder.Services.AddMemoryCache();
builder.Services.AddHttpClient();
builder.Services.AddSingleton<IEbayApiClient, DummyEbayApiClient>();
builder.Services.AddSingleton<IUserService, InMemoryUserService>();
builder.Services.AddSingleton<ISearchService, SearchService>();

// --- Add Rate Limiting ---
// Global policy: based on caller IP for all endpoints.
builder.Services.AddRateLimiter(options =>
{
    // Global limiter: partition by IP address, except for static files.
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
    {
         // Bypass rate limiting for requests targeting static files in the _framework folder.
         if (context.Request.Path.StartsWithSegments("/_framework"))
         {
              return RateLimitPartition.GetNoLimiter("static");
         }
         var ip = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
         return RateLimitPartition.GetFixedWindowLimiter(ip, key => new FixedWindowRateLimiterOptions
         {
              PermitLimit = 100,
              Window = TimeSpan.FromMinutes(1),
              QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
              QueueLimit = 0
         });
    });

    // Named policy for /api/search can remain the same.
    options.AddPolicy("UserPolicy", context =>
    {
         var userId = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value 
                      ?? context.Connection.RemoteIpAddress?.ToString() 
                      ?? "unknown";
         return RateLimitPartition.GetFixedWindowLimiter(userId, key => new FixedWindowRateLimiterOptions
         {
              PermitLimit = 6,
              Window = TimeSpan.FromMinutes(1),
              QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
              QueueLimit = 0
         });
    });
});


var app = builder.Build();

// IMPORTANT: Middleware order matters.
app.UseRouting();
app.UseCors("AllowBlazorClient");

// Add the Rate Limiter middleware.
app.UseRateLimiter();

app.UseAuthentication();
app.UseAuthorization();


// Registration endpoint using email/password
app.MapPost("/api/register", async (RegisterModel model, UserManager<IdentityUser> userManager) =>
{
    var user = new IdentityUser { UserName = model.Email, Email = model.Email };
    var result = await userManager.CreateAsync(user, model.Password);
    return result.Succeeded ? Results.Ok("User registered successfully.")
                            : Results.BadRequest(result.Errors);
});

// Login endpoint for email/password sign in
app.MapPost("/api/login", async (LoginModel model, UserManager<IdentityUser> userManager, SignInManager<IdentityUser> signInManager, IConfiguration config) =>
{
    var user = await userManager.FindByEmailAsync(model.Email);
    if (user == null)
    {
        return Results.BadRequest("Invalid login attempt.");
    }
    
    var result = await signInManager.CheckPasswordSignInAsync(user, model.Password, false);
    if (!result.Succeeded)
    {
        return Results.BadRequest("Invalid login attempt.");
    }

    // Generate JWT token.
    var tokenHandler = new JwtSecurityTokenHandler();
    var key = Encoding.ASCII.GetBytes(jwtSecret);
    var tokenDescriptor = new SecurityTokenDescriptor
    {
        Subject = new ClaimsIdentity(new Claim[]
        {
            new Claim(ClaimTypes.Name, user.Email),
            new Claim(ClaimTypes.NameIdentifier, user.Id)
        }),
        Expires = DateTime.UtcNow.AddHours(1),
        SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature)
    };
    var token = tokenHandler.CreateToken(tokenDescriptor);
    var tokenString = tokenHandler.WriteToken(token);

    return Results.Ok(tokenString);
});

// --- Search Endpoint ---
// This endpoint requires authorization and applies the "UserPolicy" rate limiter (based on user ID).
app.MapGet("/api/search", async (
    HttpContext context, 
    string query, 
    string? category, 
    decimal? minPrice, 
    decimal? maxPrice, 
    string? listingType, 
    string? sortOrder, 
    string? marketplace, 
    ISearchService searchService) =>
{
    // Extract token from the Authorization header.
    var authHeader = context.Request.Headers["Authorization"].ToString();
    if (string.IsNullOrEmpty(authHeader) || !authHeader.StartsWith("Bearer "))
    {
        return Results.Unauthorized();
    }
    var token = authHeader.Substring("Bearer ".Length).Trim();
    var results = await searchService.SearchAsync(token, query, category, minPrice, maxPrice, listingType, sortOrder, marketplace);
    return Results.Ok(results);
})
.RequireAuthorization()
.RequireRateLimiting("UserPolicy");

// Public endpoints will use the global IP-based limiter.
// /api/categories endpoint.
app.MapGet("/api/categories", async (IHttpClientFactory httpClientFactory, ISearchService searchService) =>
{
    // Get the valid eBay OAuth access token.
    string accessToken = await searchService.GetAccessTokenAsync();
    var client = httpClientFactory.CreateClient();
    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

    // The category_tree_id is marketplace-specific; "0" is commonly used for eBay US.
    string categoryTreeId = "0";
    var endpoint = $"https://api.ebay.com/commerce/taxonomy/v1/category_tree/{categoryTreeId}";

    var response = await client.GetAsync(endpoint);
    if (!response.IsSuccessStatusCode)
    {
        return Results.StatusCode((int)response.StatusCode);
    }

    var json = await response.Content.ReadAsStringAsync();
    var taxonomyResponse = JsonSerializer.Deserialize<TaxonomyResponse>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
    if (taxonomyResponse?.RootCategoryNode == null)
    {
        return Results.StatusCode(500);
    }

    // Return the entire category tree.
    return Results.Ok(taxonomyResponse.RootCategoryNode);
});

// Serve Blazor app.
app.UseBlazorFrameworkFiles();
app.UseStaticFiles();
app.MapFallbackToFile("index.html");

app.Run();

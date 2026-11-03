/*
 * E-Commerce Store Application
 * 
 * Author: MD NAVEDUL ISLAM
 * Copyright © 2025 MD NAVEDUL ISLAM. All Rights Reserved.
 * 
 * This software is protected by copyright laws and international copyright treaties.
 * Unauthorized reproduction or distribution of this software, or any portion of it,
 * may result in severe civil and criminal penalties.
 * 
 * For licensing and usage inquiries, please contact the author.
 */

using finalproject.Services;
using Google.Apis.Auth.OAuth2;
using Google.Cloud.Firestore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);
var firebaseSettings = builder.Configuration.GetSection("Firebase").Get<FirebaseSettings>() ?? new FirebaseSettings();

FirestoreDb? firestore = null;
var serviceAccountPath = firebaseSettings.ServiceAccountPath;
if (!string.IsNullOrWhiteSpace(serviceAccountPath))
{
    var resolvedPath = Path.IsPathRooted(serviceAccountPath)
        ? serviceAccountPath
        : Path.Combine(builder.Environment.ContentRootPath, serviceAccountPath);
    if (File.Exists(resolvedPath) && !string.IsNullOrWhiteSpace(firebaseSettings.ProjectId))
    {
        firestore = new FirestoreDbBuilder
        {
            ProjectId = firebaseSettings.ProjectId,
            Credential = GoogleCredential.FromFile(resolvedPath)
        }.Build();
    }
}

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddSingleton(firebaseSettings);
builder.Services.AddSingleton(firestore!);
builder.Services.AddHttpClient<IFirebaseAuthenticationService, FirebaseAuthenticationService>();
builder.Services.AddHttpClient<RecaptchaService>();
builder.Services.AddSingleton<AuthAbuseProtection>();
builder.Services.AddDbContext<ApplicationDBContext>(options =>
{
    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
    options.UseSqlServer(connectionString);
});

// Add session support
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// Add email service
builder.Services.AddScoped<IEmailService, EmailService>();

// Needed for cookie consent partial injection
builder.Services.AddHttpContextAccessor();

// Cookie policy (GDPR) - ask for consent for non-essential cookies
builder.Services.Configure<CookiePolicyOptions>(options =>
{
    options.CheckConsentNeeded = context => true; // require consent
    options.MinimumSameSitePolicy = SameSiteMode.Lax;
    options.ConsentCookie = new CookieBuilder
    {
        Name = ".finalproject.CookieConsent",
        IsEssential = true,
        HttpOnly = true,
        SameSite = SameSiteMode.Lax,
        SecurePolicy = CookieSecurePolicy.SameAsRequest
    };
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

app.UseCookiePolicy();
app.UseSession();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();

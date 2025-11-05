using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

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

app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

async Task ConfigureAzuriteCors(WebApplication app)
{
    // A short delay to ensure Azurite is fully ready before we configure it.
    await Task.Delay(2000); 

    try
    {
        var configuration = app.Services.GetRequiredService<IConfiguration>();
        var connectionString = configuration.GetValue<string>("StorageConnectionString");

        // Get the Blob Service Client
        var blobServiceClient = new BlobServiceClient(connectionString);

        // Get the current CORS rules
        var serviceProperties = await blobServiceClient.GetPropertiesAsync();
        
        // Get the actual URL from the app's configuration for accuracy.
        var appUrl = "https://localhost:44393";

        Console.WriteLine($"Configuring Azurite CORS for origin: {appUrl}");

        // Clear existing rules and add our new rule
        serviceProperties.Value.Cors.Clear();
        serviceProperties.Value.Cors.Add(new BlobCorsRule
        {
            // The domain of our web application is the allowed origin
            AllowedOrigins = appUrl.TrimEnd('/'), 
            // We need to allow PUT for the upload and OPTIONS for the preflight
            AllowedMethods = "PUT,OPTIONS",
            // The browser will send these headers, so we need to allow them
            AllowedHeaders = "x-ms-blob-type,x-ms-version,content-type",
            // This header is required for the browser to read the response
            ExposedHeaders = "x-ms-version", 
            MaxAgeInSeconds = 3600 // Cache the preflight response for 1 hour
        });

        // Set the new properties
        await blobServiceClient.SetPropertiesAsync(serviceProperties.Value);
        Console.WriteLine("Successfully configured Azurite CORS.");
    }
    catch (Exception ex)
    {
        Console.WriteLine("Warning: Failed to configure Azurite CORS. Ensure Azurite is running before starting the application.", ex);
    }
}

await ConfigureAzuriteCors(app);

app.Run();
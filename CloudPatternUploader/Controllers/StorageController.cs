using Azure.Storage.Blobs;
using Azure.Storage.Sas;
using Microsoft.AspNetCore.Mvc;

namespace CloudPatternUploader.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class StorageController : ControllerBase
    {
        private readonly IConfiguration _configuration;
        private const string ContainerName = "uploads";

        public StorageController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        [HttpGet("GetUploadSasToken")]
        public async Task<IActionResult> GetUploadSasToken(string fileName)
        {
            if (string.IsNullOrEmpty(fileName))
            {
                return BadRequest("A file name must be provided.");
            }

            try
            {
                // Get the connection string from appsettings.json
                var connectionString = _configuration.GetValue<string>("StorageConnectionString");
                
                // Create a BlobServiceClient
                var blobServiceClient = new BlobServiceClient(connectionString);

                // Get a reference to the container and create it if it doesn't exist
                var containerClient = blobServiceClient.GetBlobContainerClient(ContainerName);
                await containerClient.CreateIfNotExistsAsync();

                // Get a reference to the blob to be uploaded
                var blobClient = containerClient.GetBlobClient(fileName);

                // Generate the Valet Key (SAS Token)
                var sasBuilder = new BlobSasBuilder
                {
                    BlobContainerName = ContainerName,
                    BlobName = fileName,
                    Resource = "b", // "b" for blob
                    ExpiresOn = DateTimeOffset.UtcNow.AddMinutes(5), // Token is valid for 5 minutes
                };
                
                // Specify the permissions for the key
                sasBuilder.SetPermissions(BlobSasPermissions.Write); // Only allows writing/uploading

                // Generate the full SAS URI for the blob
                Uri sasUri = blobClient.GenerateSasUri(sasBuilder);

                // Return the URI to the client
                return Ok(new { SasUri = sasUri.ToString() });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"An error occurred: {ex.Message}");
            }
        }
    }
}
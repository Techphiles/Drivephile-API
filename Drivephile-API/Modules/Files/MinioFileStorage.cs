using Amazon.S3;
using Microsoft.Extensions.Options;

namespace Drivephile_API.Modules.Files
{

    public class MinioOptions
    {
        public const string SectionName = "Minio";
        public string Endpoint { get; set; } = string.Empty;
        public string AccessKey { get; set; } = string.Empty;
        public string SecretKey { get; set; } = string.Empty;
        public string BucketName { get; set; } = string.Empty;
        public int PresignedUrlExpiryMinutes { get; set; } = 15;
    }

    public class MinioFileStorage : IFileStorageService
    {
        private readonly IAmazonS3 amazonS3;
        private readonly MinioOptions minioOptions;

        public MinioFileStorage(IAmazonS3 amazonS3, IOptions<MinioOptions> options)
        {
            this.amazonS3 = amazonS3;
            this.minioOptions = options.Value;
        }

        public async Task<string> GetPresignedUploadUrlAsync(string objectKey, TimeSpan expiration)
        {
            var request = new Amazon.S3.Model.GetPreSignedUrlRequest
            {
                BucketName = minioOptions.BucketName,
                Key = objectKey,
                Verb = Amazon.S3.HttpVerb.PUT,
                Expires = DateTime.UtcNow.Add(expiration)
            };
            return await Task.FromResult(amazonS3.GetPreSignedURL(request));
        }

        public async Task<string> GetPresignedDownloadUrlAsync(string objectKey, TimeSpan expiration)
        {
            var request = new Amazon.S3.Model.GetPreSignedUrlRequest
            {
                BucketName = minioOptions.BucketName,
                Key = objectKey,
                Verb = Amazon.S3.HttpVerb.GET,
                Expires = DateTime.UtcNow.Add(expiration)
            };
            return await Task.FromResult(amazonS3.GetPreSignedURL(request));
        }

        public async Task DeleteObjectAsync(string objectKey)
        {
            var request = new Amazon.S3.Model.DeleteObjectRequest
            {
                BucketName = minioOptions.BucketName,
                Key = objectKey
            };
            await amazonS3.DeleteObjectAsync(request);
        }
    }
}

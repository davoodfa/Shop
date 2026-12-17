using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using Shop.Api.Common;
using Shop.Api.Controllers.Admin;
using Shop.Application.Common;
using Shop.Application.Modules.Identity;
using Xunit;

namespace Shop.IntegrationTests.Controllers;

public class MediaIntegrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public MediaIntegrationTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    private async Task<string> GetAdminTokenAsync()
    {
        var loginResponse = await _client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequestDto("admin@shop.local", "Admin@123456"));
        var loginResult = await loginResponse.Content.ReadFromJsonAsync<ApiResponse<AuthResponseDto>>();
        return loginResult!.Data!.AccessToken;
    }

    [Fact]
    public async Task AdminMedia_GetMedia_ShouldReturnSeededMedia()
    {
        var token = await GetAdminTokenAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await _client.GetAsync("/api/v1/admin/media?pageSize=10");
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.Content.ReadFromJsonAsync<ApiResponse<PagedList<AdminMediaDto>>>();
        result.Should().NotBeNull();
        result!.IsSuccess.Should().BeTrue();
        result.Data!.Items.Should().NotBeEmpty();
    }

    [Fact]
    public async Task AdminMedia_UploadValidPng_ShouldCreateMediaAsset()
    {
        var token = await GetAdminTokenAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Minimal valid 1x1 PNG bytes
        byte[] pngBytes = new byte[] {
            0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, // signature
            0x00, 0x00, 0x00, 0x0D, 0x49, 0x48, 0x44, 0x52, // IHDR
            0x00, 0x00, 0x00, 0x01, 0x00, 0x00, 0x00, 0x01,
            0x08, 0x06, 0x00, 0x00, 0x00, 0x1F, 0x15, 0xC4, 0x89,
            0x00, 0x00, 0x00, 0x0A, 0x49, 0x44, 0x41, 0x54, // IDAT
            0x78, 0x9C, 0x63, 0x00, 0x01, 0x00, 0x00, 0x05, 0x00, 0x01, 0x0D, 0x0A, 0x2D, 0xB4,
            0x00, 0x00, 0x00, 0x00, 0x49, 0x45, 0x4E, 0x44, 0xAE, 0x42, 0x60, 0x82 // IEND
        };

        using var content = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent(pngBytes);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        content.Add(fileContent, "file", "test-image.png");
        content.Add(new StringContent("banners"), "folder");
        content.Add(new StringContent("بنر آزمایشی"), "title");
        content.Add(new StringContent("توضیح تصویر آزمایشی"), "altText");

        var response = await _client.PostAsync("/api/v1/admin/media/upload", content);
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var result = await response.Content.ReadFromJsonAsync<ApiResponse<AdminMediaDto>>();
        result.Should().NotBeNull();
        result!.IsSuccess.Should().BeTrue();
        result.Data!.FileName.Should().Be("test-image.png");
        result.Data.Folder.Should().Be("banners");
        result.Data.Title.Should().Be("بنر آزمایشی");
        result.Data.AltText.Should().Be("توضیح تصویر آزمایشی");

        var mediaId = result.Data.Id;

        // Update metadata
        var updateResponse = await _client.PutAsJsonAsync($"/api/v1/admin/media/{mediaId}", new UpdateMediaMetadataRequestDto("عنوان جدید", "متن جایگزین جدید"));
        updateResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var updateResult = await updateResponse.Content.ReadFromJsonAsync<ApiResponse<AdminMediaDto>>();
        updateResult!.Data!.Title.Should().Be("عنوان جدید");

        // Delete since it's unused
        var deleteResponse = await _client.DeleteAsync($"/api/v1/admin/media/{mediaId}");
        deleteResponse.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task AdminMedia_UploadValidJpg74KB_ShouldSucceed()
    {
        var token = await GetAdminTokenAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Construct a valid JPEG structure of 76,698 bytes (~74.9 KB)
        int targetSize = 76698;
        byte[] jpgBytes = new byte[targetSize];
        // Standard JPEG SOI + APP0 (JFIF) marker
        byte[] header = new byte[] {
            0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46, 0x49, 0x46, 0x00, 0x01, 0x01, 0x01, 0x00, 0x48, 0x00, 0x48, 0x00, 0x00
        };
        Array.Copy(header, jpgBytes, header.Length);
        // Fill body
        for (int i = header.Length; i < targetSize - 2; i++)
        {
            jpgBytes[i] = 0xAA;
        }
        // EOI marker
        jpgBytes[targetSize - 2] = 0xFF;
        jpgBytes[targetSize - 1] = 0xD9;

        using var content = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent(jpgBytes);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");
        // Test case-insensitive extension .JPG
        content.Add(fileContent, "file", "fresh-product-banner.JPG");
        content.Add(new StringContent("articles"), "folder");
        content.Add(new StringContent("تصویر شاخص مقاله ۷۴ کیلوبایتی"), "title");
        content.Add(new StringContent("توضیحات عکس بنر تازه‌چین"), "altText");

        var response = await _client.PostAsync("/api/v1/admin/media/upload", content);
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var result = await response.Content.ReadFromJsonAsync<ApiResponse<AdminMediaDto>>();
        result.Should().NotBeNull();
        result!.IsSuccess.Should().BeTrue();
        result.Data!.FileName.Should().Be("fresh-product-banner.JPG");
        result.Data.FileSize.Should().Be(targetSize);
        result.Data.Folder.Should().Be("articles");

        // Clean up
        await _client.DeleteAsync($"/api/v1/admin/media/{result.Data.Id}");
    }

    [Fact]
    public async Task AdminMedia_UploadNonImageWithJpgExtension_ShouldFailWithSignatureError()
    {
        var token = await GetAdminTokenAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var content = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent(System.Text.Encoding.UTF8.GetBytes("Not a real jpeg file content"));
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");
        content.Add(fileContent, "file", "corrupt.jpg");

        var response = await _client.PostAsync("/api/v1/admin/media/upload", content);
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var problem = await response.Content.ReadFromJsonAsync<Microsoft.AspNetCore.Mvc.ProblemDetails>();
        problem.Should().NotBeNull();
        problem!.Detail.Should().Be("محتوای فایل با نوع اعلام‌شده سازگار نیست.");
    }

    [Fact]
    public async Task AdminMedia_UploadMimeTypeMismatch_ShouldFailWithValidationError()
    {
        var token = await GetAdminTokenAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        byte[] fakeJpgBytes = new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46 };
        using var content = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent(fakeJpgBytes);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("application/x-msdownload");
        content.Add(fileContent, "file", "mismatch.jpg");

        var response = await _client.PostAsync("/api/v1/admin/media/upload", content);
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var problem = await response.Content.ReadFromJsonAsync<Microsoft.AspNetCore.Mvc.ProblemDetails>();
        problem.Should().NotBeNull();
        problem!.Detail.Should().Be("محتوای فایل با نوع اعلام‌شده سازگار نیست.");
    }

    [Fact]
    public async Task AdminMedia_UploadOversizedFile_ShouldFailWithFileSizeLimit()
    {
        var token = await GetAdminTokenAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // 16 MB dummy content
        byte[] oversizedBytes = new byte[16 * 1024 * 1024];
        oversizedBytes[0] = 0xFF;
        oversizedBytes[1] = 0xD8;
        oversizedBytes[2] = 0xFF;

        using var content = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent(oversizedBytes);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");
        content.Add(fileContent, "file", "too-large.jpg");

        var response = await _client.PostAsync("/api/v1/admin/media/upload", content);
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var problem = await response.Content.ReadFromJsonAsync<Microsoft.AspNetCore.Mvc.ProblemDetails>();
        problem.Should().NotBeNull();
        problem!.Detail.Should().Contain("حجم فایل بیش از حد مجاز است");
    }

    [Fact]
    public async Task AdminMedia_UploadInvalidExtension_ShouldReturnValidationError()
    {
        var token = await GetAdminTokenAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var content = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent(System.Text.Encoding.UTF8.GetBytes("malicious script"));
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("application/x-msdownload");
        content.Add(fileContent, "file", "exploit.exe");

        var response = await _client.PostAsync("/api/v1/admin/media/upload", content);
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task AdminMedia_DeleteReferencedMedia_ShouldBePrevented()
    {
        var token = await GetAdminTokenAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Find a seeded media that is referenced by a banner (e.g. /uploads/banners/banner-hero-fresh.webp)
        var listResponse = await _client.GetAsync("/api/v1/admin/media?search=banner-hero-fresh");
        listResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var listResult = await listResponse.Content.ReadFromJsonAsync<ApiResponse<PagedList<AdminMediaDto>>>();

        if (listResult?.Data?.Items?.Any() == true)
        {
            var mediaId = listResult.Data.Items.First().Id;

            // Check usage
            var usageResponse = await _client.GetAsync($"/api/v1/admin/media/{mediaId}/usage");
            usageResponse.StatusCode.Should().Be(HttpStatusCode.OK);
            var usageResult = await usageResponse.Content.ReadFromJsonAsync<ApiResponse<MediaUsageReportDto>>();
            usageResult!.Data!.TotalUsages.Should().BeGreaterThan(0);

            // Attempt deletion should fail with 409 Conflict
            var deleteResponse = await _client.DeleteAsync($"/api/v1/admin/media/{mediaId}");
            deleteResponse.StatusCode.Should().Be(HttpStatusCode.Conflict);
        }
    }
}

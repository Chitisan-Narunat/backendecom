using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using DontKnowProjectAPI.Data;
using DontKnowProjectAPI.Models;

namespace DontKnowProjectAPI.Controller
{
    [ApiController]
    [Route("api/products/{productId:int}/images-blob")]
    public class ProductImagesBlobController : ControllerBase
    {
        private readonly AppDBContext _db;
        private const long MaxSize = 10 * 1024 * 1024;
        private static readonly string[] AllowedContentTypes =
            { "image/jpeg", "image/png", "image/webp", "image/gif" };

        public ProductImagesBlobController(AppDBContext db) => _db = db;

        public record ImageMetaDto(
            int Id, string FileName, string ContentType, bool IsPrimary, int SortOrder, DateTime CreatedAt);

        public class UploadRequest
        {
            [Required] public IFormFile File { get; set; } = default!;
            public bool IsPrimary { get; set; } = false;
        }

        public class UploadManyRequest
        {
            [Required] public List<IFormFile> Files { get; set; } = new();
            public int? PrimaryIndex { get; set; }
        }

        // ============== Upload 1 ไฟล์ ==============
        [HttpPost]
        [Consumes("multipart/form-data")]
        [ProducesResponseType(typeof(ImageMetaDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> Upload(int productId, [FromForm] UploadRequest req, CancellationToken ct)
        {
            var file = req.File;
            var err = ValidateFile(file);
            if (err is not null) return BadRequest(err);

            var product = await _db.Products.FirstOrDefaultAsync(p => p.ProductId == productId, ct);
            if (product is null) return NotFound("Product not found.");

            var maxSort = await _db.ProductImageBlobs
                .Where(i => i.ProductId == productId)
                .MaxAsync(i => (int?)i.SortOrder, ct) ?? -1;

            if (req.IsPrimary)
            {
                var primaries = await _db.ProductImageBlobs
                    .Where(i => i.ProductId == productId && i.IsPrimary)
                    .ToListAsync(ct);
                primaries.ForEach(p => p.IsPrimary = false);
            }

            await using var ms = new MemoryStream();
            await file.CopyToAsync(ms, ct);

            var entity = new ProductImageBlob
            {
                ProductId = productId,
                FileName = file.FileName,
                ContentType = file.ContentType,
                Data = ms.ToArray(),
                IsPrimary = req.IsPrimary,
                SortOrder = maxSort + 1,
                CreatedAt = DateTime.UtcNow
            };

            _db.ProductImageBlobs.Add(entity);
            await _db.SaveChangesAsync(ct);

            return Ok(ToMeta(entity));
        }

        // ============== Upload หลายไฟล์ ==============
        [HttpPost("many")]
        [Consumes("multipart/form-data")]
        [ProducesResponseType(typeof(List<ImageMetaDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> UploadMany(int productId, [FromForm] UploadManyRequest req, CancellationToken ct)
        {
            if (req.Files is null || req.Files.Count == 0) return BadRequest("No files.");

            var product = await _db.Products.FirstOrDefaultAsync(p => p.ProductId == productId, ct);
            if (product is null) return NotFound("Product not found.");

            var images = new List<ProductImageBlob>();

            var maxSort = await _db.ProductImageBlobs
                .Where(i => i.ProductId == productId)
                .MaxAsync(i => (int?)i.SortOrder, ct) ?? -1;

            // หากกำหนด PrimaryIndex → clear ตัวเดิมก่อน
            if (req.PrimaryIndex.HasValue)
            {
                var primaries = await _db.ProductImageBlobs
                    .Where(i => i.ProductId == productId && i.IsPrimary)
                    .ToListAsync(ct);
                primaries.ForEach(p => p.IsPrimary = false);
            }

            for (int i = 0; i < req.Files.Count; i++)
            {
                var file = req.Files[i];
                var err = ValidateFile(file);
                if (err is not null) return BadRequest($"File {i}: {err}");

                await using var ms = new MemoryStream();
                await file.CopyToAsync(ms, ct);

                var e = new ProductImageBlob
                {
                    ProductId = productId,
                    FileName = file.FileName,
                    ContentType = file.ContentType,
                    Data = ms.ToArray(),
                    IsPrimary = req.PrimaryIndex.HasValue && req.PrimaryIndex.Value == i,
                    SortOrder = ++maxSort,
                    CreatedAt = DateTime.UtcNow
                };
                images.Add(e);
            }

            _db.ProductImageBlobs.AddRange(images);
            await _db.SaveChangesAsync(ct);

            return Ok(images.Select(ToMeta).ToList());
        }

        // ============== List meta (ไม่ส่งไฟล์) ==============
        [HttpGet]
        [ProducesResponseType(typeof(List<ImageMetaDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> List(int productId, CancellationToken ct)
        {
            var list = await _db.ProductImageBlobs
                .Where(i => i.ProductId == productId)
                .OrderBy(i => i.SortOrder)
                .Select(i => new ImageMetaDto(i.Id, i.FileName, i.ContentType, i.IsPrimary, i.SortOrder, i.CreatedAt))
                .ToListAsync(ct);

            return Ok(list);
        }

        // ============== รูปหลัก (ไม่ต้องรู้ imageId) ==============
        [HttpGet("primary")]
        [ResponseCache(Duration = 60 * 60, VaryByQueryKeys = new[] { "v" })] // cache 1 ชม.
        public async Task<IActionResult> GetPrimary(int productId, CancellationToken ct)
        {
            var img = await _db.ProductImageBlobs
                .Where(i => i.ProductId == productId)
                .OrderByDescending(i => i.IsPrimary)  // ถ้ามี IsPrimary=true จะได้ก่อน
                .ThenBy(i => i.SortOrder)             // ถ้าไม่มีหลักเลย เอาตัวแรกตามลำดับ
                .FirstOrDefaultAsync(ct);

            if (img is null) return NotFound();
            return File(img.Data, img.ContentType);
        }

        // ============== ขอเฉพาะ imageId ของรูปหลัก ==============
        [HttpGet("primary/id")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetPrimaryId(int productId, CancellationToken ct)
        {
            var id = await _db.ProductImageBlobs
                .Where(i => i.ProductId == productId)
                .OrderByDescending(i => i.IsPrimary)
                .ThenBy(i => i.SortOrder)
                .Select(i => (int?)i.Id)
                .FirstOrDefaultAsync(ct);

            if (!id.HasValue) return NotFound();
            return Ok(new { imageId = id.Value });
        }

        // ============== Get binary (โหลดรูปจริง) ==============
        [HttpGet("{imageId:int}")]
        [ResponseCache(Duration = 60 * 60, VaryByQueryKeys = new[] { "v" })] // cache 1 ชม.
        public async Task<IActionResult> GetImage(int productId, int imageId, CancellationToken ct)
        {
            var img = await _db.ProductImageBlobs
                .FirstOrDefaultAsync(i => i.Id == imageId && i.ProductId == productId, ct);

            if (img is null) return NotFound();
            return File(img.Data, img.ContentType);
        }

        // ============== ตั้งรูปหลัก ==============
        [HttpPatch("{imageId:int}/primary")]
        public async Task<IActionResult> SetPrimary(int productId, int imageId, CancellationToken ct)
        {
            var img = await _db.ProductImageBlobs
                .FirstOrDefaultAsync(i => i.Id == imageId && i.ProductId == productId, ct);
            if (img is null) return NotFound();

            var current = await _db.ProductImageBlobs
                .Where(i => i.ProductId == productId && i.IsPrimary)
                .ToListAsync(ct);
            current.ForEach(i => i.IsPrimary = false);

            img.IsPrimary = true;
            await _db.SaveChangesAsync(ct);
            return NoContent();
        }

        // ============== ลบรูป ==============
        [HttpDelete("{imageId:int}")]
        public async Task<IActionResult> Delete(int productId, int imageId, CancellationToken ct)
        {
            var img = await _db.ProductImageBlobs
                .FirstOrDefaultAsync(i => i.Id == imageId && i.ProductId == productId, ct);
            if (img is null) return NotFound();

            _db.ProductImageBlobs.Remove(img);
            await _db.SaveChangesAsync(ct);
            return NoContent();
        }

        // ===== Helpers =====
        private static string? ValidateFile(IFormFile? file)
        {
            if (file is null || file.Length == 0) return "No file.";
            if (file.Length > MaxSize) return $"File too large (> {MaxSize / (1024 * 1024)}MB).";
            if (!AllowedContentTypes.Contains(file.ContentType)) return "Unsupported file type.";
            return null;
        }

        private static ImageMetaDto ToMeta(ProductImageBlob e) =>
            new(e.Id, e.FileName, e.ContentType, e.IsPrimary, e.SortOrder, e.CreatedAt);
    }
}

using Microsoft.AspNetCore.Mvc;
using System.IO.Compression;
using System.Text.Json;

namespace TestProject.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class FileController : ControllerBase
    {
        private readonly ILogger<FileController> _logger;
        private readonly IConfiguration _configuration;
        private readonly string _homeDirectory;

        public FileController(ILogger<FileController> logger, IConfiguration configuration)
        {
            _logger = logger;
            _configuration = configuration;

            // Get home directory from configuration or use default
            _homeDirectory = _configuration["FileSystem:HomeDirectory"] ??
                           Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "FileBrowser");

            // Ensure home directory exists
            if (!Directory.Exists(_homeDirectory))
            {
                Directory.CreateDirectory(_homeDirectory);
                CreateSampleFiles();
            }
        }

        [HttpGet("browse")]
        public async Task<IActionResult> Browse([FromQuery] string path = "")
        {
            try
            {
                var safePath = GetSafePath(path);
                var fullPath = Path.Combine(_homeDirectory, safePath);

                if (!Directory.Exists(fullPath))
                {
                    return NotFound(new { message = "Directory not found" });
                }

                var directoryInfo = new DirectoryInfo(fullPath);
                var items = new List<FileSystemItem>();

                // Add parent directory link (unless at root)
                if (!string.IsNullOrEmpty(safePath))
                {
                    var parentPath = Path.GetDirectoryName(safePath)?.Replace('\\', '/') ?? "";
                    items.Add(new FileSystemItem
                    {
                        Name = "..",
                        Type = "directory",
                        Path = parentPath,
                        Size = 0,
                        IsParent = true,
                        LastModified = DateTime.MinValue
                    });
                }

                // Get directories
                foreach (var dir in directoryInfo.GetDirectories().OrderBy(d => d.Name))
                {
                    try
                    {
                        var dirPath = Path.Combine(safePath, dir.Name).Replace('\\', '/');
                        var subItems = await GetDirectoryStats(dir.FullName);

                        items.Add(new FileSystemItem
                        {
                            Name = dir.Name,
                            Type = "directory",
                            Path = dirPath,
                            Size = subItems.TotalSize,
                            FileCount = subItems.FileCount,
                            FolderCount = subItems.FolderCount,
                            LastModified = dir.LastWriteTime,
                            IsParent = false
                        });
                    }
                    catch (UnauthorizedAccessException)
                    {
                        // Skip directories we can't access
                        continue;
                    }
                }

                // Get files
                foreach (var file in directoryInfo.GetFiles().OrderBy(f => f.Name))
                {
                    var filePath = Path.Combine(safePath, file.Name).Replace('\\', '/');
                    items.Add(new FileSystemItem
                    {
                        Name = file.Name,
                        Type = "file",
                        Path = filePath,
                        Size = file.Length,
                        LastModified = file.LastWriteTime,
                        Extension = file.Extension.ToLowerInvariant(),
                        IsParent = false
                    });
                }

                var result = new DirectoryContents
                {
                    CurrentPath = safePath,
                    Items = items,
                    TotalFiles = items.Count(i => i.Type == "file"),
                    TotalFolders = items.Count(i => i.Type == "directory" && !i.IsParent),
                    TotalSize = items.Where(i => i.Type == "file").Sum(i => i.Size)
                };

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error browsing directory: {Path}", path);
                return StatusCode(500, new { message = "Error accessing directory" });
            }
        }

        [HttpGet("search")]
        public async Task<IActionResult> Search([FromQuery] string query, [FromQuery] string path = "")
        {
            if (string.IsNullOrWhiteSpace(query))
            {
                return BadRequest(new { message = "Search query is required" });
            }

            try
            {
                var safePath = GetSafePath(path);
                var searchPath = Path.Combine(_homeDirectory, safePath);

                if (!Directory.Exists(searchPath))
                {
                    return NotFound(new { message = "Search directory not found" });
                }

                var results = await SearchFiles(searchPath, query, safePath);

                return Ok(new SearchResults
                {
                    Query = query,
                    SearchPath = safePath,
                    Results = results,
                    Count = results.Count
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error searching: {Query} in {Path}", query, path);
                return StatusCode(500, new { message = "Error performing search" });
            }
        }

        [HttpPost("upload")]
        public async Task<IActionResult> Upload([FromForm] IFormFile file, [FromQuery] string path = "")
        {
            if (file == null || file.Length == 0)
            {
                return BadRequest(new { message = "No file provided" });
            }

            try
            {
                var safePath = GetSafePath(path);
                var uploadPath = Path.Combine(_homeDirectory, safePath);

                if (!Directory.Exists(uploadPath))
                {
                    return NotFound(new { message = "Upload directory not found" });
                }

                var filePath = Path.Combine(uploadPath, file.FileName);

                // Handle duplicate files
                if (System.IO.File.Exists(filePath))
                {
                    var nameWithoutExt = Path.GetFileNameWithoutExtension(file.FileName);
                    var extension = Path.GetExtension(file.FileName);
                    var counter = 1;

                    do
                    {
                        var newName = $"{nameWithoutExt} ({counter}){extension}";
                        filePath = Path.Combine(uploadPath, newName);
                        counter++;
                    } while (System.IO.File.Exists(filePath));
                }

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await file.CopyToAsync(stream);
                }

                _logger.LogInformation("File uploaded: {FileName} to {Path}", file.FileName, safePath);

                return Ok(new
                {
                    message = "File uploaded successfully",
                    fileName = Path.GetFileName(filePath),
                    size = file.Length
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error uploading file: {FileName}", file.FileName);
                return StatusCode(500, new { message = "Error uploading file" });
            }
        }

        [HttpGet("download")]
        public IActionResult Download([FromQuery] string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                return BadRequest(new { message = "File path is required" });
            }

            try
            {
                var safePath = GetSafePath(path);
                var filePath = Path.Combine(_homeDirectory, safePath);

                if (!System.IO.File.Exists(filePath))
                {
                    return NotFound(new { message = "File not found" });
                }

                var fileInfo = new FileInfo(filePath);
                var contentType = GetContentType(fileInfo.Extension);

                return PhysicalFile(filePath, contentType, fileInfo.Name);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error downloading file: {Path}", path);
                return StatusCode(500, new { message = "Error downloading file" });
            }
        }

        [HttpDelete("delete")]
        public IActionResult Delete([FromQuery] string path, [FromQuery] string type)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                return BadRequest(new { message = "Path is required" });
            }

            try
            {
                var safePath = GetSafePath(path);
                var fullPath = Path.Combine(_homeDirectory, safePath);

                if (type == "directory")
                {
                    if (!Directory.Exists(fullPath))
                    {
                        return NotFound(new { message = "Directory not found" });
                    }
                    Directory.Delete(fullPath, true);
                    _logger.LogInformation("Directory deleted: {Path}", safePath);
                }
                else
                {
                    if (!System.IO.File.Exists(fullPath))
                    {
                        return NotFound(new { message = "File not found" });
                    }
                    System.IO.File.Delete(fullPath);
                    _logger.LogInformation("File deleted: {Path}", safePath);
                }

                return Ok(new { message = $"{type} deleted successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting {Type}: {Path}", type, path);
                return StatusCode(500, new { message = $"Error deleting {type}" });
            }
        }

        [HttpPost("create-folder")]
        public IActionResult CreateFolder([FromBody] CreateFolderRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Name))
            {
                return BadRequest(new { message = "Folder name is required" });
            }

            try
            {
                var safePath = GetSafePath(request.Path ?? "");
                var parentPath = Path.Combine(_homeDirectory, safePath);
                var newFolderPath = Path.Combine(parentPath, request.Name);

                if (Directory.Exists(newFolderPath))
                {
                    return Conflict(new { message = "Folder already exists" });
                }

                Directory.CreateDirectory(newFolderPath);
                _logger.LogInformation("Folder created: {Name} in {Path}", request.Name, safePath);

                return Ok(new { message = "Folder created successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating folder: {Name}", request.Name);
                return StatusCode(500, new { message = "Error creating folder" });
            }
        }

        private string GetSafePath(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return "";

            // Normalize path separators and remove any dangerous patterns
            var normalizedPath = path.Replace('\\', '/').Trim('/');

            // Remove any attempts to go above the home directory
            var pathParts = normalizedPath.Split('/', StringSplitOptions.RemoveEmptyEntries);
            var safeParts = new List<string>();

            foreach (var part in pathParts)
            {
                if (part == ".." && safeParts.Count > 0)
                {
                    safeParts.RemoveAt(safeParts.Count - 1);
                }
                else if (part != ".." && part != "." && !string.IsNullOrWhiteSpace(part))
                {
                    safeParts.Add(part);
                }
            }

            return string.Join(Path.DirectorySeparatorChar, safeParts);
        }

        private async Task<DirectoryStats> GetDirectoryStats(string dirPath)
        {
            return await Task.Run(() =>
            {
                try
                {
                    var info = new DirectoryInfo(dirPath);
                    var fileCount = 0;
                    var folderCount = 0;
                    long totalSize = 0;

                    foreach (var file in info.EnumerateFiles("*", SearchOption.AllDirectories))
                    {
                        fileCount++;
                        totalSize += file.Length;
                    }

                    foreach (var _ in info.EnumerateDirectories("*", SearchOption.AllDirectories))
                    {
                        folderCount++;
                    }

                    return new DirectoryStats
                    {
                        FileCount = fileCount,
                        FolderCount = folderCount,
                        TotalSize = totalSize
                    };
                }
                catch (UnauthorizedAccessException)
                {
                    return new DirectoryStats { FileCount = 0, FolderCount = 0, TotalSize = 0 };
                }
            });
        }

        private async Task<List<FileSystemItem>> SearchFiles(string searchPath, string query, string relativePath)
        {
            return await Task.Run(() =>
            {
                var results = new List<FileSystemItem>();
                var searchOptions = new EnumerationOptions
                {
                    RecurseSubdirectories = true,
                    IgnoreInaccessible = true,
                    MatchCasing = MatchCasing.CaseInsensitive
                };

                try
                {
                    // Search files
                    var files = Directory.EnumerateFiles(searchPath, "*", searchOptions)
                        .Where(f => Path.GetFileName(f).Contains(query, StringComparison.OrdinalIgnoreCase))
                        .Take(100); // Limit results

                    foreach (var file in files)
                    {
                        var fileInfo = new FileInfo(file);
                        var relativeFilePath = Path.GetRelativePath(_homeDirectory, file).Replace('\\', '/');

                        results.Add(new FileSystemItem
                        {
                            Name = fileInfo.Name,
                            Type = "file",
                            Path = relativeFilePath,
                            Size = fileInfo.Length,
                            LastModified = fileInfo.LastWriteTime,
                            Extension = fileInfo.Extension.ToLowerInvariant()
                        });
                    }

                    // Search directories
                    var directories = Directory.EnumerateDirectories(searchPath, "*", searchOptions)
                        .Where(d => Path.GetFileName(d).Contains(query, StringComparison.OrdinalIgnoreCase))
                        .Take(50); // Limit results

                    foreach (var dir in directories)
                    {
                        var dirInfo = new DirectoryInfo(dir);
                        var relativeDirPath = Path.GetRelativePath(_homeDirectory, dir).Replace('\\', '/');

                        results.Add(new FileSystemItem
                        {
                            Name = dirInfo.Name,
                            Type = "directory",
                            Path = relativeDirPath,
                            LastModified = dirInfo.LastWriteTime
                        });
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error during file search");
                }

                return results.OrderBy(r => r.Type).ThenBy(r => r.Name).ToList();
            });
        }

        private string GetContentType(string extension)
        {
            return extension.ToLowerInvariant() switch
            {
                ".txt" => "text/plain",
                ".pdf" => "application/pdf",
                ".doc" => "application/msword",
                ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
                ".xls" => "application/vnd.ms-excel",
                ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                ".png" => "image/png",
                ".jpg" or ".jpeg" => "image/jpeg",
                ".gif" => "image/gif",
                ".csv" => "text/csv",
                ".zip" => "application/zip",
                _ => "application/octet-stream"
            };
        }

        private void CreateSampleFiles()
        {
            try
            {
                // Create some sample directories and files for demonstration
                var sampleDir = Path.Combine(_homeDirectory, "SampleFolder");
                Directory.CreateDirectory(sampleDir);

                var textContent = "This is a sample text file for the File Browser demo.\n\nFeatures:\n- Browse directories\n- Search files\n- Upload/Download\n- File management";
                System.IO.File.WriteAllText(Path.Combine(_homeDirectory, "README.txt"), textContent);
                System.IO.File.WriteAllText(Path.Combine(sampleDir, "sample.txt"), "Sample file content");

                var docDir = Path.Combine(_homeDirectory, "Documents");
                Directory.CreateDirectory(docDir);
                System.IO.File.WriteAllText(Path.Combine(docDir, "document.txt"), "Document content");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating sample files");
            }
        }
    }

    // Data Models
    public class FileSystemItem
    {
        public string Name { get; set; } = "";
        public string Type { get; set; } = "";
        public string Path { get; set; } = "";
        public long Size { get; set; }
        public int FileCount { get; set; }
        public int FolderCount { get; set; }
        public DateTime LastModified { get; set; }
        public string Extension { get; set; } = "";
        public bool IsParent { get; set; }
    }

    public class DirectoryContents
    {
        public string CurrentPath { get; set; } = "";
        public List<FileSystemItem> Items { get; set; } = new();
        public int TotalFiles { get; set; }
        public int TotalFolders { get; set; }
        public long TotalSize { get; set; }
    }

    public class SearchResults
    {
        public string Query { get; set; } = "";
        public string SearchPath { get; set; } = "";
        public List<FileSystemItem> Results { get; set; } = new();
        public int Count { get; set; }
    }

    public class DirectoryStats
    {
        public int FileCount { get; set; }
        public int FolderCount { get; set; }
        public long TotalSize { get; set; }
    }

    public class CreateFolderRequest
    {
        public string Name { get; set; } = "";
        public string Path { get; set; } = "";
    }
}
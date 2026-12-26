using elFinder.NetCore;
using elFinder.NetCore.Drivers.FileSystem;
using Hakuda.Utilities;
using Microsoft.AspNetCore.Http.Extensions;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

namespace Hakuda.Areas.Admin.Controllers;


[Area("Admin")]
[AdminAuthorize]
[Route("/Admin/el-finder-file-system")]
public class FileSystemController : Controller
{
    IWebHostEnvironment _env;
    public FileSystemController(IWebHostEnvironment env) => _env = env;

    
    [Route("connector")]
    public async Task<IActionResult> Connector()
    {
        var connector = GetConnector();
        var result = await connector.ProcessAsync(Request);
        if (result is JsonResult json)
        {
            return Content(JsonSerializer.Serialize(json.Value), json.ContentType);
        }
        else
        {
            return result;
        }
    }

    // Url lấy thumbnail
    [Route("thumb/{hash}")]
    public async Task<IActionResult> Thumb(string hash)
    {
        var connector = GetConnector();
        return await connector.GetThumbnailAsync(HttpContext.Request, HttpContext.Response, hash);
    }

    private Connector GetConnector()
    {
        var driver = new FileSystemDriver();

        string absoluteUrl = UriHelper.BuildAbsolute(Request.Scheme, Request.Host);
        var uri = new Uri(absoluteUrl);

        string rootDirectory = Path.Combine(_env.WebRootPath, "files");
        Directory.CreateDirectory(rootDirectory);

        string url = $"{uri.Scheme}://{uri.Authority}/files/";
        string urlThumb = $"{uri.Scheme}://{uri.Authority}/Admin/el-finder-file-system/thumb/";

        var root = new RootVolume(rootDirectory, url, urlThumb)
        {
            IsReadOnly = false,
            IsLocked = false,
            Alias = "Files"
        };

        driver.AddRoot(root);

        return new Connector(driver)
        {
            MimeDetect = MimeDetectOption.Internal
        };
    }
}

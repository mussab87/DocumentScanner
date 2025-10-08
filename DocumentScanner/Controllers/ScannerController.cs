using Microsoft.AspNetCore.Mvc;
using WIA;

namespace DocumentScanner.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class ScannerController : ControllerBase
    {
        [HttpGet(Name = "scan")]
        public IActionResult GetImage()
        {
            try
            {
                DeviceManager deviceManager = new DeviceManager();

                if (deviceManager.DeviceInfos.Count == 0)
                    return BadRequest("No WIA devices found");

                DeviceInfo deviceInfo = null;

                for (int i = 1; i <= deviceManager.DeviceInfos.Count; i++)
                {
                    if (deviceManager.DeviceInfos[i].Type == WiaDeviceType.ScannerDeviceType)
                    {
                        deviceInfo = deviceManager.DeviceInfos[i];
                        break;
                    }
                }

                if (deviceInfo == null)
                    return BadRequest("No scanner device detected");

                var scanner = new Scanner(deviceInfo);
                string base64Image = scanner.Scan("PNG", 300, 2480, 3508, 1); // A4 @ 300dpi color

                return Ok(base64Image);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Scanning failed: {ex.Message}");
            }
        }

    }
}

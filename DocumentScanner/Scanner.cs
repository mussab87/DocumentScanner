using System;
using System.IO;
using System.Reflection;
using WIA;

public class Scanner
{
    private readonly DeviceInfo _deviceInfo;

    public Scanner(DeviceInfo deviceInfo)
    {
        _deviceInfo = deviceInfo ?? throw new ArgumentNullException(nameof(deviceInfo));
    }

    /// <summary>
    /// Scans an image and returns it as a Base64 string
    /// </summary>
    public string Scan(string format = "PNG", int resolution = 300,
                       int widthPixel = 2480, int heightPixel = 3508, int colorMode = 1)
    {
        if (_deviceInfo == null)
            throw new InvalidOperationException("No scanner device selected");

        // Connect to scanner
        var device = _deviceInfo.Connect();

        if (device.Items.Count == 0)
            throw new Exception("No items found in the scanner device");

        dynamic item = device.Items[1]; // WIA is 1-based

        // Adjust scanner settings safely
        AdjustScannerSettings(item, resolution, 0, 0, widthPixel, heightPixel, 0, 0, colorMode);

        // Map format string to GUID
        string formatId = format.ToUpper() switch
        {
            "PNG" => "{B96B3CAF-0728-11D3-9D7B-0000F81EF32E}",
            "JPEG" => "{B96B3CAE-0728-11D3-9D7B-0000F81EF32E}",
            "TIFF" => "{B96B3CB1-0728-11D3-9D7B-0000F81EF32E}",
            "BMP" => "{B96B3CAB-0728-11D3-9D7B-0000F81EF32E}",
            _ => "{B96B3CAF-0728-11D3-9D7B-0000F81EF32E}"
        };

        // Create CommonDialog instance
        var dialogType = Type.GetTypeFromProgID("WIA.CommonDialog");
        var dialog = Activator.CreateInstance(dialogType);

        // Transfer image
        object result = dialogType.InvokeMember(
            "ShowTransfer",
            BindingFlags.InvokeMethod,
            null,
            dialog,
            new object[] { item, formatId, false });

        if (result is ImageFile imageFile)
        {
            var fileData = imageFile.FileData;
            var vectorType = fileData.GetType();
            var binaryData = vectorType.InvokeMember(
                "BinaryData",
                BindingFlags.GetProperty,
                null,
                fileData,
                null);

            byte[] bytes = (byte[])binaryData;

            // Save to file
            string filePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "scan.png");
            File.WriteAllBytes(filePath, bytes);

            return Convert.ToBase64String(bytes);
        }

        throw new Exception("Scan failed: no image returned from scanner");
    }

    /// <summary>
    /// Safely adjusts scanner settings
    /// </summary>
    private static void AdjustScannerSettings(dynamic scannerItem,
        int dpi, int startLeft, int startTop,
        int width, int height, int brightness, int contrast, int colorMode)
    {
        SafeSetWIAProperty(scannerItem.Properties, 6147, dpi); // Horizontal DPI
        SafeSetWIAProperty(scannerItem.Properties, 6148, dpi); // Vertical DPI
        SafeSetWIAProperty(scannerItem.Properties, 6149, startLeft);
        SafeSetWIAProperty(scannerItem.Properties, 6150, startTop);
        SafeSetWIAProperty(scannerItem.Properties, 6151, width);
        SafeSetWIAProperty(scannerItem.Properties, 6152, height);
        SafeSetWIAProperty(scannerItem.Properties, 6154, brightness);
        SafeSetWIAProperty(scannerItem.Properties, 6155, contrast);
        SafeSetWIAProperty(scannerItem.Properties, 6146, colorMode); // 1=Color, 2=Grayscale, 4=BW
    }

    /// <summary>
    /// Sets a WIA property safely (ignores unsupported properties)
    /// </summary>
    private static void SafeSetWIAProperty(object properties, int propertyID, object value)
    {
        try
        {
            var propsType = properties.GetType();
            var item = propsType.InvokeMember(
                "Item",
                BindingFlags.GetProperty,
                null,
                properties,
                new object[] { propertyID });

            if (item != null)
            {
                // Some devices throw even when property exists, wrap in inner try/catch
                try
                {
                    item.GetType().InvokeMember(
                        "Value",
                        BindingFlags.SetProperty,
                        null,
                        item,
                        new object[] { value });
                }
                catch
                {
                    // ignore unsupported property
                }
            }
        }
        catch
        {
            // ignore missing property
        }
    }


    /// <summary>
    /// Shows scanner selection dialog and returns selected DeviceInfo
    /// </summary>
    public static DeviceInfo SelectScanner()
    {
        var dialog = new CommonDialog();
        try
        {
            var device = dialog.ShowSelectDevice(WiaDeviceType.ScannerDeviceType, true, false);
            if (device != null)
            {
                return GetDeviceInfoByID(device.DeviceID);
            }
        }
        catch
        {
            // User canceled or error
        }
        return null;
    }

    /// <summary>
    /// Finds DeviceInfo by DeviceID
    /// </summary>
    private static DeviceInfo GetDeviceInfoByID(string deviceID)
    {
        var deviceManager = new DeviceManager();
        foreach (DeviceInfo info in deviceManager.DeviceInfos)
        {
            if (info.DeviceID == deviceID)
                return info;
        }
        return null;
    }
}

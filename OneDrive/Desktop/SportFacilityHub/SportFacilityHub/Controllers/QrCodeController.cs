using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QRCoder;

namespace SportFacilityHub.Controllers
{
    /// <summary>
    /// Additional feature: renders a QR code encoding a user's barcode
    /// number, for quick facility check-in. This is the web equivalent of
    /// the desktop app's barcode_gen.py (which rendered a Code128 barcode
    /// image for the same field) - a QR code is used here since it can be
    /// generated with a pure-.NET library and read by any phone camera,
    /// without a webcam/zbar dependency on the server.
    /// </summary>
    [Authorize]
    public class QrCodeController : Controller
    {
        [HttpGet]
        [AllowAnonymous] // image tag <img src="..."> can't send an admin cookie cross-context; content itself is not sensitive (just the barcode number)
        public IActionResult ForBarcode(string number)
        {
            if (string.IsNullOrWhiteSpace(number) || !number.All(char.IsDigit))
                return NotFound();

            using var generator = new QRCodeGenerator();
            using var data = generator.CreateQrCode(number, QRCodeGenerator.ECCLevel.Q);
            var pngQr = new PngByteQRCode(data);
            var bytes = pngQr.GetGraphic(8);
            return File(bytes, "image/png");
        }
    }
}

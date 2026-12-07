using Cervantes.Services.Images.Models;

namespace Cervantes.Services.Images.Interfaces;

public interface IImageService
{
    /// <summary>
    /// Turns an uploaded JPEG or PNG into what gets stored: an upright JPEG no more than 1000 pixels in either
    /// dimension. Anything else is refused.
    /// </summary>
    PreparedImage PrepareForStorage(byte[] content);
}

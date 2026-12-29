namespace SnapmakerU1Monitor;

public static class CameraFrameValidator
{
    public static bool IsCompleteJpegFrame(byte[]? bytes)
    {
        return bytes is { Length: > 2048 } &&
               bytes[0] == 0xFF && bytes[1] == 0xD8 &&
               bytes[^2] == 0xFF && bytes[^1] == 0xD9;
    }
}

using SnapmakerU1Monitor;
using Xunit;

namespace SnapmakerU1Monitor.Tests;

public sealed class CameraFrameValidatorTests
{
    private static byte[] ValidFrame(int length)
    {
        var bytes = new byte[length];
        bytes[0] = 0xFF;
        bytes[1] = 0xD8;
        bytes[^2] = 0xFF;
        bytes[^1] = 0xD9;
        return bytes;
    }

    [Fact]
    public void ValidJpegLargerThan2048BytesIsAccepted()
    {
        Assert.True(CameraFrameValidator.IsCompleteJpegFrame(ValidFrame(2049)));
    }

    [Fact]
    public void JpegAt2048BytesIsRejected()
    {
        Assert.False(CameraFrameValidator.IsCompleteJpegFrame(ValidFrame(2048)));
    }

    [Fact]
    public void EmptyAndNullFramesAreRejected()
    {
        Assert.False(CameraFrameValidator.IsCompleteJpegFrame(Array.Empty<byte>()));
        Assert.False(CameraFrameValidator.IsCompleteJpegFrame(null));
    }

    [Fact]
    public void MissingJpegStartMarkerIsRejected()
    {
        var frame = ValidFrame(4096);
        frame[0] = 0x00;
        Assert.False(CameraFrameValidator.IsCompleteJpegFrame(frame));
    }

    [Fact]
    public void MissingJpegEndMarkerIsRejected()
    {
        var frame = ValidFrame(4096);
        frame[^1] = 0x00;
        Assert.False(CameraFrameValidator.IsCompleteJpegFrame(frame));
    }
}

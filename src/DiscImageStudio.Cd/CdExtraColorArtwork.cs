namespace DiscImageStudio.Cd;

/// <summary>Experimental Mode 1 artwork. Only the color labels are retained before
/// the audio session. The actual drawing interval depends on the measured start.</summary>
public sealed class CdExtraColorArtwork
{
    public const string Recipe = "extra-rgbk-blue-repeat-1";
    private readonly byte[] _labels;
    internal CdDiscParameters Disc { get; }

    public CdExtraColorArtwork(string imagePath, CdDiscParameters parameters, CancellationToken token = default)
    {
        Disc = parameters;
        _labels = CdRgbkStreamingGenerator.ExtraLabels(imagePath, parameters, token);
    }

    // Absolute LBAs, exactly as for the upstream single-track reference. Keep
    // independent encoders per producer, including after a retry or restart.
    internal void Write(Stream output, uint first, uint end, byte[] mask, CancellationToken token)
    {
        var encoder = new CdRgbkPcmEncoder(default, protectDarkInteriors: true);
        const int stride = CdDiscParameters.BytesPerSector;
        const int payload = CdDataImageGenerator.BytesPerSector;
        const int frames = CdRgbkPcmEncoder.FramesPerSector;
        const int frameBytes = CdRgbkPcmEncoder.FrameBytes;
        const int block = 128;
        var buffer = new byte[block * stride];
        var sector = new byte[payload];
        for (uint lba = first; lba < end;)
        {
            token.ThrowIfCancellationRequested();
            int count = (int)Math.Min(block, end - lba);
            var pcm = buffer.AsSpan(0, count * stride);
            encoder.Fill(_labels, checked((int)lba * frames), pcm);
            for (int k = 0; k < count; k++)
            {
                token.ThrowIfCancellationRequested();
                Span<byte> raw = pcm.Slice(k * stride, stride);
                for (int j = 0; j < stride; j += frameBytes)
                {
                    Span<byte> frame = raw.Slice(j, frameBytes);
                    if (frame[0] == 0x26 && frame.SequenceEqual(CdRgbkPcmEncoder.BlueFrame))
                        frame.Fill(0x26);
                }
                // Both transports swap adjacent bytes before CIRC. Compensate
                // the data scrambler only. Header, EDC and ECC belong to the drive.
                for (int i = 0; i < payload; i++)
                    sector[i] = (byte)(raw[i + 16] ^ mask[i + 4]);
                output.Write(sector.AsSpan());
            }
            lba += (uint)count;
        }
    }
}

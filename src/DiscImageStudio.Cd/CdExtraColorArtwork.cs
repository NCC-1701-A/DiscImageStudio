namespace DiscImageStudio.Cd;

/// <summary>Six identical charts at the same radii, plus two counterbalanced
/// radial controls. Generate only within the measured session's drawing interval.</summary>
public sealed class CdExtraColorArtwork
{
    public const string Recipe = "extra-rgbk-six-wedges-paired-mix-v3";
    internal CdDiscParameters Disc { get; }
    private const int Payload = CdDataImageGenerator.BytesPerSector;
    private const int Frames = CdRgbkPcmEncoder.FramesPerSector;
    private const int Stride = CdDiscParameters.BytesPerSector;
    private const int Ahead = CdRgbkPcmEncoder.RankedLookaheadFrames;
    private readonly CdRgbkStreamingGenerator.ReferenceSpiral _spiral;
    private readonly byte[][] _controls = new byte[8][];
    private static ReadOnlySpan<byte> Blend => [0, 1, 1, 2, 2, 0, 3];

    public CdExtraColorArtwork(string imagePath, CdDiscParameters parameters, CancellationToken token = default)
    {
        token.ThrowIfCancellationRequested();
        Disc = parameters;
        _spiral = new(parameters);
        // Same blend in both sweeps. Bracket each set with the same two controls.
        var encoder = new CdRgbkPcmEncoder(default, protectDarkInteriors: true);
        byte[] labels = new byte[Frames + Ahead];
        for (int i = 0; i < labels.Length; i++) labels[i] = Blend[(i % Frames) / 14];
        byte[] pcm = new byte[Stride];
        encoder.Fill(labels, 0, pcm);
        _controls[0] = new byte[Payload];
        _controls[0].AsSpan().Fill(0x26);
        for (int phase = 0; phase < 6; phase++)
            _controls[1 + phase] = pcm.AsSpan(16 + phase * 4, Payload).ToArray();
        labels.AsSpan().Fill(3);
        encoder.Fill(labels, 0, pcm);
        _controls[7] = pcm.AsSpan(16, Payload).ToArray();
    }

    // All wedges use the same swatches. Only the tick count and compensation change.
    // Row 0..4 = red, green, original blue, repeat blue, rapidly mixed RGBK.
    // Row 5 is a dark separator and row 6 carries the wedge identifier.
    private static byte Chart(int row, int group, double x, int frame, out bool repeat)
    {
        repeat = false;
        if (x < .08 || x >= .92 || row == 5) return 3;
        if (row == 6)
        {
            double tick = (x - .5) / .13 + (group + 1) / 2.0;
            return tick >= 0 && tick < group + 1 && Math.Abs(tick - Math.Floor(tick) - .5) < .29
                ? (byte)0 : (byte)3;
        }
        repeat = row == 3;
        return row switch { 0 => 0, 1 => 1, 2 or 3 => 2, _ => Blend[(frame % Frames) / 14] };
    }

    internal void Write(Stream output, uint first, uint end, byte[] mask, CancellationToken token)
    {
        int count = checked((int)(end - first));
        if (count < 64) throw new ArgumentException("Calibration requires 64 or more artwork sectors.");
        int inner = count / 4;
        int outer = count - inner;
        var sector = new byte[Payload];
        for (int n = 0; n < inner; n++)
        {
            token.ThrowIfCancellationRequested();
            int slot = (int)(n * 16L / inner);
            int column = slot % 8;
            int key = slot < 8 || column is 0 or 7 ? column : 7 - column;
            byte[] pattern = _controls[key];
            for (int i = 0; i < Payload; i++) sector[i] = (byte)(pattern[i] ^ mask[i + 4]);
            output.Write(sector.AsSpan());
        }

        // A small rolling window keeps the lookahead bounded on full-size media.
        // All addressing is absolute, including when there are files before the chart.
        const int Batch = 128;
        const int FrameBytes = CdRgbkPcmEncoder.FrameBytes;
        var encoder = new CdRgbkPcmEncoder(default, protectDarkInteriors: true);
        var labels = new byte[Batch * Frames + Ahead];
        var phases = new byte[labels.Length];
        var repeat = new bool[labels.Length];
        var pcm = new byte[Batch * Stride];
        double length = _spiral.FrameLengthMm;
        int origin = checked(((int)first + inner) * Frames);
        int total = checked(outer * Frames);
        for (int block = 0; block < outer; block += Batch)
        {
            token.ThrowIfCancellationRequested();
            int size = Math.Min(Batch, outer - block);
            int offset = block * Frames;
            int interval = _spiral.Find((origin + offset + .5) * length);
            for (int i = 0; i < size * Frames + Ahead; i++)
            {
                int local = offset + i;
                if (local >= total) { labels[i] = 3; continue; }
                int frame = origin + local;
                var (_, angle) = _spiral.At((frame + .5) * length, ref interval);
                double turns = (angle + Disc.StartAngleRadians) / Math.Tau;
                double location = (turns - Math.Floor(turns)) * 6;
                int group = Math.Min(5, (int)location);
                int row = (int)(local * 7L / total);
                labels[i] = Chart(row, group, location - group, frame, out repeat[i]);
                phases[i] = (byte)(group * 4);
            }
            encoder.Fill(labels, 0, pcm.AsSpan(0, size * Stride));
            for (int k = 0; k < size; k++)
            {
                token.ThrowIfCancellationRequested();
                for (int i = 0; i < Payload;)
                {
                    int pos = 16 + i;
                    int index = k * Frames + pos / FrameBytes;
                    int finish = Math.Min(Payload, i + FrameBytes - pos % FrameBytes);
                    int source = k * Stride + 16 + phases[index];
                    for (; i < finish; i++)
                    {
                        byte symbol = repeat[index] ? (byte)0x26 : pcm[source + i];
                        sector[i] = (byte)(symbol ^ mask[i + 4]);
                    }
                }
                output.Write(sector.AsSpan());
            }
        }
    }
}

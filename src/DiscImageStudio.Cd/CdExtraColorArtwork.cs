namespace DiscImageStudio.Cd;

/// <summary>Opt-in calibration disc. Only the measured second-session drawing area is replaced.</summary>
public sealed class CdExtraColorArtwork
{
    public const string Recipe = "extra-rgbk-phase-0-4-8-12-16-20-r-b2-g-b3-mix-k-v2";
    internal CdDiscParameters Disc { get; }
    private readonly byte[][] _patterns = new byte[36][];
    private const int Payload = CdDataImageGenerator.BytesPerSector;

    public CdExtraColorArtwork(string imagePath, CdDiscParameters parameters, CancellationToken token = default)
    {
        Disc = parameters;
        // Identical periodic content in each phase group. Never reuse arbitrary artwork
        // in a calibration record. Precompute all patterns before audio is written.
        const int n = CdRgbkPcmEncoder.FramesPerSector;
        var encoder = new CdRgbkPcmEncoder(default, protectDarkInteriors: true);
        byte[] solid = [0, 2, 1, 2, 0, 3];
        byte[] mixed = [0, 1, 1, 2, 2, 0, 3];
        for (int stripe = 0; stripe < 6; stripe++)
        {
            token.ThrowIfCancellationRequested();
            var labels = new byte[n + CdRgbkPcmEncoder.RankedLookaheadFrames];
            for (int i = 0; i < labels.Length; i++)
                labels[i] = stripe == 4 ? mixed[(i % n) / 14] : solid[stripe];
            byte[] pcm = new byte[CdDiscParameters.BytesPerSector];
            encoder.Fill(labels, 0, pcm);
            // Stripe 1 is the unmodified upstream blue. Stripe 3 is the repeated
            // blue from scheme 3. The mixed stripe exercises CIRC at transitions.
            if (stripe == 3) pcm.AsSpan().Fill(0x26);
            for (int phase = 0; phase < 6; phase++)
                _patterns[phase * 6 + stripe] = pcm.AsSpan(16 + phase * 4, Payload).ToArray();
        }
    }

    internal void Write(Stream output, uint first, uint end, byte[] mask, CancellationToken token)
    {
        long count = (long)end - first;
        if (count < 36) throw new ArgumentException("Calibration requires at least 36 artwork sectors.");
        var sector = new byte[Payload];
        int previous = -1;
        for (uint lba = first; lba < end; lba++)
        {
            token.ThrowIfCancellationRequested();
            int stripe = (int)((lba - first) * 36L / count);
            if (stripe != previous)
            {
                var pattern = _patterns[stripe];
                for (int i = 0; i < Payload; i++)
                    sector[i] = (byte)(pattern[i] ^ mask[i + 4]);
                previous = stripe;
            }
            output.Write(sector.AsSpan());
        }
    }
}
